using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Data;

// Uygulama açılırken rolleri, admin hesabını, örnek hizmetleri ve çalışma saatlerini oluşturur.
// Önce var mı diye bakar, bu yüzden tekrar tekrar çalışması sorun olmaz.
public static class DbSeeder
{
    private const string AdminEposta = "b241200555@sakarya.edu.tr";
    private const string AdminSifre = "sau";

    public static async Task SeedAsync(IServiceProvider servisler)
    {
        // Rol ve kullanıcı işlemleri için Identity'nin hazır sınıflarını alıyoruz.
        var rolYonetici = servisler.GetRequiredService<RoleManager<IdentityRole>>();
        var kullaniciYonetici = servisler.GetRequiredService<UserManager<ApplicationUser>>();

        // 1) Roller: olmayan rolü oluştur.
        string[] roller = [Roller.Admin, Roller.Veteriner, Roller.Uye];
        foreach (var rol in roller)
        {
            if (!await rolYonetici.RoleExistsAsync(rol))
            {
                KontrolEt(await rolYonetici.CreateAsync(new IdentityRole(rol)));
            }
        }

        // 2) Admin hesabı: yoksa oluştur.
        var admin = await kullaniciYonetici.FindByEmailAsync(AdminEposta);
        if (admin == null)
        {
            admin = new ApplicationUser
            {
                UserName = AdminEposta,
                Email = AdminEposta,
                AdSoyad = "Yaman Ustaoğlu",
                EmailConfirmed = true
            };
            // Şifre veritabanına açık halde değil, hash'lenerek kaydedilir.
            KontrolEt(await kullaniciYonetici.CreateAsync(admin, AdminSifre));
        }

        // 3) Admin rolü verilmemişse ver.
        if (!await kullaniciYonetici.IsInRoleAsync(admin, Roller.Admin))
        {
            KontrolEt(await kullaniciYonetici.AddToRoleAsync(admin, Roller.Admin));
        }

        // 4) Örnek hizmetler: sadece tablo boşsa ekle.
        var db = servisler.GetRequiredService<ApplicationDbContext>();
        if (!await db.Hizmetler.AnyAsync())
        {
            db.Hizmetler.AddRange(
                new Hizmet { Ad = "Muayene", SureDakika = 30, Ucret = 750 },
                new Hizmet { Ad = "Aşı", SureDakika = 15, Ucret = 500 },
                new Hizmet { Ad = "Kısırlaştırma", SureDakika = 90, Ucret = 4500 },
                new Hizmet { Ad = "Diş temizliği", SureDakika = 45, Ucret = 2000 },
                new Hizmet { Ad = "Tıraş ve bakım", SureDakika = 60, Ucret = 1000 });
            await db.SaveChangesAsync();
        }

        // 5) Çalışma saatleri: her gün 09:00 - 18:00, Pazar kapalı.
        if (!await db.KlinikCalismaSaatleri.AnyAsync())
        {
            foreach (var gun in Gunler.Hepsi)
            {
                db.KlinikCalismaSaatleri.Add(new KlinikCalismaSaati
                {
                    Gun = gun,
                    Acilis = new TimeOnly(9, 0),
                    Kapanis = new TimeOnly(18, 0),
                    KapaliMi = gun == DayOfWeek.Sunday
                });
            }
            await db.SaveChangesAsync();
        }
    }

    // Identity işlemi başarısız olursa hatayı gizlemeyip programı durdurur.
    private static void KontrolEt(IdentityResult sonuc)
    {
        if (!sonuc.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join(" ", sonuc.Errors.Select(h => h.Description)));
        }
    }
}
