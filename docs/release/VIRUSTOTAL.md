# VirusTotal Kontrolü

> **Durum:** VirusTotal sonucu kullanıcı tarafından bildirildi: **1/67**. Tek tespit Trapmine:
> `Malicious.moderate.ml.score`. Bu belge hash'leri ve yükleme/doğrulama talimatlarını içerir.
> Hiçbir tespit gizlenmemiştir.

## Son paket SHA-256 değerleri

| Dosya | SHA-256 |
|---|---|
| `Brosshair-Setup.exe` | `4589646a609bbf45601b93879ac72ed4ba9d50c08fada641fa825a416dfc25d0` |
| `Brosshair-Uninstall.exe` | `7104476d6ca8be269af2bd2305305c39c00350cf0021efc7699bca91aaf9b6ef` |
| `Brosshair-Windows-x64.zip` (payload) | `33ae23b398c09dff503124209cfa7850c561ab54b383f3986ceef5dbc71f6e5e` |
| `Brosshair.exe` | `e880461c17381286b897ab5f4479889a9aa459a42fb3d405e0f8479010b87e86` |

## Mevcut tarama durumu

- Windows Defender (yerel, imza `1.465.81.0`): `artifacts/setup` ve payload ZIP → tehdit yok.
- VirusTotal: **1/67** (yalnızca Trapmine ML uyarısı). Diğer 66 motor tespit yapmadı.

## Hash ile rapor sorgulama (hesap gerekmez)

```
https://www.virustotal.com/gui/search/4589646a609bbf45601b93879ac72ed4ba9d50c08fada641fa825a416dfc25d0
```

## Dosya yükleme (hesap/onay gerekir)

1. https://www.virustotal.com adresinde oturum aç.
2. "Upload file" ile `artifacts/setup/Brosshair-Setup.exe` dosyasını yükle.
3. Rapor bağlantısını ve tüm motor sonuçlarını olduğu gibi kaydet.

API ile (`VT_API_KEY` ortamda):

```powershell
curl.exe --request POST `
  --url https://www.virustotal.com/api/v3/files `
  --header "x-apikey: $env:VT_API_KEY" `
  --form "file=@artifacts/setup/Brosshair-Setup.exe"
```

## Notlar

- Tek motorlu Defender taraması çok motorlu sonucun yerine geçmez.
- Tespit çıkarsa yanlış pozitif bildirimi: rapor sayfasındaki satıcı bağlantısı veya
  https://www.microsoft.com/wdsi/filesubmission
