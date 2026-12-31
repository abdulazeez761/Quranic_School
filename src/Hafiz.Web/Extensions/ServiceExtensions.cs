using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading.RateLimiting;
using System.Threading.Tasks;
using Hafiz.Application;
using Hafiz.Application.Interfaces;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Internal;
using Microsoft.Extensions.Configuration;

namespace Hafiz.Web.Extensions
{
    public static class ServiceExtensions
    {
        // 6 months persistent login session lifetime
        public static readonly TimeSpan AuthCookieLifetime = TimeSpan.FromDays(180);

        public static IServiceCollection AddHafizServices(
            this IServiceCollection services,
            IConfiguration configuration,
            string contentRootPath,
            string environmentName
        )
        {
            // Persist DataProtection keys across app restarts, IIS app-pool recycles, and redeployments
            // so authentication cookies remain valid instead of logging out all users on restart.
            var configuredKeysPath = configuration["DataProtection:KeysPath"];
            var candidatePaths = new List<string>();
            if (!string.IsNullOrWhiteSpace(configuredKeysPath))
            {
                candidatePaths.Add(configuredKeysPath);
            }
            var commonAppData = Environment.GetFolderPath(
                Environment.SpecialFolder.CommonApplicationData
            );
            if (!string.IsNullOrWhiteSpace(commonAppData))
            {
                candidatePaths.Add(Path.Combine(commonAppData, "Hafiz", "DataProtectionKeys"));
            }
            candidatePaths.Add(Path.Combine(contentRootPath, "App_Data", "DataProtectionKeys"));

            string? resolvedKeysPath = null;
            foreach (var path in candidatePaths)
            {
                try
                {
                    Directory.CreateDirectory(path);
                    var probeFile = Path.Combine(path, $".write-probe-{Guid.NewGuid():N}");
                    File.WriteAllText(probeFile, string.Empty);
                    File.Delete(probeFile);
                    resolvedKeysPath = path;
                    break;
                }
                catch
                {
                    // Fallback to next writable location
                }
            }

            var dataProtection = services
                .AddDataProtection()
                .SetApplicationName("Hafiz")
                .SetDefaultKeyLifetime(AuthCookieLifetime);

            if (!string.IsNullOrWhiteSpace(resolvedKeysPath))
            {
                dataProtection.PersistKeysToFileSystem(new DirectoryInfo(resolvedKeysPath));
            }

            services.AddHttpContextAccessor();
            services.AddMemoryCache();
            services.AddScoped<IUserTimeProvider, UserTimeProvider>();
            services.AddScoped<IRewardImageStorage, LocalRewardImageStorage>();

            services
                .AddControllersWithViews(options =>
                {
                    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
                })
                .AddViewLocalization()
                .AddDataAnnotationsLocalization(options =>
                {
                    options.DataAnnotationLocalizerProvider = (type, factory) =>
                        factory.Create(typeof(SharedDtoResource));
                });

            services.AddAntiforgery(options =>
            {
                options.HeaderName = "RequestVerificationToken";
            });

            services.AddLocalization(options => options.ResourcesPath = "Resources");

            services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders =
                    ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            });

            services
                .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
                .AddCookie(options =>
                {
                    options.LoginPath = "/Auth/Login";
                    options.LogoutPath = "/Auth/Logout";
                    options.AccessDeniedPath = "/Auth/NotAuth";
                    options.ExpireTimeSpan = AuthCookieLifetime;
                    options.SlidingExpiration = true;
                    options.Cookie.MaxAge = AuthCookieLifetime;
                    options.Cookie.HttpOnly = true;
                    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                    options.Cookie.SameSite = SameSiteMode.Lax;
                    options.Cookie.IsEssential = true;

                    // Events to handle logout
                    options.Events.OnSigningOut = async context =>
                    {
                        var cookieName = context.Options.Cookie.Name;
                        if (!string.IsNullOrEmpty(cookieName))
                        {
                            context.Response.Cookies.Delete(cookieName);
                        }
                        await Task.CompletedTask;
                    };
                    options.Events.OnValidatePrincipal = async context =>
                    {
                        var dbContext =
                            context.HttpContext.RequestServices.GetRequiredService<Hafiz.Data.ApplicationDbContext>();
                        var userIdStr = context
                            .Principal?.FindFirst(ClaimTypes.NameIdentifier)
                            ?.Value;
                        if (Guid.TryParse(userIdStr, out var userId))
                        {
                            // نجلب حالة المستخدم وحالة مركزه باستعلام خفيف واحد
                            var userStatus = await dbContext
                                .Users.IgnoreQueryFilters()
                                .Where(u => u.Id == userId)
                                .Select(u => new
                                {
                                    u.IsDeleted,
                                    // إذا كان المستخدم يتبع مركزاً، نتأكد أن المركز ليس محذوفاً وليس معطلاً
                                    IsInstituteDeactivated = u.Institute != null
                                        && (u.Institute.IsDeleted || !u.Institute.IsActive),
                                })
                                .FirstOrDefaultAsync();
                            // يطرد المستخدم فوراً إذا:
                            // 1. المستخدم غير موجود
                            // 2. أو المستخدم محذوف شخصياً
                            // 3. أو المركز التابع له محذوف/معطل
                            if (
                                userStatus == null
                                || userStatus.IsDeleted
                                || userStatus.IsInstituteDeactivated
                            )
                            {
                                context.RejectPrincipal();
                                await context.HttpContext.SignOutAsync();
                            }
                        }
                        else
                        {
                            context.RejectPrincipal();
                            await context.HttpContext.SignOutAsync();
                        }
                    };
                });

            services.AddAuthorization(op =>
            {
                op.AddPolicy(
                    "AdminOrTeacher",
                    policy => policy.RequireClaim(ClaimTypes.Role, "Admin", "Teacher")
                );
                op.AddPolicy("Student", policy => policy.RequireClaim(ClaimTypes.Role, "Student"));
            });

            services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

                // Static files (css, js, images...) are excluded from rate limiting
                options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(
                    context =>
                    {
                        var path = context.Request.Path.Value ?? "";
                        if (
                            path.Contains("/css/")
                            || path.Contains("/js/")
                            || path.Contains("/lib/")
                            || path.Contains("/images/")
                            || path.Contains("/icons/")
                            || path.Contains("/fonts/")
                            || path.EndsWith(".ico")
                            || path.EndsWith(".webmanifest")
                        )
                        {
                            return RateLimitPartition.GetNoLimiter("static");
                        }

                        return RateLimitPartition.GetTokenBucketLimiter(
                            partitionKey: context.Connection.RemoteIpAddress?.ToString()
                                ?? "unknown",
                            factory: _ => new TokenBucketRateLimiterOptions
                            {
                                TokenLimit = 30,
                                ReplenishmentPeriod = TimeSpan.FromSeconds(10),
                                TokensPerPeriod = 10,
                                AutoReplenishment = true,
                                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                                QueueLimit = 0,
                            }
                        );
                    }
                );

                // Auth: Fixed Window per IP → max 5 login/register attempts per minute (anti brute-force)
                options.AddPolicy(
                    "Auth",
                    context =>
                        RateLimitPartition.GetFixedWindowLimiter(
                            partitionKey: context.Connection.RemoteIpAddress?.ToString()
                                ?? "unknown",
                            factory: _ => new FixedWindowRateLimiterOptions
                            {
                                PermitLimit = 5,
                                Window = TimeSpan.FromMinutes(1),
                                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                                QueueLimit = 0,
                            }
                        )
                );
            });
            return services;
        }
    }
}
