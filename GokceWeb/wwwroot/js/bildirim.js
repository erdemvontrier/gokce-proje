// Menüdeki sayıları 15 saniyede bir yeniler
async function bildirimleriYenile() {
    try {
        const cevap = await fetch('/SiparisYonetimi/Sayilar');
        const sayilar = await cevap.json();
        yaz('siparis-sayisi', sayilar.siparis);
        yaz('istek-sayisi', sayilar.istek);
    } catch {
        // Bağlantı yoksa bir sonraki denemeyi bekle
    }
}

function yaz(id, sayi) {
    const rozet = document.getElementById(id);
    rozet.textContent = sayi;
    rozet.hidden = sayi === 0;
}

bildirimleriYenile();
setInterval(bildirimleriYenile, 15000);