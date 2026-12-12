using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Data;

// Veritabanı ile konuşan sınıf (Entity Framework Core, Code First).
// Her DbSet veritabanında bir tabloya karşılık gelir.
public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<VeterinerMusaitlik> VeterinerMusaitlikleri => Set<VeterinerMusaitlik>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();
    public DbSet<KlinikCalismaSaati> KlinikCalismaSaatleri => Set<KlinikCalismaSaati>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Her gün için en fazla bir çalışma saati kaydı olabilir.
        builder.Entity<KlinikCalismaSaati>().HasIndex(s => s.Gun).IsUnique();

        // Veteriner <-> Hizmet çoka-çok: ara tablo "VeterinerHizmetleri".
        builder.Entity<Veteriner>()
            .HasMany(v => v.Hizmetler)
            .WithMany(h => h.Veterinerler)
            .UsingEntity(j => j.ToTable("VeterinerHizmetleri"));

        // Hayvan silinince aşı kayıtları da silinir.
        builder.Entity<AsiKaydi>()
            .HasOne(a => a.EvcilHayvan)
            .WithMany(h => h.AsiKayitlari)
            .HasForeignKey(a => a.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Cascade);

        // Randevusu olan hizmet / veteriner / hayvan yanlışlıkla silinmesin.
        builder.Entity<Randevu>().HasOne(r => r.Hizmet).WithMany()
            .HasForeignKey(r => r.HizmetId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Randevu>().HasOne(r => r.Veteriner).WithMany(v => v.Randevular)
            .HasForeignKey(r => r.VeterinerId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Randevu>().HasOne(r => r.EvcilHayvan).WithMany(h => h.Randevular)
            .HasForeignKey(r => r.EvcilHayvanId).OnDelete(DeleteBehavior.Restrict);

        // Çakışma sorgusu hızlı çalışsın diye veteriner + başlangıç zamanına indeks.
        builder.Entity<Randevu>().HasIndex(r => new { r.VeterinerId, r.BaslangicZamani });

        // Veteriner kullanıcı hesabı silinirse veteriner kaydı kalır, bağlantı boşalır.
        builder.Entity<Veteriner>().HasOne(v => v.Kullanici).WithMany()
            .HasForeignKey(v => v.KullaniciId).OnDelete(DeleteBehavior.SetNull);

        builder.Entity<EvcilHayvan>().HasOne(h => h.Sahip).WithMany(u => u.EvcilHayvanlar)
            .HasForeignKey(h => h.SahipId).OnDelete(DeleteBehavior.Cascade);
    }
}
