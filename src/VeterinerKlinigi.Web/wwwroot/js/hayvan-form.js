// Fotoğrafı göndermeden önce tarayıcıda kontrol eder. Sunucu ayrıca kontrol eder.
$(function () {
    $.validator.addMethod("fotograf", function (deger, alan) {
        const dosya = alan.files[0];
        if (!dosya) {
            return true; // fotoğraf zorunlu değil
        }
        return /\.(jpe?g|png|webp)$/i.test(dosya.name) && dosya.size <= 2 * 1024 * 1024;
    }, "jpg, png veya webp seçin, en fazla 2 MB.");

    $("#Fotograf").rules("add", { fotograf: true });
});
