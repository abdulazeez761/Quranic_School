using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.Interfaces.Services.Points;
using Microsoft.AspNetCore.Hosting;

namespace Hafiz.Web.Services;

/// <summary>
/// Secure local static-file storage for reward catalog images under wwwroot/images/rewards/{instituteId}/.
/// Validates extension, file size, and magic header bytes before persisting.
/// </summary>
public class LocalRewardImageStorage : IRewardImageStorage
{
    private const long MaxFileSizeBytes = 2 * 1024 * 1024; // 2 MB

    private static readonly HashSet<string> AllowedExtensions = new(
        StringComparer.OrdinalIgnoreCase
    )
    {
        ".jpg",
        ".jpeg",
        ".png",
        ".webp",
    };

    private readonly IWebHostEnvironment _env;

    public LocalRewardImageStorage(IWebHostEnvironment env)
    {
        _env = env;
    }

    public async Task<(bool Success, string? RelativeUrl, string? ErrorMessage)> SaveImageAsync(
        Guid instituteId,
        Stream content,
        string fileName,
        long lengthBytes,
        CancellationToken ct = default
    )
    {
        if (lengthBytes <= 0 || lengthBytes > MaxFileSizeBytes)
            return (false, null, "حجم الصورة يجب أن لا يتجاوز 2 ميجابايت.");

        var ext = Path.GetExtension(fileName ?? string.Empty);
        if (string.IsNullOrWhiteSpace(ext) || !AllowedExtensions.Contains(ext))
            return (false, null, "صيغة الصورة غير مدعومة. الصيغ المسموحة: JPG, PNG, WebP.");

        var header = new byte[12];
        int bytesRead = await content.ReadAsync(header.AsMemory(0, header.Length), ct);
        if (!HasValidImageSignature(header, bytesRead, ext))
            return (false, null, "الملف المرفوع ليس صورة صالحة.");

        var webRoot = string.IsNullOrWhiteSpace(_env.WebRootPath)
            ? Path.Combine(_env.ContentRootPath, "wwwroot")
            : _env.WebRootPath;

        var targetDir = Path.Combine(webRoot, "images", "rewards", instituteId.ToString("N"));
        Directory.CreateDirectory(targetDir);

        var safeName = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
        var fullPath = Path.Combine(targetDir, safeName);

        await using (var fs = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write))
        {
            await fs.WriteAsync(header.AsMemory(0, bytesRead), ct);
            await content.CopyToAsync(fs, ct);
        }

        return (true, $"/images/rewards/{instituteId:N}/{safeName}", null);
    }

    public void DeleteImageIfLocal(string? relativeUrl)
    {
        if (
            string.IsNullOrWhiteSpace(relativeUrl)
            || !relativeUrl.StartsWith("/images/rewards/", StringComparison.OrdinalIgnoreCase)
        )
        {
            return;
        }

        try
        {
            var webRoot = string.IsNullOrWhiteSpace(_env.WebRootPath)
                ? Path.Combine(_env.ContentRootPath, "wwwroot")
                : _env.WebRootPath;

            var trimmed = relativeUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            var fullPath = Path.GetFullPath(Path.Combine(webRoot, trimmed));
            var rewardsRoot = Path.GetFullPath(Path.Combine(webRoot, "images", "rewards"));

            if (
                fullPath.StartsWith(rewardsRoot, StringComparison.OrdinalIgnoreCase)
                && File.Exists(fullPath)
            )
            {
                File.Delete(fullPath);
            }
        }
        catch
        {
            // Non-blocking cleanup
        }
    }

    private static bool HasValidImageSignature(byte[] h, int len, string ext)
    {
        if (len < 4)
            return false;

        // PNG: 89 50 4E 47
        if (ext.Equals(".png", StringComparison.OrdinalIgnoreCase))
            return h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47;

        // JPEG: FF D8 FF
        if (
            ext.Equals(".jpg", StringComparison.OrdinalIgnoreCase)
            || ext.Equals(".jpeg", StringComparison.OrdinalIgnoreCase)
        )
            return h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF;

        // WebP: RIFF....WEBP
        if (ext.Equals(".webp", StringComparison.OrdinalIgnoreCase))
            return len >= 12
                && h[0] == 'R'
                && h[1] == 'I'
                && h[2] == 'F'
                && h[3] == 'F'
                && h[8] == 'W'
                && h[9] == 'E'
                && h[10] == 'B'
                && h[11] == 'P';

        return false;
    }
}
