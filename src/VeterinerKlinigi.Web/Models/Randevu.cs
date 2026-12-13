using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinigi.Web.Models;

// Bir evcil hayvan için, bir veterinerden, belirli bir hizmete alınan randevu.
public class Randevu
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Tarih / Saat")]
    public DateTime BaslangicZamani { get; set; }

    // Süre ve ücret randevu anında hizmetten kopyalanır.
    // Böylece hizmetin ücreti sonradan değişse bile eski randevu bilgisi bozulmaz.
    [Display(Name = "Süre (dakika)")]
    public int SureDakika { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    [Display(Name = "Ücret (TL)")]
    public decimal Ucret { get; set; }

    [Display(Name = "Durum")]
    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    // Randevu tamamlandığında veterinerin girdiği muayene notu.
    [StringLength(2000)]
    [Display(Name = "Muayene Notu")]
    public string? MuayeneNotu { get; set; }

    // Randevu reddedildiyse nedeni (isteğe bağlı). Üye detay sayfasında görür.
    [StringLength(500)]
    [Display(Name = "Ret Nedeni")]
    public string? RedNedeni { get; set; }

    public DateTime OlusturulmaZamani { get; set; } = DateTime.UtcNow;

    // Çakışma hesabında kullanılır: randevunun bittiği an.
    [NotMapped]
    public DateTime BitisZamani => BaslangicZamani.AddMinutes(SureDakika);
}
