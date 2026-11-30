# Sanal Makine Olarak Teslim (VirtualBox + Ubuntu)

Staj Otomasyonu'nun dört bölümü (Bilgisayar, Elektrik-Elektronik, Makine, Mekatronik) Docker kurulu bir
Ubuntu sanal makinesinde çalışır; makine her açıldığında kendiliğinden başlar. Sanal makine tek bir `.ova`
dosyası olarak teslim edilir.

## 1. VirtualBox'ı kur

- https://www.virtualbox.org/wiki/Downloads adresinden **Windows hosts** sürümünü indirip kurun.
- Sanal makineyi kurarken bilgisayarı rahatlatmak için Docker Desktop'ı kapatabilirsiniz (görev çubuğu > Docker > Quit).

## 2. Ubuntu Desktop 24.04'ü indir

- https://ubuntu.com/download/desktop adresinden **Ubuntu 24.04 LTS** `.iso` dosyasını indirin (yaklaşık 6 GB).

## 3. Sanal makineyi oluştur

VirtualBox'ta **Yeni (New)**:

| Ayar | Değer |
|---|---|
| Ad | `StajOtomasyonu` |
| ISO Görüntüsü | indirdiğiniz Ubuntu `.iso` dosyası |
| Gözetimsiz kurulum (Unattended) | açık bırakın |
| Kullanıcı adı / şifre | `staj` / `Staj123!` |
| Konuk Eklentilerini kur (Guest Additions) | işaretleyin (ekran boyutu ve kopyala-yapıştır için) |
| Bellek | 4096 MB |
| İşlemci | 2 |
| Disk | 30 GB |

**Bitir** deyin. Ubuntu kendiliğinden kurulur (15-30 dakika) ve giriş ekranı gelir. `staj` kullanıcısıyla girin.

## 4. Projeyi kur (tek komut)

Ubuntu'da **Terminal**'i açın (Ctrl+Alt+T) ve sırayla yazın:

```
sudo apt update && sudo apt install -y git
git clone https://github.com/mrvebb/stajotomasyonu.git
cd stajotomasyonu
bash sanal-makine/kurulum.sh
```

Şifre sorulursa `Staj123!` yazın (yazarken ekranda görünmez). Kurulum 10-20 dakika sürer; sonunda dört bölümün
adresi "hazır" olarak listelenir ve masaüstüne **Staj Otomasyonu** kısayolu gelir.

## 5. Dene

- Masaüstündeki **Staj Otomasyonu** simgesine çift tıklayın (ilk seferde "Güven ve Başlat / Allow Launching" deyin).
  Tarayıcıda Teknoloji Fakültesi sayfası açılır.
- Sanal makineyi yeniden başlatıp sistemin kendiliğinden açıldığını kontrol edin (açılıştan sonra 1-2 dakika bekleyin).

## 6. Küçült ve kapat (isteğe bağlı ama önerilir)

`.ova` dosyası küçük olsun diye derleme artıklarını silin, sonra makineyi kapatın:

```
sudo docker builder prune -af
sudo apt clean
sudo poweroff
```

## 7. `.ova` olarak dışa aktar

VirtualBox'ta **Dosya > Sanal Aygıtı Dışa Aktar (File > Export Appliance)** > `StajOtomasyonu` seçin >
Biçim: **OVF 2.0**, dosya adı `StajOtomasyonu.ova` > **Dışa Aktar**. Çıkan dosya birkaç GB olur.

## Hocaya verilecek bilgiler

- `StajOtomasyonu.ova` dosyasını VirtualBox'ta **Dosya > Sanal Aygıtı İçe Aktar (Import Appliance)** ile açın.
- Ubuntu kullanıcısı: `staj` · şifre: `Staj123!`
- Açılıştan 1-2 dakika sonra masaüstündeki **Staj Otomasyonu** simgesine çift tıklayın.

| Bölüm | Adres |
|---|---|
| Teknoloji Fakültesi ve Bilgisayar Mühendisliği | http://localhost:5026 |
| Elektrik-Elektronik Mühendisliği | http://localhost:5027 |
| Makine Mühendisliği | http://localhost:5028 |
| Mekatronik Mühendisliği | http://localhost:5029 |

Demo hesapların şifresi `Staj123!`; her bölümün giriş sayfasında demo hesaplar listelenir. İşyeri sorumlusu onay kodu `1234`.
