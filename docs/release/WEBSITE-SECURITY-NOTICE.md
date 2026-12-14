# Web Sitesi Güvenlik Bilgilendirmesi (Hazır Metin – Henüz Yerleştirilmedi)

> Bu metin indirme butonunun hemen altına/yanına, görünür bir uyarı kutusu veya kısa bir
> "Güvenlik bilgilendirmesi" bölümü olarak yerleştirilmek üzere hazırlanmıştır. Site kaynağı bu
> depoda bulunmadığı için yayına alınmamıştır.

## Türkçe

**Güvenlik bilgilendirmesi – kurulum dosyası**

- VirusTotal taramasında **67 motorun 66'sı tespit yapmadı**. Tek uyarı, makine öğrenmesi tabanlı
  bir sezgisel motor olan **Trapmine**'dan geldi (`Malicious.moderate.ml.score`).
- Mevcut bilgilere göre bunun **muhtemel bir yanlış pozitif** olduğunu değerlendiriyoruz: dosya
  açık kaynaklıdır, yerel Windows Defender taraması temizdir ve kurulum/kaldırma davranışları
  denetlenmiştir. Yine de hiçbir tarama sonucu gizlenmiyor; şüpheniz varsa dosyayı çalıştırmadan
  önce kendiniz de tarayabilirsiniz.
- Dosya **dijital olarak imzasızdır**. Windows SmartScreen ilk çalıştırmada "Bilinmeyen yayıncı"
  uyarısı gösterebilir; "Daha fazla bilgi" → "Yine de çalıştır" ile devam edebilirsiniz.
- İndirdiğiniz dosyanın SHA-256 değerini doğrulayın:

```
Brosshair-Setup.exe
4589646a609bbf45601b93879ac72ed4ba9d50c08fada641fa825a416dfc25d0

Brosshair-Windows-x64.zip
33ae23b398c09dff503124209cfa7850c561ab54b383f3986ceef5dbc71f6e5e
```

PowerShell ile:

```powershell
Get-FileHash .\Brosshair-Setup.exe -Algorithm SHA256
```

VirusTotal'de hash ile sorgulama:
`https://www.virustotal.com/gui/search/4589646a609bbf45601b93879ac72ed4ba9d50c08fada641fa825a416dfc25d0`

## English

**Security notice – installer**

- On VirusTotal, **66 of 67 engines reported no detection**. The only flag came from
  **Trapmine**, a machine-learning heuristic engine (`Malicious.moderate.ml.score`).
- Based on the available evidence we assess this as a **likely false positive**: the project is
  open source, a local Windows Defender scan is clean, and the installer/uninstaller behavior has
  been audited. We do not hide any scan result; you can scan the file yourself before running it.
- The file is **not digitally signed**. Windows SmartScreen may show an "Unknown publisher"
  warning on first launch; choose "More info" → "Run anyway" to continue.
- Verify the SHA-256 of the downloaded file:

```
Brosshair-Setup.exe
4589646a609bbf45601b93879ac72ed4ba9d50c08fada641fa825a416dfc25d0

Brosshair-Windows-x64.zip
33ae23b398c09dff503124209cfa7850c561ab54b383f3986ceef5dbc71f6e5e
```

PowerShell:

```powershell
Get-FileHash .\Brosshair-Setup.exe -Algorithm SHA256
```

VirusTotal lookup by hash:
`https://www.virustotal.com/gui/search/4589646a609bbf45601b93879ac72ed4ba9d50c08fada641fa825a416dfc25d0`

## Sade HTML Bloğu (mevcut CSS'i kullanır, satır içi stil yok)

Aşağıdaki blok yalnızca mevcut başlık/paragraf/liste öğelerini kullanır; sitenin stilini ezmez.
İndirme bölümünün hemen altına yerleştirilebilir.

```html
<section aria-labelledby="security-notice">
  <h2 id="security-notice">Güvenlik bilgilendirmesi / Security notice</h2>
  <p>
    VirusTotal: <strong>1/67</strong> — 66 engines reported no detection. The single flag is
    Trapmine's ML-based heuristic (<code>Malicious.moderate.ml.score</code>), which we assess as a
    <strong>likely false positive</strong>. / VirusTotal: <strong>1/67</strong> — 67 motorun 66'sı
    tespit yapmadı; tek uyarı Trapmine'ın ML tabanlı sezgisel motorundan geliyor ve bunu
    <strong>muhtemel yanlış pozitif</strong> olarak değerlendiriyoruz.
  </p>
  <p>
    This build is not digitally signed, so Windows SmartScreen may warn you. /
    Bu yapı dijital olarak imzasız olduğu için Windows SmartScreen uyarabilir.
  </p>
  <p>
    SHA-256 (<code>Brosshair-Setup.exe</code>):
    <code>4589646a609bbf45601b93879ac72ed4ba9d50c08fada641fa825a416dfc25d0</code><br />
    SHA-256 (<code>Brosshair-Windows-x64.zip</code>):
    <code>33ae23b398c09dff503124209cfa7850c561ab54b383f3986ceef5dbc71f6e5e</code>
  </p>
  <p>
    Verify with <code>Get-FileHash .\Brosshair-Setup.exe -Algorithm SHA256</code> /
    <code>Get-FileHash .\Brosshair-Setup.exe -Algorithm SHA256</code> ile doğrulayın.
  </p>
</section>
```
