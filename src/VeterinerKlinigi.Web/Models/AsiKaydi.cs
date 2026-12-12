using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinigi.Web.Models;

// Evcil hayvana yapılan bir aşının kaydı.
public class AsiKaydi
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Aşı adı en fazla 100 karakter olabilir.")]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly YapildigiTarih { get; set; }

    // Boş olabilir: tek dozluk aşılarda sonraki doz yoktur.
    [DataType(DataType.Date)]
    [Display(Name = "Sonraki Doz Tarihi")]
    public DateOnly? SonrakiDozTarihi { get; set; }

    // Sonraki dozun durumu. Veritabanına yazılmaz, her seferinde hesaplanır.
    [NotMapped]
    public DozDurumu DozDurumu
    {
        get
        {
            if (SonrakiDozTarihi == null)
            {
                return DozDurumu.Yok;
            }

            // Hayvanın aynı aşısı daha yeni bir tarihte yapıldıysa bu doz tamamlanmıştır.
            if (EvcilHayvan != null && EvcilHayvan.AsiKayitlari.Any(a =>
                    a.AsiAdi == AsiAdi && a.YapildigiTarih > YapildigiTarih))
            {
                return DozDurumu.Yapildi;
            }

            var bugun = DateOnly.FromDateTime(DateTime.Today);
            if (SonrakiDozTarihi < bugun)
            {
                return DozDurumu.Gecikti;
            }

            return SonrakiDozTarihi <= bugun.AddDays(30) ? DozDurumu.Yaklasiyor : DozDurumu.Planlandi;
        }
    }
}
