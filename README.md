<p align="center"><img src="docs/branding/brosshair.png" width="84" alt="Brosshair logosu"></p>

<h1 align="center">Brosshair</h1>

<p align="center">
  <b>Türkçe</b> ·
  <a href="README.en.md">English</a>
</p>

<p align="center"><b>Windows için odaklı bir nişangah stüdyosu ve tıklamaları geçiren masaüstü katmanı.</b><br>
Oyunların üzerinde her zaman üstte kalan şeffaf nişangah; canlı önizleme, hazır ayarlar ve ince ayar.<br>
Windows 10/11 x64. Hesap, bulut veya telemetri gerekmez.</p>

<p align="center">
  <a href="https://github.com/yaazwav/Brosshair/releases"><b>İndir</b></a> ·
  <a href="#hızlı-başlangıç"><b>Hızlı başlangıç</b></a> ·
  <a href="#ekran-görüntüleri"><b>Ekran görüntüleri</b></a>
</p>

<p align="center">
  <a href="https://github.com/yaazwav/Brosshair/actions/workflows/ci.yml"><img src="https://github.com/yaazwav/Brosshair/actions/workflows/ci.yml/badge.svg" alt="CI durumu"></a>
  <a href="https://github.com/yaazwav/Brosshair/releases"><img src="https://img.shields.io/github/v/release/yaazwav/Brosshair?label=release" alt="Son sürüm"></a>
  <a href="#sistem-gereksinimleri"><img src="https://img.shields.io/badge/Windows-10%20%7C%2011%20x64-0078D4" alt="Windows 10/11 x64"></a>
  <a href="https://dotnet.microsoft.com/download/dotnet/10.0"><img src="https://img.shields.io/badge/.NET-10-512BD4" alt=".NET 10"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-3DA639" alt="MIT lisansı"></a>
</p>

<p align="center"><img src="docs/screenshots/home-dark.png" width="900" alt="Brosshair Ana Sayfa: etkin nişangah, katman durumu ve son kullanılanlar"><br>
<sub>Ana Sayfa: etkin nişangah, katman durumu ve son kullanılanlar.</sub></p>

Brosshair iki parçadan oluşur: oyunların üzerinde çizilen **şeffaf katman** ve onu yönettiğin **masaüstü stüdyosu**. Katman her zaman üstte kalır, fare tıklamalarını oyuna geçirir ve odağı asla çalmaz. Hazır ayarlarla başlayabilir, düzenleyicide her çizgiyi, rengi ve boşluğu canlı önizleme eşliğinde ince ayar yapabilirsin.

## Neler yapabilirsin

| Kullanım | Ne sağlar |
|---|---|
| **Masaüstü katmanı** | Tıklamaları geçiren, her zaman üstte kalan ve odağı çalmayan nişangah; çoklu monitör seçimi ve Per-Monitor v2 DPI desteği |
| **Nişangah düzenleme** | Sol/sağ/üst/alt çizgiler, merkez noktası, halka ve kare çerçeve; uzunluk, kalınlık, merkez boşluğu, renk, opaklık, döndürme ve X/Y kaydırma |
| **Hazır ayarlar** | Kategori filtreleri, favoriler, son kullanılanlar ve `BRX1` paylaşım kodlarıyla içe/dışa aktarma |
| **Kontrol** | Genel klavye kısayolları (varsayılan `Ctrl+Alt+F8` katman, `Ctrl+Alt+F9` gizle) ve sistem tepsisi menüsü |
| **Bağlantı** | İsteğe bağlı Discord Rich Presence; yalnızca yerel Discord IPC kullanılır, oyun verisi paylaşılmaz |
| **Görünüm** | Fluent tabanlı açık/koyu tema, Windows Mica arka planı ve özelleştirilebilir vurgu rengi |

## İndirme

İki seçenek de aynı uygulamayı içerir; yalnızca kurulum biçimi farklıdır.

| Seçenek | Ne zaman kullanmalısın? |
|---|---|
| **[Brosshair Setup.exe](https://github.com/yaazwav/Brosshair/releases/download/v1.1.0/Brosshair-Setup.exe)** | **Kolay kurulum.** Kısayolları oluşturur, Windows "Yüklü uygulamalar" listesine ekler ve oradan veya kendi kaldırma aracıyla temizlenebilir. Yönetici izni istemez. |
| **[Portable ZIP](https://github.com/yaazwav/Brosshair/releases/download/v1.1.0/Brosshair-Windows-x64.zip)** | **Kurulum gerektirmeyen kullanım.** ZIP'i bir klasöre çıkarıp `Brosshair.exe` çalıştır. Kaldırmak için klasörü silmen yeterli. |

> **Güvenlik bilgilendirmesi:** VirusTotal'de 67 motorun 66'sı tespit yapmadı; tek uyarı Trapmine'ın makine öğrenmesi tabanlı `Malicious.moderate.ml.score` değerlendirmesidir ve mevcut kanıtlara göre bunu **muhtemel yanlış pozitif** olarak değerlendiriyoruz. Dosya dijital olarak imzasız olduğu için Windows SmartScreen uyarısı görülebilir. İndirdiğin dosyanın SHA-256 değerini yanındaki `.sha256` dosyasıyla doğrula. Ayrıntı: [docs/release/WEBSITE-SECURITY-NOTICE.md](docs/release/WEBSITE-SECURITY-NOTICE.md).

Her iki dosya için de yanında `.sha256` bütünlük dosyası bulunur. Doğrulamak için:

```powershell
Get-FileHash .\Brosshair-Setup.exe -Algorithm SHA256
```

Setup, herhangi bir şeyi çalıştırmadan önce gömülü kurulum paketini ve kaldırma aracını SHA-256 ile doğrular; dosya değiştirilmişse kurulum güvenlik hatasıyla durur.

Windows SmartScreen, ikililer henüz kod imzalı olmadığı için ilk çalıştırmada "Bilinmeyen yayıncı" uyarısı gösterebilir; "Daha fazla bilgi" → "Yine de çalıştır" ile devam edebilirsin. İmzalama seçenekleri ve süreç [`installer/SIGNING.md`](installer/SIGNING.md) dosyasında.

## Kod imzalama politikası

Brosshair ikilileri şu an imzasızdır. Uygunluk onayı sonrası ücretsiz kod imzalama için [SignPath Foundation](https://signpath.org/)'a başvurulması planlanmaktadır; başvuru henüz gönderilmedi. Politika ve durum: [docs/release/CODE-SIGNING-POLICY.md](docs/release/CODE-SIGNING-POLICY.md).

## Hızlı başlangıç

1. **İndir:** yukarıdaki iki seçenekten birini kullan.
2. **Aç:** Setup.exe'yi çalıştır veya ZIP'i çıkarıp `Brosshair.exe`'yi başlat.
3. **Seç:** Kitaplık'tan bir nişangah seç veya Düzenleyici'de kendi nişangahını oluştur.
4. **Ayarla:** Katman sekmesinden monitörü ve ince konumu belirle, katmanı aç.
5. **Oyna:** Kısayollarla katmanı aç/kapat (`Ctrl+Alt+F8`) veya geçici olarak gizle (`Ctrl+Alt+F9`).

Ayarların otomatik kaydedilir; bir sonraki açılışta kaldığın yerden devam edersin.

## Ekran görüntüleri

| Kitaplık | Düzenleyici |
|---|---|
| ![Hazır ayarlar, kategoriler ve seçili nişangah önizlemesi](docs/screenshots/library-dark.png) | ![Canlı önizleme ve ince ayar kontrolleri](docs/screenshots/editor-dark.png) |
| **Ayarlar** | **Görünüm (açık tema)** |
| ![Sekmeli ayarlar: genel, katman, kısayollar, bağlantı, veri](docs/screenshots/settings-dark.png) | ![Tema, vurgu rengi ve erişilebilirlik seçenekleri](docs/screenshots/appearance-light.png) |

Ayrıca açık temanın ana sayfası: ![Ana Sayfa açık temada](docs/screenshots/home-light.png)

## Sistem gereksinimleri

| | |
|---|---|
| **İşletim sistemi** | Windows 10 veya Windows 11, 64-bit |
| **İndirme boyutu** | Setup.exe ≈ 65 MB · Portable ZIP ≈ 65 MB |
| **Disk alanı** | Kurulumdan sonra ≈ 155 MB |
| **Çalışma zamanı** | Ek kurulum gerekmez: uygulama .NET'i kendi içinde taşır (self-contained) |
| **Geliştirme** | .NET 10 SDK |
| **İsteğe bağlı** | Discord masaüstü uygulaması (Rich Presence için) |

## Kaldırma

- **Setup ile kurduysan:** Windows Ayarları → Uygulamalar → Yüklü uygulamalar → **Brosshair** → **Kaldır**. Kaldırma aracı varsayılan olarak ayarlarını, hazır ayarlarını ve yedeklerini korur; istersen bu verileri de silebilirsin.
- **Portable sürümde:** Uygulama klasörünü sil. Ayarları da temizlemek istersen `%APPDATA%\Brosshair` klasörünü kaldır.

## Gizlilik

Brosshair telemetri toplamaz ve hesap gerektirmez. İsteğe bağlı Discord Rich Presence yalnızca yerel Discord istemcisiyle konuşur; yalnızca etkin nişangah adı ve katman durumu paylaşılır. Ayarlar, hazır ayarlar ve günlükler `%APPDATA%\Brosshair` altında bu bilgisayarda kalır.

## Geliştirme

Kaynaktan derlemek ve test etmek için:

```powershell
git clone https://github.com/yaazwav/Brosshair.git
cd Brosshair
dotnet build Brosshair.slnx
dotnet test Brosshair.slnx
dotnet run --project src/Brosshair.App/Brosshair.App.csproj
```

Setup.exe üretmek için:

```powershell
powershell -ExecutionPolicy Bypass -File installer\build-setup.ps1
```

Proje yapısı:

| Klasör | İçerik |
|---|---|
| `src/Brosshair.App` | WPF arayüz, MVVM, temalar ve servisler |
| `src/Brosshair.Core` | Modeller, geometri, hazır ayar ve Discord protokol mantığı |
| `src/Brosshair.Infrastructure` | Depolama, ayar/hazır ayar depoları, günlükleme, Discord RPC |
| `src/Brosshair.Overlay` | Şeffaf katman penceresi ve nişangah çizimi |
| `installer` | Fluent Setup.exe ve kaldırma aracı |
| `tests` | Çekirdek, altyapı ve XAML kaynak testleri |

## Katkıda bulunma

Hata bildirimi ve öneriler için GitHub issue'larını kullan. Pull request göndermeden önce build ve testlerin geçtiğinden emin ol:

```powershell
dotnet build Brosshair.slnx
dotnet test Brosshair.slnx
```

## Lisans

[MIT](LICENSE)
