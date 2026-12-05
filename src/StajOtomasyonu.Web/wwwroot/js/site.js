// Sitenin ortak JavaScript kodları bu dosyaya yazılır.
// Sayfaya özel kodlar ilgili view içindeki "Scripts" bölümüne eklenir.

// İş yeri sorumlusunun onay doğrulama kodu: kod e-postaya gönderilir, sayfa yenilenmez
// (Form 4 doldurulurken yazılanlar kaybolmasın diye).
document.addEventListener("click", async (e) => {
    const dugme = e.target.closest("[data-onay-kodu-gonder]");
    if (!dugme) return;

    const kutu = dugme.closest("[data-onay-kodu]");
    const mesaj = kutu.querySelector("[data-onay-kodu-mesaj]");
    const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value ?? "";
    dugme.disabled = true;
    mesaj.className = "small text-secondary";
    mesaj.textContent = "Gönderiliyor…";
    try {
        const r = await fetch(kutu.dataset.adres, { method: "POST", headers: { "RequestVerificationToken": token } });
        const s = await r.json();
        mesaj.className = "small " + (s.basarili ? "text-success" : "text-danger");
        mesaj.textContent = s.mesaj;
        if (s.demoKod) {
            const demo = document.createElement("span");
            demo.className = "d-block text-warning-emphasis";
            demo.innerHTML = '<i class="bi bi-cone-striped"></i> Demo modu (e-posta sunucusu yok): kod <code class="fs-6"></code>';
            demo.querySelector("code").textContent = s.demoKod;
            mesaj.appendChild(demo);
        }
        document.querySelector('input[name="kod"]:not([type="hidden"])')?.focus();
    } catch {
        mesaj.className = "small text-danger";
        mesaj.textContent = "Kod gönderilemedi; bağlantınızı kontrol edip tekrar deneyiniz.";
    }
    // Yeniden gönderim 60 saniyede bir yapılabilir (sunucu da kontrol eder)
    setTimeout(() => { dugme.disabled = false; }, 60000);
});
