using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.Models;

// Randevu alma ve düzenleme formu.
// Süre, ücret ve durum burada yok: kullanıcı belirleyemez, serviste atanır.
public class RandevuFormModel
{
    [Required(ErrorMessage = "Lütfen bir hayvan seçin.")]
    [Display(Name = "Evcil Hayvan")]
    public int? EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Lütfen bir hizmet seçin.")]
    [Display(Name = "Hizmet")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "Lütfen bir veteriner seçin.")]
    [Display(Name = "Veteriner")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "Tarih zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Tarih")]
    public DateOnly? Tarih { get; set; }

    [Required(ErrorMessage = "Saat zorunludur.")]
    [Display(Name = "Saat")]
    public TimeOnly? Saat { get; set; }
}
