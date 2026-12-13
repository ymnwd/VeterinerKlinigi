namespace VeterinerKlinigi.Web.Models;

// Sistemdeki rol adları. Elle yazarken hata yapmamak için sabit olarak tutuyoruz.
public static class Roller
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Uye";

    // REST API için yetki kuralının adı (Program.cs içinde tanımlı).
    public const string ApiPolitikasi = "Api";
}
