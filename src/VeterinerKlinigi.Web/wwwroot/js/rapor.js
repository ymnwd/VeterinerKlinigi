// Hizmet raporunu REST API'den alır ve tabloya yazar.
$(function () {
    const form = $("#rapor-form");
    const mesaj = $("#rapor-mesaj");

    function para(tutar) {
        return tutar.toLocaleString("tr-TR", { minimumFractionDigits: 2 }) + " TL";
    }

    function raporuGetir() {
        mesaj.text("");
        // Boş bırakılan tarih adrese eklenmez.
        const tarihler = {};
        form.serializeArray().forEach(function (alan) {
            if (alan.value) {
                tarihler[alan.name] = alan.value;
            }
        });

        $.getJSON(form.data("url"), tarihler)
            .done(tabloyuCiz)
            .fail(function (cevap) {
                // API'nin gönderdiği açıklama varsa onu göster.
                tabloyuCiz([]);
                mesaj.text(cevap.responseJSON?.detail ?? "Rapor alınamadı, lütfen tekrar deneyin.");
            });
    }

    function tabloyuCiz(satirlar) {
        const govde = $("#rapor-satirlar").empty();
        let randevu = 0, tamamlanan = 0, ciro = 0;

        satirlar.forEach(function (s) {
            // text() kullanıyoruz: isimde HTML olsa bile çalıştırılmaz.
            $("<tr></tr>")
                .append($("<td></td>").text(s.hizmet))
                .append($("<td class='text-end'></td>").text(s.randevuSayisi))
                .append($("<td class='text-end'></td>").text(s.tamamlananSayisi))
                .append($("<td class='text-end'></td>").text(para(s.ciro)))
                .appendTo(govde);
            randevu += s.randevuSayisi;
            tamamlanan += s.tamamlananSayisi;
            ciro += s.ciro;
        });

        $("#toplam-randevu").text(randevu);
        $("#toplam-tamamlanan").text(tamamlanan);
        $("#toplam-ciro").text(para(ciro));
    }

    form.on("submit", function (olay) {
        olay.preventDefault();
        raporuGetir();
    });
    raporuGetir();
});
