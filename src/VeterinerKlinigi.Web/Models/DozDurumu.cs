namespace VeterinerKlinigi.Web.Models;

// Aşının sonraki dozunun durumu. Ekranda renkli rozet olarak gösterilir.
public enum DozDurumu
{
    Yok,        // sonraki doz yok
    Yapildi,    // aynı aşı daha sonra tekrar yapılmış
    Gecikti,    // tarihi geçmiş
    Yaklasiyor, // 30 gün içinde
    Planlandi   // 30 günden sonra
}
