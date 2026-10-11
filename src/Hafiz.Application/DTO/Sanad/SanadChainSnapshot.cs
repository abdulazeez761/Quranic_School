using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Hafiz.Domain.Entities;

namespace Hafiz.Application.DTO.Sanad;

/// <summary>
/// Serializes the chain that was valid at grant time into <see cref="StudentSanad.ChainSnapshotJson"/>.
/// Items are ordered from the student upward: Order 1 = the Mujiz (granting sheikh),
/// Order 2 = the Mujiz's sheikh, ... up to the Prophet ﷺ.
/// </summary>
public static class SanadChainSnapshot
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static List<SanadChainLinkDto> Build(string? mujizName, IEnumerable<SanadChainLink>? chainLinks)
    {
        var result = new List<SanadChainLinkDto>();
        var order = 1;

        if (!string.IsNullOrWhiteSpace(mujizName))
        {
            result.Add(new SanadChainLinkDto { Order = order++, SheikhName = mujizName.Trim(), Title = "المجيز" });
        }

        foreach (var link in (chainLinks ?? Enumerable.Empty<SanadChainLink>()).OrderBy(l => l.Order))
        {
            result.Add(new SanadChainLinkDto
            {
                Order = order++,
                SheikhName = link.SheikhName,
                Title = link.Title,
                DeathYearHijri = link.DeathYearHijri,
                Note = link.Note
            });
        }

        return result;
    }

    public static List<SanadChainLinkDto> Build(string? mujizName, IEnumerable<SanadChainLinkDto>? manualLinks)
    {
        var mapped = (manualLinks ?? Enumerable.Empty<SanadChainLinkDto>())
            .Where(l => !string.IsNullOrWhiteSpace(l.SheikhName))
            .OrderBy(l => l.Order)
            .Select(l => new SanadChainLink
            {
                Order = l.Order,
                SheikhName = l.SheikhName.Trim(),
                Title = l.Title?.Trim(),
                DeathYearHijri = l.DeathYearHijri,
                Note = l.Note?.Trim()
            });
        return Build(mujizName, mapped);
    }

    public static string Serialize(List<SanadChainLinkDto> links) => JsonSerializer.Serialize(links, JsonOptions);

    public static List<SanadChainLinkDto> Deserialize(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return new List<SanadChainLinkDto>();
        try
        {
            return JsonSerializer.Deserialize<List<SanadChainLinkDto>>(json, JsonOptions) ?? new List<SanadChainLinkDto>();
        }
        catch (JsonException)
        {
            return new List<SanadChainLinkDto>();
        }
    }

    /// <summary>Human-readable chain text, from the student upward: "قرأ على فلان، عن فلان، ...".</summary>
    public static string ToDisplayText(IEnumerable<SanadChainLinkDto> links)
    {
        var names = links.OrderBy(l => l.Order)
            .Select(l => string.IsNullOrWhiteSpace(l.Title) || l.Title == "المجيز" ? l.SheikhName : $"{l.Title} {l.SheikhName}")
            .ToList();
        return names.Count == 0 ? string.Empty : string.Join(" ← ", names);
    }
}

