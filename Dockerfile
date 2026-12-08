# =========================================================
# Staj Otomasyonu - Web uygulaması imajı
# İki aşamalı derleme: önce SDK ile derlenir, sonra yalnızca
# çalışma zamanını içeren küçük imaja kopyalanır.
# =========================================================

# ---- 1. aşama: derleme ----
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS derleme
WORKDIR /kaynak

# Önce yalnızca proje dosyaları kopyalanır; paketler değişmedikçe
# "restore" adımı Docker önbelleğinden gelir ve derleme hızlanır.
COPY StajOtomasyonu.sln ./
COPY src/StajOtomasyonu.Web/StajOtomasyonu.Web.csproj src/StajOtomasyonu.Web/
RUN dotnet restore src/StajOtomasyonu.Web/StajOtomasyonu.Web.csproj

# Kaynak kodun geri kalanı kopyalanır ve yayın (publish) çıktısı alınır
COPY src/ src/
RUN dotnet publish src/StajOtomasyonu.Web/StajOtomasyonu.Web.csproj -c Release -o /yayin --no-restore

# ---- 2. aşama: çalıştırma ----
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS calistirma
WORKDIR /app

# Türkiye saati (DateTime.Now) ve Türkçe kültür ayarları
ENV TZ=Europe/Istanbul \
    DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false \
    ASPNETCORE_URLS=http://+:8080

# Staj raporu PDF'i için yazı tipleri: Linux'ta Arial / Times New Roman yoktur;
# Liberation Sans / Serif aynı ölçülerdedir (Services/RaporPdfServisi.cs bunları seçer)
RUN apt-get update \
    && apt-get install -y --no-install-recommends fonts-liberation \
    && rm -rf /var/lib/apt/lists/*

# Yüklenen dosyalar ve oturum anahtarları için klasörler (volume olarak bağlanır)
RUN mkdir -p /app/App_Data/yuklemeler /app/App_Data/anahtarlar && chown -R app:app /app/App_Data

COPY --from=derleme /yayin .

# Güvenlik için root yerine imajdaki "app" kullanıcısı ile çalışılır
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "StajOtomasyonu.Web.dll"]
