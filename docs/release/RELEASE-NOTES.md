# Brosshair v1.1.0

**Sürüm:** v1.1.0 · **Tarih:** 14 Aralık 2026

Bu sürüm, kurulum ve kaldırma altyapısında güvenlik ve bütünlük iyileştirmeleri içerir.

## Güvenlik ve güvenilirlik

- Kurulum paketi ve gömülü kaldırma aracı çalıştırılmadan önce **SHA-256 ile doğrulanır**;
  uyuşmazlıkta kurulum güvenlik hatasıyla durur.
- Kurulan `Brosshair.exe` dosyası da bütünlük doğrulamasından geçer.
- Kaldırma yalnızca Windows'ta kayıtlı kurulum klasöründe çalışır; `/FROM` ile rastgele bir
  klasörün silinmesi engellenir.
- Kaldırma, kurulumun yazdığı dosyaları `install-manifest.txt` üzerinden siler; kullanıcı
  dosyaları korunur. Eski (manifestiz) kurulumlarda yalnızca bilinen uygulama dosyaları silinir.
- Junction/reparse point'ler çıkarılan ve silinen yollar boyunca takip edilmez.
- Kısayollar yalnızca Brosshair'e aitse kaldırılır.
- Kabuk tabanlı kendini silme (`cmd.exe`, `ping`, `rmdir`, `del`) kaldırıldı.
- Yönetici izni gerekmez: `asInvoker`, yalnızca `HKCU` ve kullanıcı profili kullanılır.
- Yönetici olmayan oturumda çalışan kaldırıcı kendini silemezse kalan dosya kullanıcıya
  açıkça bildirilir; sessiz kaldırmada `%TEMP%\Brosshair-Setup.log` dosyasına yazılır.

## Kurulum

- Sessiz kurulum: `Brosshair-Setup.exe /S /NOLAUNCH`
- Klasör seçimi: `/DIR=<yol>`
- Kaldırma: `Brosshair-Setup.exe /S /UNINSTALL` veya `Brosshair-Uninstall.exe /S`

## Bilinen sınırlamalar

- İkililer **henüz kod imzalı değildir**; Windows SmartScreen uyarısı görülebilir.
- VirusTotal'de 67 motorun 66'sı tespit yapmadı; tek uyarı Trapmine'ın ML tabanlı
  `Malicious.moderate.ml.score` değerlendirmesidir. Mevcut kanıtlara göre bunu **muhtemel bir
  yanlış pozitif** olarak değerlendiriyoruz (yerel Defender taraması temiz, kaynak açık).
- Temiz bir Windows VM'inde uçtan uca test yapılmadı.

## Dosyalar ve SHA-256

| Dosya | Boyut | SHA-256 |
|---|---|---|
| `Brosshair-Setup.exe` | 64,89 MB | `4589646a609bbf45601b93879ac72ed4ba9d50c08fada641fa825a416dfc25d0` |
| `Brosshair-Uninstall.exe` | 0,08 MB | `7104476d6ca8be269af2bd2305305c39c00350cf0021efc7699bca91aaf9b6ef` |
| `Brosshair-Windows-x64.zip` | 64,73 MB | `33ae23b398c09dff503124209cfa7850c561ab54b383f3986ceef5dbc71f6e5e` |

Doğrulama:

```powershell
Get-FileHash .\Brosshair-Setup.exe -Algorithm SHA256
```
