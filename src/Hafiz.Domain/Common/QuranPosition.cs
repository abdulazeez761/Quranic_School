using System;
using System.Collections.Generic;
using Hafiz.Models;

namespace Hafiz.Domain.Common;

public static class QuranPosition
{
    private static readonly int[] SurahAyahCounts = new int[]
    {
        0,   // 0: NONE
        7,   286, 200, 176, 120, 165, 206, 75,  129, 109, // 1-10
        123, 111, 43,  52,  99,  128, 111, 110, 98,  135, // 11-20
        112, 78,  118, 64,  77,  227, 93,  88,  69,  60,  // 21-30
        34,  30,  73,  54,  45,  83,  182, 88,  75,  85,  // 31-40
        54,  53,  89,  59,  37,  35,  38,  29,  18,  45,  // 41-50
        60,  49,  62,  55,  78,  96,  29,  22,  24,  13,  // 51-60
        14,  11,  11,  18,  12,  12,  30,  52,  52,  44,  // 61-70
        28,  28,  20,  56,  40,  31,  50,  40,  46,  42,  // 71-80
        29,  19,  36,  25,  22,  17,  19,  26,  30,  20,  // 81-90
        15,  21,  11,  8,   8,   19,  5,   8,   8,   11,  // 91-100
        11,  8,   3,   9,   5,   4,   7,   3,   6,   3,   // 101-110
        5,   4,   5,   6                                  // 111-114
    };

    private static readonly int[] SurahStartPages = new int[]
    {
        0,   // 0: NONE
        1,   2,   50,  77,  106, 128, 151, 177, 187, 208, // 1-10
        221, 235, 249, 255, 262, 267, 282, 293, 305, 312, // 11-20
        322, 332, 342, 350, 359, 367, 377, 385, 396, 404, // 21-30
        411, 415, 418, 428, 434, 440, 446, 453, 458, 467, // 31-40
        477, 483, 489, 496, 499, 502, 507, 511, 515, 518, // 41-50
        520, 523, 526, 528, 531, 534, 537, 542, 545, 549, // 51-60
        551, 553, 554, 556, 558, 560, 562, 564, 566, 568, // 61-70
        570, 572, 574, 575, 577, 578, 580, 582, 583, 585, // 71-80
        586, 587, 587, 589, 590, 591, 591, 592, 593, 594, // 81-90
        595, 595, 596, 596, 597, 597, 598, 598, 599, 599, // 91-100
        600, 600, 601, 601, 601, 602, 602, 602, 603, 603, // 101-110
        603, 604, 604, 604                                 // 111-114
    };

    public static int GetAyahCount(Surah surah)
    {
        var index = (int)surah;
        if (index >= 1 && index <= 114)
            return SurahAyahCounts[index];
        return 0;
    }

    public static int GetSurahStartPage(Surah surah)
    {
        var index = (int)surah;
        if (index >= 1 && index <= 114)
            return SurahStartPages[index];
        return 1;
    }

    public static decimal GetApproximatePage(Surah surah, int ayah)
    {
        var sNum = (int)surah;
        if (sNum < 1 || sNum > 114) return 1m;
        var startPage = SurahStartPages[sNum];
        var totalAyahs = GetAyahCount(surah);
        if (totalAyahs <= 0) return startPage;

        var nextPage = sNum < 114 ? SurahStartPages[sNum + 1] : 605;
        var pageCount = Math.Max(1, nextPage - startPage);

        var clampedAyah = Math.Min(totalAyahs, Math.Max(1, ayah));
        var progressInSurah = (decimal)(clampedAyah - 1) / totalAyahs;
        return startPage + Math.Round(progressInSurah * pageCount, 2);
    }

    public static decimal CalculatePagesBetween(Surah fromSurah, int fromAyah, Surah toSurah, int toAyah)
    {
        var start = GetApproximatePage(fromSurah, fromAyah);
        var end = GetApproximatePage(toSurah, toAyah);

        if (end < start)
        {
            (start, end) = (end, start);
        }

        var diff = end - start;
        if (diff < 0.1m)
        {
            var ayahDiff = Math.Max(1, toAyah - fromAyah + 1);
            diff = Math.Max(0.1m, Math.Round((decimal)ayahDiff / 15m, 2));
        }

        return Math.Round(diff, 2);
    }

    public static (Surah NextSurah, int NextAyah) Next(Surah currentSurah, int currentAyah)
    {
        var surahNum = (int)currentSurah;
        if (surahNum < 1 || surahNum > 114)
            return (Surah.Al_Fatiha, 1);

        var maxAyah = GetAyahCount(currentSurah);
        if (currentAyah < maxAyah)
        {
            return (currentSurah, currentAyah + 1);
        }

        // Move to next Surah
        if (surahNum < 114)
        {
            return ((Surah)(surahNum + 1), 1);
        }

        // At end of Quran (An-Nas)
        return (Surah.An_Nas, 6);
    }

    public static int Compare(Surah s1, int a1, Surah s2, int a2)
    {
        if (s1 != s2)
            return ((int)s1).CompareTo((int)s2);
        return a1.CompareTo(a2);
    }

    public static int ParseAyah(string? ayahStr, int defaultVal = 1)
    {
        if (string.IsNullOrWhiteSpace(ayahStr))
            return defaultVal;
        return int.TryParse(ayahStr, out var val) ? val : defaultVal;
    }
}
