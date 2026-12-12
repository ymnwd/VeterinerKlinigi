// Hizmet ve tarih seçilince boş saatleri sunucudan alır ve düğme olarak gösterir.
$(function () {
    const kutu = $("#uygun-saatler");

    function mesajYaz(mesaj) {
        kutu.empty().append($("<span class='text-muted'></span>").text(mesaj));
    }

    function saatleriGetir() {
        const hizmetId = $("#HizmetId").val();
        const tarih = $("#Tarih").val();
        if (!hizmetId || !tarih) {
            mesajYaz("Boş saatleri görmek için hizmet ve tarih seçin.");
            return;
        }

        $.getJSON(kutu.data("url"), { hizmetId: hizmetId, tarih: tarih, randevuId: kutu.data("randevu-id") })
            .done(function (veterinerler) {
                // Cevap gelene kadar seçim değiştiyse eski cevabı gösterme.
                if (hizmetId !== $("#HizmetId").val() || tarih !== $("#Tarih").val()) {
                    return;
                }
                listeyiCiz(veterinerler);
            })
            .fail(function () {
                mesajYaz("Saatler alınamadı, lütfen tekrar deneyin.");
            });
    }

    function listeyiCiz(veterinerler) {
        if (veterinerler.length === 0) {
            mesajYaz("Bu tarihte uygun saat yok. Başka bir tarih deneyin.");
            return;
        }

        kutu.empty();
        veterinerler.forEach(function (v) {
            // text() kullanıyoruz: isimde HTML olsa bile çalıştırılmaz.
            kutu.append($("<div class='fw-bold'></div>").text(v.veterinerAdi));
            const satir = $("<div class='mb-2'></div>");
            v.saatler.forEach(function (saat) {
                $("<button type='button' class='btn btn-sm btn-outline-primary m-1'></button>")
                    .text(saat)
                    .on("click", function () {
                        // Tıklanan saat ve veteriner forma yazılır.
                        $("#VeterinerId").val(v.veterinerId).valid();
                        $("#Saat").val(saat).valid();
                    })
                    .appendTo(satir);
            });
            kutu.append(satir);
        });
    }

    // Veteriner listesinde sadece seçilen hizmeti verenler görünsün.
    function veterinerleriSuz() {
        const hizmetId = $("#HizmetId").val();
        if (!hizmetId) {
            return;
        }

        $.getJSON(kutu.data("veteriner-url"), { hizmetId: hizmetId }).done(function (idler) {
            $("#VeterinerId option").each(function () {
                const uygun = this.value === "" || idler.includes(Number(this.value));
                $(this).prop("hidden", !uygun).prop("disabled", !uygun);
            });
            // Seçili veteriner bu hizmeti vermiyorsa seçimi temizle.
            if ($("#VeterinerId option:selected").prop("disabled")) {
                $("#VeterinerId").val("");
            }
        });
    }

    $("#HizmetId").on("change", veterinerleriSuz);
    $("#HizmetId, #Tarih").on("change", saatleriGetir);
    veterinerleriSuz();
    saatleriGetir();
});
