using System.ComponentModel;
using System.Globalization;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using VeterinerKlinigi.Web.Dtos;
using VeterinerKlinigi.Web.Models;
using VeterinerKlinigi.Web.Services;

namespace VeterinerKlinigi.Web.Mcp;

// MCP araçları: yapay zekâ asistanının (Claude, VS Code vb.) çağırabildiği metotlar.
// Asistan hangi aracı ne zaman kullanacağını [Description] yazılarından anlar.
// Burada iş kuralı yoktur: MVC ve REST API ile aynı servisler çağrılır.
[McpServerToolType]
public class KlinikAraclari(
    IRandevuService randevuServisi,
    IEvcilHayvanService hayvanServisi,
    IVeterinerService veterinerServisi)
{
    [McpServerTool(Name = "hizmetleri_listele", ReadOnly = true)]
    [Description("Kliniğin hizmetlerini numarası (hizmetId), süresi ve ücretiyle listeler. " +
        "Diğer araçlara verilecek hizmetId buradan öğrenilir.")]
    public async Task<List<HizmetDto>> HizmetleriListele()
    {
        var hizmetler = await veterinerServisi.HizmetleriListeleAsync();
        return hizmetler.Select(HizmetDto.Olustur).ToList();
    }

    [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
    [Description("Belirli bir hizmet ve tarih için uygun veterinerleri (veterinerId ile) ve boş randevu saatlerini döner. " +
        "Liste boşsa o gün uygun saat yoktur.")]
    public async Task<List<UygunSaat>> UygunSaatler(
        [Description("Hizmet numarası. hizmetleri_listele aracından öğrenilir.")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde. Örnek: 2026-12-21")] string tarih)
    {
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
        {
            throw new McpException("Tarih geçersiz. Örnek: 2026-12-21");
        }

        if (!await veterinerServisi.HizmetVarMiAsync(hizmetId))
        {
            throw new McpException("Hizmet bulunamadı. Hizmet numaraları için hizmetleri_listele aracını kullanın.");
        }

        return await randevuServisi.UygunSaatlerAsync(hizmetId, gun);
    }

    [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
    [Description("Giriş yapan kullanıcının evcil hayvanının yapılmış ve yaklaşan aşılarını döner.")]
    public async Task<AsiTakvimiDto> AsiTakvimi(
        [Description("Hayvanın adı. Örnek: Pamuk")] string hayvanAdi,
        [Description("Hayvanın numarası. Sadece aynı adda birden fazla hayvan varsa gerekir.")] int? hayvanId = null)
    {
        var bulunan = await HayvanimiBulAsync(hayvanAdi, hayvanId);

        // Aşı kayıtlarıyla birlikte getir.
        var hayvan = await hayvanServisi.GetirAsync(bulunan.Id);
        return AsiTakvimiDto.Olustur(hayvan!);
    }

    [McpServerTool(Name = "randevu_olustur", ReadOnly = false, Destructive = false, Idempotent = false)]
    [Description("Giriş yapan kullanıcının evcil hayvanı için randevu oluşturur. Randevu 'Bekliyor' durumunda başlar, " +
        "klinik sonra onaylar. Saat uygun değilse randevu oluşmaz ve nedeni döner. " +
        "Önce uygun_saatler aracıyla boş saatlere bakılmalıdır.")]
    public async Task<RandevuDto> RandevuOlustur(
        [Description("Hayvanın adı. Örnek: Pamuk")] string hayvanAdi,
        [Description("Hizmet numarası. hizmetleri_listele aracından öğrenilir.")] int hizmetId,
        [Description("Veteriner numarası. uygun_saatler aracından öğrenilir.")] int veterinerId,
        [Description("Başlangıç tarihi ve saati (klinik saati), yyyy-MM-ddTHH:mm biçiminde. Örnek: 2026-12-21T10:00")] string baslangic,
        [Description("Hayvanın numarası. Sadece aynı adda birden fazla hayvan varsa gerekir.")] int? hayvanId = null)
    {
        string[] bicimler = ["yyyy-MM-ddTHH:mm", "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-dd HH:mm"];
        if (!DateTime.TryParseExact(baslangic, bicimler, CultureInfo.InvariantCulture, DateTimeStyles.None, out var zaman))
        {
            throw new McpException("Başlangıç zamanı geçersiz. Örnek: 2026-12-21T10:00");
        }

        var hayvan = await HayvanimiBulAsync(hayvanAdi, hayvanId);
        var sonuc = await randevuServisi.OlusturAsync(new RandevuFormModel
        {
            EvcilHayvanId = hayvan.Id,
            HizmetId = hizmetId,
            VeterinerId = veterinerId,
            Tarih = DateOnly.FromDateTime(zaman),
            Saat = TimeOnly.FromDateTime(zaman)
        });
        if (!sonuc.Basarili)
        {
            // Çakışma varsa servisin yazdığı neden asistana gider.
            throw new McpException(sonuc.Hata ?? "Randevu oluşturulamadı.");
        }

        var randevu = await randevuServisi.GetirAsync(sonuc.KayitId);
        return RandevuDto.Olustur(randevu!);
    }

    [McpServerTool(Name = "randevularim", ReadOnly = true)]
    [Description("Giriş yapan kullanıcının kendi hayvanlarına aldığı bütün randevuları durumlarıyla listeler.")]
    public async Task<List<RandevuDto>> Randevularim()
    {
        var randevular = await randevuServisi.BenimkilerAsync();
        return randevular.Select(RandevuDto.Olustur).ToList();
    }

    // Kullanıcının kendi hayvanını adıyla bulur. Başkasının hayvanı da "bulunamadı" cevabı alır.
    // McpException mesajı asistana hata olarak iletilir.
    private async Task<EvcilHayvan> HayvanimiBulAsync(string ad, int? id)
    {
        var hayvanlar = await hayvanServisi.AdiylaBulAsync(ad);
        if (id != null)
        {
            hayvanlar = hayvanlar.Where(h => h.Id == id).ToList();
        }

        if (hayvanlar.Count == 0)
        {
            throw new McpException($"'{ad}' adında bir hayvanınız bulunamadı.");
        }

        if (hayvanlar.Count > 1)
        {
            var secenekler = string.Join(", ", hayvanlar.Select(h => $"{h.Id} ({h.Tur}, {h.Yas})"));
            throw new McpException($"'{ad}' adında birden fazla hayvanınız var. hayvanId ile birini seçin: {secenekler}");
        }

        return hayvanlar[0];
    }
}
