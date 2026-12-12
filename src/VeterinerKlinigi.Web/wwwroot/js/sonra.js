// "sonra" kuralı: alanın değeri, data-rule-sonra ile verilen alandan büyük olmalı.
// Tarih (2026-12-13) ve saat (09:00) metin olarak da doğru sırada karşılaştırılır.
$.validator.addMethod("sonra", function (deger, alan, digerAlan) {
    const diger = $(digerAlan).val();
    return !deger || !diger || deger > diger;
});
