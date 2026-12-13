namespace VeterinerKlinigi.Web.Dtos;

// Bir hizmetin rapor satırı.
// RandevuSayisi: iptal ve reddedilenler hariç. Ciro: sadece tamamlanan randevuların ücreti.
public record HizmetRaporuDto(string Hizmet, int RandevuSayisi, int TamamlananSayisi, decimal Ciro);
