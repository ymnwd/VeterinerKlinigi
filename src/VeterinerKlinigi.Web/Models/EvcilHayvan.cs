using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinigi.Web.Models;

// Hayvan sahibine (üyeye) ait evcil hayvan.
public class EvcilHayvan
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hayvanın adı zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Adı")]
    public string Ad { get; set; } = string.Empty;

    // Örn: Kedi, Köpek, Kuş
    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Türü")]
    public string Tur { get; set; } = string.Empty;

    [StringLength(50)]
    [Display(Name = "Irkı")]
    public string? Irk { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly DogumTarihi { get; set; }

    [Range(0.01, 500, ErrorMessage = "Kilo 0.01 ile 500 kg arasında olmalıdır.")]
    [Column(TypeName = "decimal(6,2)")]
    [Display(Name = "Kilo (kg)")]
    public decimal Kilo { get; set; }

    [Display(Name = "Fotoğraf")]
    public string? FotografYolu { get; set; }

    // Sahibi: yetkilendirme için çok önemli.
    // Bir üye yalnızca SahipId'si kendisine eşit olan hayvanları görebilir.
    [Required]
    public string SahipId { get; set; } = string.Empty;
    public ApplicationUser? Sahip { get; set; }

    // Yaş, doğum tarihinden hesaplanır (örn: "2 yıl 3 ay"). Veritabanına yazılmaz.
    [NotMapped]
    public string Yas
    {
        get
        {
            var bugun = DateOnly.FromDateTime(DateTime.Today);
            var ay = (bugun.Year - DogumTarihi.Year) * 12 + bugun.Month - DogumTarihi.Month;
            // Bu ayki doğum günü henüz gelmediyse son ay dolmamıştır.
            if (bugun.Day < DogumTarihi.Day)
            {
                ay--;
            }

            if (ay < 1)
            {
                return "1 aydan küçük";
            }

            if (ay < 12)
            {
                return $"{ay} ay";
            }

            return ay % 12 == 0 ? $"{ay / 12} yıl" : $"{ay / 12} yıl {ay % 12} ay";
        }
    }

    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
