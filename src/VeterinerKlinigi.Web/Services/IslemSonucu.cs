namespace VeterinerKlinigi.Web.Services;

// Servislerin ekleme, güncelleme ve silme işlemlerinden döndürdüğü sonuç.
// Alan: hatanın formdaki hangi alana ait olduğu (boşsa genel hata).
// KayitId: yeni eklenen kaydın numarası (diğer işlemlerde 0).
public record IslemSonucu(bool Bulundu, string? Hata = null, string Alan = "", int KayitId = 0)
{
    public bool Basarili => Bulundu && Hata == null;

    public static readonly IslemSonucu Tamam = new(true);

    // Kayıt yok veya kullanıcının yetkisi yok. İkisi bilerek aynı:
    // böylece başkasına ait bir kaydın var olduğu bile anlaşılmaz.
    public static readonly IslemSonucu Bulunamadi = new(false);

    public static IslemSonucu Eklendi(int id) => new(true, KayitId: id);

    public static IslemSonucu Hatali(string mesaj, string alan = "") => new(true, mesaj, alan);
}
