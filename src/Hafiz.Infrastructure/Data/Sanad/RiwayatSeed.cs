using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Hafiz.Data;
using Hafiz.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Hafiz.Infrastructure.Data.Sanad;

public static class RiwayatSeed
{
    public static async Task SeedAsync(ApplicationDbContext context)
    {
        if (await context.QuranRiwayas.AnyAsync(r => r.InstituteId == null))
        {
            return;
        }

        var list = new List<QuranRiwaya>
        {
            // 1. نافع المدني
            new() { Qiraah = "نافع المدني", Rawi = "قالون", Tariq = "طريق الشاطبية", DisplayName = "قالون عن نافع من طريق الشاطبية", Order = 1 },
            new() { Qiraah = "نافع المدني", Rawi = "ورش", Tariq = "طريق الشاطبية (الأزرق)", DisplayName = "ورش عن نافع من طريق الأزرق", Order = 2 },
            new() { Qiraah = "نافع المدني", Rawi = "ورش", Tariq = "طريق طيبة النشر (الأصبهاني)", DisplayName = "ورش عن نافع من طريق الأصبهاني", Order = 3 },

            // 2. ابن كثير المكي
            new() { Qiraah = "ابن كثير المكي", Rawi = "البزي", Tariq = "طريق الشاطبية", DisplayName = "البزي عن ابن كثير من طريق الشاطبية", Order = 4 },
            new() { Qiraah = "ابن كثير المكي", Rawi = "قنبل", Tariq = "طريق الشاطبية", DisplayName = "قنبل عن ابن كثير من طريق الشاطبية", Order = 5 },

            // 3. أبو عمرو البصري
            new() { Qiraah = "أبو عمرو البصري", Rawi = "الدوري", Tariq = "طريق الشاطبية", DisplayName = "الدوري عن أبي عمرو من طريق الشاطبية", Order = 6 },
            new() { Qiraah = "أبو عمرو البصري", Rawi = "السوسي", Tariq = "طريق الشاطبية", DisplayName = "السوسي عن أبي عمرو من طريق الشاطبية", Order = 7 },

            // 4. ابن عامر الشامي
            new() { Qiraah = "ابن عامر الشامي", Rawi = "هشام", Tariq = "طريق الشاطبية", DisplayName = "هشام عن ابن عامر من طريق الشاطبية", Order = 8 },
            new() { Qiraah = "ابن عامر الشامي", Rawi = "ابن ذكوان", Tariq = "طريق الشاطبية", DisplayName = "ابن ذكوان عن ابن عامر من طريق الشاطبية", Order = 9 },

            // 5. عاصم الكوفي
            new() { Qiraah = "عاصم الكوفي", Rawi = "شعبة", Tariq = "طريق الشاطبية", DisplayName = "شعبة عن عاصم من طريق الشاطبية", Order = 10 },
            new() { Qiraah = "عاصم الكوفي", Rawi = "حفص", Tariq = "طريق الشاطبية", DisplayName = "حفص عن عاصم من طريق الشاطبية", Order = 11 },
            new() { Qiraah = "عاصم الكوفي", Rawi = "حفص", Tariq = "طريق طيبة النشر", DisplayName = "حفص عن عاصم من طريق طيبة النشر", Order = 12 },

            // 6. حمزة الكوفي
            new() { Qiraah = "حمزة الكوفي", Rawi = "خلف", Tariq = "طريق الشاطبية", DisplayName = "خلف عن حمزة من طريق الشاطبية", Order = 13 },
            new() { Qiraah = "حمزة الكوفي", Rawi = "خلاد", Tariq = "طريق الشاطبية", DisplayName = "خلاد عن حمزة من طريق الشاطبية", Order = 14 },

            // 7. الكسائي الكوفي
            new() { Qiraah = "الكسائي الكوفي", Rawi = "أبو الحارث", Tariq = "طريق الشاطبية", DisplayName = "أبو الحارث عن الكسائي من طريق الشاطبية", Order = 15 },
            new() { Qiraah = "الكسائي الكوفي", Rawi = "الدوري", Tariq = "طريق الشاطبية", DisplayName = "الدوري عن الكسائي من طريق الشاطبية", Order = 16 },

            // 8. أبو جعفر المدني (الدرة)
            new() { Qiraah = "أبو جعفر المدني", Rawi = "ابن وردان", Tariq = "طريق الدرة", DisplayName = "ابن وردان عن أبي جعفر من طريق الدرة", Order = 17 },
            new() { Qiraah = "أبو جعفر المدني", Rawi = "ابن جماز", Tariq = "طريق الدرة", DisplayName = "ابن جماز عن أبي جعفر من طريق الدرة", Order = 18 },

            // 9. يعقوب الحضرمي (الدرة)
            new() { Qiraah = "يعقوب الحضرمي", Rawi = "رويس", Tariq = "طريق الدرة", DisplayName = "رويس عن يعقوب من طريق الدرة", Order = 19 },
            new() { Qiraah = "يعقوب الحضرمي", Rawi = "روح", Tariq = "طريق الدرة", DisplayName = "روح عن يعقوب من طريق الدرة", Order = 20 },

            // 10. خلف العاشر (الدرة)
            new() { Qiraah = "خلف العاشر", Rawi = "إسحاق", Tariq = "طريق الدرة", DisplayName = "إسحاق عن خلف العاشر من طريق الدرة", Order = 21 },
            new() { Qiraah = "خلف العاشر", Rawi = "إدريس", Tariq = "طريق الدرة", DisplayName = "إدريس عن خلف العاشر من طريق الدرة", Order = 22 },

            // القراءات المجمعة
            new() { Qiraah = "القراءات السبع", Rawi = null, Tariq = "طريق الشاطبية", DisplayName = "القراءات السبع من طريق الشاطبية", IsCompound = true, Order = 30 },
            new() { Qiraah = "القراءات الثلاث المتممة", Rawi = null, Tariq = "طريق الدرة المضية", DisplayName = "القراءات الثلاث المتممة للعشر من طريق الدرة", IsCompound = true, Order = 31 },
            new() { Qiraah = "القراءات العشر الصغرى", Rawi = null, Tariq = "الشاطبية والدرة", DisplayName = "القراءات العشر الصغرى (الشاطبية والدرة)", IsCompound = true, Order = 32 },
            new() { Qiraah = "القراءات العشر الكبرى", Rawi = null, Tariq = "طيبة النشر", DisplayName = "القراءات العشر الكبرى من طريق طيبة النشر", IsCompound = true, Order = 33 }
        };

        foreach (var item in list)
        {
            item.InstituteId = null; // Global
            item.IsActive = true;
            item.CreatedAt = DateTime.UtcNow;
            context.QuranRiwayas.Add(item);
        }

        await context.SaveChangesAsync();
    }
}
