using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Dtos;

public record YapilanAsiDto(string AsiAdi, DateOnly YapildigiTarih);

// Durum: Gecikti, Yaklasiyor veya Planlandi
public record YaklasanAsiDto(string AsiAdi, DateOnly DozTarihi, string Durum);

// Bir hayvanın aşı geçmişi ve sıradaki dozları.
public record AsiTakvimiDto(int HayvanId, string HayvanAdi, List<YapilanAsiDto> Gecmis, List<YaklasanAsiDto> Yaklasan)
{
    public static AsiTakvimiDto Olustur(EvcilHayvan hayvan)
    {
        var gecmis = hayvan.AsiKayitlari
            .OrderByDescending(a => a.YapildigiTarih)
            .Select(a => new YapilanAsiDto(a.AsiAdi, a.YapildigiTarih))
            .ToList();

        // Sonraki dozu olmayan veya zaten yapılmış olanlar listeye girmez.
        var yaklasan = hayvan.AsiKayitlari
            .Where(a => a.DozDurumu != DozDurumu.Yok && a.DozDurumu != DozDurumu.Yapildi)
            .OrderBy(a => a.SonrakiDozTarihi)
            .Select(a => new YaklasanAsiDto(a.AsiAdi, a.SonrakiDozTarihi!.Value, a.DozDurumu.ToString()))
            .ToList();

        return new AsiTakvimiDto(hayvan.Id, hayvan.Ad, gecmis, yaklasan);
    }
}
