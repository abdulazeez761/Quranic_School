using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Mail;
using System.Security.Claims;
using System.Text.Json;
using Hafiz.Data;
using Hafiz.Models;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace Hafiz.Controllers;

public class HomeController : Controller
{
    private const string SupportEmail = "abdulazizhariri@gmail.com";
    private static readonly SemaphoreSlim InquiryWriteLock = new(1, 1);

    private readonly ILogger<HomeController> _logger;
    private readonly ApplicationDbContext _dbContext;
    private readonly IWebHostEnvironment _environment;
    private readonly IConfiguration _configuration;

    public HomeController(
        ILogger<HomeController> logger,
        ApplicationDbContext dbContext,
        IWebHostEnvironment environment,
        IConfiguration configuration
    )
    {
        _logger = logger;
        _dbContext = dbContext;
        _environment = environment;
        _configuration = configuration;
    }

    [HttpGet]
    public IActionResult Index()
    {
        var role = User.FindFirstValue(ClaimTypes.Role);

        switch (role)
        {
            case nameof(UserRole.Admin):
                return RedirectToAction("Index", "Home", new { area = "Admin" });
            case nameof(UserRole.Teacher):
                return RedirectToAction("Index", "Home", new { area = "Teacher" });
            case nameof(UserRole.Student):
                return RedirectToAction("Index", "Home", new { area = "Student" });
            case nameof(UserRole.Parent):
                return RedirectToAction("Index", "Home", new { area = "Parent" });
            case nameof(UserRole.SuperAdmin):
                return RedirectToAction("Index", "Home", new { area = "SuperAdmin" });
            default:
                return View();
        }
    }

    [HttpGet]
    public IActionResult Contact(string? plan = null, string? subject = null)
    {
        var model = new ContactFormViewModel
        {
            Plan = string.IsNullOrWhiteSpace(plan) ? null : plan.Trim(),
            Subject = !string.IsNullOrWhiteSpace(subject)
                ? subject.Trim()
                : (!string.IsNullOrWhiteSpace(plan) ? "registration" : string.Empty),
        };

        if (!string.IsNullOrWhiteSpace(model.Plan))
        {
            var isArabic = CultureInfo.CurrentCulture.Name.StartsWith(
                "ar",
                StringComparison.OrdinalIgnoreCase
            );
            model.Message = isArabic
                ? $"مرحباً، أرغب بالاستفسار عن {model.Plan} وحجز جلسة تعريفية."
                : $"Hello, I would like to inquire about the {model.Plan} and schedule an introductory session.";
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("Auth")]
    public async Task<IActionResult> Contact(ContactFormViewModel model)
    {
        var isArabic = CultureInfo.CurrentCulture.Name.StartsWith(
            "ar",
            StringComparison.OrdinalIgnoreCase
        );
        var isAjax =
            string.Equals(
                Request.Headers["X-Requested-With"],
                "XMLHttpRequest",
                StringComparison.OrdinalIgnoreCase
            )
            || Request.Headers.Accept.Any(a =>
                a != null && a.Contains("application/json", StringComparison.OrdinalIgnoreCase)
            );

        // Trim inputs before validation
        model.Name = model.Name?.Trim() ?? string.Empty;
        model.Email = model.Email?.Trim() ?? string.Empty;
        model.Phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim();
        model.Subject = model.Subject?.Trim() ?? string.Empty;
        model.Plan = string.IsNullOrWhiteSpace(model.Plan) ? null : model.Plan.Trim();
        model.Message = model.Message?.Trim() ?? string.Empty;

        ModelState.Clear();
        TryValidateModel(model);

        if (!ModelState.IsValid)
        {
            var localizedErrors = BuildLocalizedValidationErrors(isArabic);
            if (isAjax)
            {
                return BadRequest(
                    new
                    {
                        success = false,
                        message = isArabic
                            ? "يرجى مراجعة الحقول المطلوبة وتصحيح الأخطاء قبل الإرسال."
                            : "Please review the highlighted fields before submitting.",
                        errors = localizedErrors,
                    }
                );
            }

            return View(model);
        }

        var referenceId = $"HFZ-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

        _logger.LogInformation(
            "Contact inquiry received {ReferenceId} from {Name} <{Email}> | Phone: {Phone} | Subject: {Subject} | Plan: {Plan}",
            referenceId,
            model.Name,
            model.Email,
            model.Phone ?? "-",
            model.Subject,
            model.Plan ?? "-"
        );

        await PersistInquiryAsync(referenceId, model);
        await TrySendEmailNotificationAsync(referenceId, model);

        if (isAjax)
        {
            return Ok(
                new
                {
                    success = true,
                    referenceId,
                    name = model.Name,
                    email = model.Email,
                    subject = model.Subject,
                    plan = model.Plan,
                    message = model.Message,
                    recipientEmail = SupportEmail,
                    confirmationText = isArabic
                        ? "تم استلام رسالتك بنجاح وسيتواصل معك فريق حافظ في أقرب وقت ممكن."
                        : "Your message has been received. The Hafiz team will get back to you shortly.",
                }
            );
        }

        TempData["ContactSuccessRef"] = referenceId;
        TempData["ContactSuccessName"] = model.Name;
        TempData["ContactSuccessSubject"] = model.Subject;
        return RedirectToAction(nameof(Contact));
    }

    [HttpGet]
    public IActionResult Plans()
    {
        return View();
    }

    [HttpPost]
    [IgnoreAntiforgeryToken]
    public IActionResult SetLanguage(string culture, string returnUrl)
    {
        var normalizedCulture = string.Equals(culture, "en", StringComparison.OrdinalIgnoreCase)
            ? "en"
            : "ar";

        Response.Cookies.Append(
            CookieRequestCultureProvider.DefaultCookieName,
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(normalizedCulture)),
            new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1), IsEssential = true }
        );

        var safeReturnUrl =
            !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : "/";

        return LocalRedirect(safeReturnUrl);
    }

    [HttpGet]
    public async Task<IActionResult> Hafiz()
    {
        var role = User.FindFirstValue(ClaimTypes.Role);
        ViewData["Role"] = role;

        var viewModel = new HafizShowcaseViewModel();

        try
        {
            var videos = await _dbContext.Videos.AsNoTracking().ToListAsync();
            foreach (var video in videos)
            {
                if (string.IsNullOrWhiteSpace(video.YoutubeId))
                    continue;

                var categoryKey = video.Category switch
                {
                    VideoCategory.Teacher => "teacher",
                    VideoCategory.Parent => "parent",
                    _ => "student",
                };

                viewModel.DatabaseVideos.Add(
                    new HafizStoryItem
                    {
                        Id = video.Id.ToString("N"),
                        Title = video.Title,
                        Description = video.Description,
                        CategoryKey = categoryKey,
                        YoutubeId = video.YoutubeId.Trim(),
                        ThumbnailUrl = string.IsNullOrWhiteSpace(video.Thumbnail)
                            ? $"https://i.ytimg.com/vi/{video.YoutubeId.Trim()}/hqdefault.jpg"
                            : video.Thumbnail.Trim(),
                    }
                );
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not load Videos table for Hafiz showcase; falling back to curated stories.");
        }

        return View(viewModel);
    }

    [Route("Home/Error")]
    public IActionResult Error(int? statusCode = null)
    {
        var exceptionHandlerPathFeature = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
        var exception = exceptionHandlerPathFeature?.Error;

        if (exception != null)
        {
            _logger.LogError(
                exception,
                "Unhandled exception on path {Path}",
                exceptionHandlerPathFeature?.Path
            );
        }

        var role = User.FindFirstValue(ClaimTypes.Role);
        var resolvedStatus = statusCode ?? (HttpContext.Response.StatusCode >= 400 ? HttpContext.Response.StatusCode : 500);

        ViewData["Role"] = role;
        ViewData["StatusCode"] = resolvedStatus;
        ViewData["RequestId"] = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
        ViewData["ErrorMessage"] =
            _environment.IsDevelopment() && exception != null ? exception.Message : null;

        return View();
    }

    private Dictionary<string, string> BuildLocalizedValidationErrors(bool isArabic)
    {
        var errors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var entry in ModelState)
        {
            if (entry.Value.Errors.Count == 0)
                continue;

            var key = entry.Key;
            var msg = key switch
            {
                nameof(ContactFormViewModel.Name) => isArabic
                    ? "يرجى إدخال الاسم الكامل (حرفان على الأقل)."
                    : "Please enter your full name (at least 2 characters).",
                nameof(ContactFormViewModel.Email) => isArabic
                    ? "يرجى إدخال بريد إلكتروني صحيح."
                    : "Please enter a valid email address.",
                nameof(ContactFormViewModel.Phone) => isArabic
                    ? "يرجى إدخال رقم هاتف صحيح."
                    : "Please enter a valid phone number.",
                nameof(ContactFormViewModel.Subject) => isArabic
                    ? "يرجى اختيار موضوع الرسالة."
                    : "Please select a subject.",
                nameof(ContactFormViewModel.Message) => isArabic
                    ? "يرجى كتابة رسالتك (10 أحرف على الأقل)."
                    : "Please enter your message (at least 10 characters).",
                _ => entry.Value.Errors[0].ErrorMessage,
            };

            errors[key] = msg;
        }

        return errors;
    }

    private async Task PersistInquiryAsync(string referenceId, ContactFormViewModel model)
    {
        try
        {
            var dataDir = Path.Combine(_environment.ContentRootPath, "App_Data");
            Directory.CreateDirectory(dataDir);
            var filePath = Path.Combine(dataDir, "contact-inquiries.jsonl");

            var record = new
            {
                ReferenceId = referenceId,
                SubmittedAtUtc = DateTime.UtcNow,
                model.Name,
                model.Email,
                model.Phone,
                model.Subject,
                model.Plan,
                model.Message,
                Culture = CultureInfo.CurrentCulture.Name,
            };

            var line = JsonSerializer.Serialize(record) + Environment.NewLine;

            await InquiryWriteLock.WaitAsync();
            try
            {
                await System.IO.File.AppendAllTextAsync(filePath, line);
            }
            finally
            {
                InquiryWriteLock.Release();
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Unable to persist contact inquiry {ReferenceId} to App_Data.", referenceId);
        }
    }

    private async Task TrySendEmailNotificationAsync(string referenceId, ContactFormViewModel model)
    {
        var smtpHost = _configuration["Email:SmtpHost"];
        if (string.IsNullOrWhiteSpace(smtpHost))
            return;

        try
        {
            var smtpPort = _configuration.GetValue<int?>("Email:SmtpPort") ?? 587;
            var smtpUser = _configuration["Email:Username"];
            var smtpPass = _configuration["Email:Password"];
            var fromAddress = _configuration["Email:From"] ?? smtpUser ?? SupportEmail;
            var toAddress = _configuration["Email:To"] ?? SupportEmail;
            var enableSsl = _configuration.GetValue<bool?>("Email:EnableSsl") ?? true;

            using var client = new SmtpClient(smtpHost, smtpPort) { EnableSsl = enableSsl };
            if (!string.IsNullOrWhiteSpace(smtpUser) && !string.IsNullOrWhiteSpace(smtpPass))
            {
                client.Credentials = new NetworkCredential(smtpUser, smtpPass);
            }

            using var mail = new MailMessage(fromAddress, toAddress)
            {
                Subject = $"[Hafiz Inquiry {referenceId}] {model.Subject}",
                Body =
                    $"Reference: {referenceId}\nName: {model.Name}\nEmail: {model.Email}\nPhone: {model.Phone ?? "-"}\nPlan: {model.Plan ?? "-"}\n\nMessage:\n{model.Message}",
                IsBodyHtml = false,
            };

            if (!string.IsNullOrWhiteSpace(model.Email))
            {
                mail.ReplyToList.Add(new MailAddress(model.Email, model.Name));
            }

            await client.SendMailAsync(mail);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SMTP notification failed for inquiry {ReferenceId}. Inquiry was still logged and saved.", referenceId);
        }
    }
}
