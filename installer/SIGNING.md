# Kod İmzalama (Authenticode) – Seçenekler ve Süreç

> **Mevcut durum:** Brosshair ikilileri **imzasızdır**. Bu ortamda geçerli bir kod imzalama
> sertifikası, özel anahtar veya HSM erişimi yok; bu nedenle imzalama **yapılmadı**.
> Aşağıdaki süreç, sertifika sağlandığında uygulanmak üzere hazırlanmıştır.

## 1. Seçeneklerin Karşılaştırması (Aralık 2026 itibarıyla)

| Seçenek | Ücret | Sertifikadaki yayıncı | Uygunluk | Brosshair için değerlendirme |
|---|---|---|---|---|
| **SignPath Foundation** | **Ücretsiz** (uygun OSS projeleri) | SignPath Foundation | OSI lisansı, bakımlı ve yayınlanmış proje, MFA, yayın başına manuel onay, imzalama politikası, çalıştırılabilir uygulamalarda doğrulanabilir itibar | Tek gerçekçi ücretsiz yol. Başvuru ve kabul zorunlu; kabul garanti değil. |
| **OSSign** | **Ücretsiz** (uygun OSS) | OSSign | OSI lisansı, en az 6 ay aktivite, herkese açık CI | Başvurular, yüksek iş yükü nedeniyle **askıya alınmış** durumda (ossign.org). |
| **Necessary Code Signing** | Ücretsiz (seçilen projeler) | Necessary Innovations AB | Kurumsal/tanınmış OSS, kimlik ve adres doğrulaması | **Oyunla ilgili yazılımlar açıkça reddediliyor**; Brosshair için uygun değil. |
| **Azure Artifact Signing** (eski adı Trusted Signing) | **Ücretli:** 9,99 USD/ay (Basic, 5.000 imza) | Proje/kuruluş | Azure aboneliği, kimlik doğrulaması; bireyler yalnızca ABD/Kanada | Ücretsiz değil. Bölge kısıtları var. |
| **OV kod imzalama sertifikası** (DigiCert, Sectigo vb.) | **Ücretli:** ~150–300 USD/yıl + HSM/token | Sertifika sahibi | Tüzel kişi veya birey kimlik doğrulaması | Ücretsiz değil; 2023'ten beri anahtar HSM/token gerektiriyor. |
| **EV kod imzalama sertifikası** | **Ücretli:** 400 USD+/yıl | Sertifika sahibi | Daha sıkı kimlik doğrulaması | Ücretsiz değil; 2024'ten beri SmartScreen'de anlık atlama sağlamıyor. |
| **Microsoft Store (MSIX)** | Ücretsiz (Store yeniden imzalar) | Microsoft Store | Store üzerinden dağıtım | EXE kurulumu için geçerli değil; MSI/EXE Store'a gönderilirse yayıncı yine imzalamak zorunda. |
| **Kendinden imzalı sertifika** | Ücretsiz | Siz | Yok | Yalnızca geliştirme/test; son kullanıcıda güvenilmez, SmartScreen engeller. |

**Önemli:** SignPath, kendi adına sertifika düzenleyen bir Sertifika Otoritesi değildir; sertifika
SignPath Foundation adına düzenlenir ve özel anahtar SignPath'in HSM'inde tutulur. Bu nedenle
SignPath üzerinden imzalama, yerel `signtool` ile değil SignPath.io iş akışıyla yapılır.

## 2. SignPath Foundation Güncel Şartları (signpath.org/terms.html)

Ücretsiz OSS aboneliği için:

- Zararlı yazılım veya istenmeyen program içermemeli.
- Tüm bileşenler OSI onaylı açık kaynak lisansında olmalı (Brosshair: **MIT**).
- Tescilli/çift lisanslı bileşen olmamalı.
- Aktif bakımda ve imzalanacak biçimde **yayınlanmış** olmalı.
- İşlevselliği indirme sayfasında veya mağaza kaydında belgelenmiş olmalı.
- Ekip üyeleri SignPath ve kaynak deposu için MFA kullanmalı.
- Yazar / gözden geçiren / onaylayan rolleri tanımlanmalı.
- Proje ana sayfasında "Code signing policy" bölümü, ekip rolleri, sağlayıcı bilgisi ve gizlilik
  politikası bulunmalı.
- Her sürüm için manuel imzalama onayı verilmeli.
- Çalıştırılabilir uygulamalar için doğrulanabilir bir itibar aranır; kabul **takdire bağlıdır**.

Brosshair'in şu anki durumu: MIT lisansı, herkese açık GitHub deposu, CI iş akışı ve yayınlanmış
v1.0.0 sürümü mevcut. Eksikler: proje ana sayfasında resmi imzalama politikası/rol tanımları,
SignPath başvurusu ve kabulü. Oyun nişangahı/katman yazılımı olması SignPath şartlarında açıkça
yasaklanmış değildir, ancak "itibar" değerlendirmesi kabulü belirsiz bırakır.

## 3. İmzalama Süreci (sertifika sağlandığında)

### Yerel PFX veya sertifika deposu (kendi OV sertifikanız varsa)

Ön koşullar: Windows SDK (`signtool.exe`), sertifika + özel anahtar (PFX veya sertifika deposu).

```powershell
# Sertifika deposundaki parmak izi ile (PFX dosyası diske yazılmaz):
.\installer\build-setup.ps1 -SignThumbprint <SHA1-PARMACIZI>

# PFX ile (parola ortam değişkeninden okunur, komut satırına yazılmaz):
$env:BROSSHAIR_PFX_PASSWORD = '<parola>'
.\installer\build-setup.ps1 -SignPfx C:\secure\brosshair.pfx
```

`build-setup.ps1` imzalama sırasını doğru uygular:

1. `Brosshair.exe` imzalanır (yayın dizininde).
2. Payload ZIP imzalı uygulamadan yeniden paketlenir.
3. Uninstaller derlenir ve **Setup'tan önce** imzalanır.
4. Setup, imzalı payload + imzalı uninstaller ile derlenir (SHA-256 sabitleri bu imzalı dosyalardan üretilir).
5. Setup imzalanır ve `signtool verify /pa` ile doğrulanır.
6. Setup ve Uninstaller için `.sha256` raporları yeniden üretilir.

> Sıra kritiktir: `Brosshair.exe` veya uninstaller Setup derlendikten **sonra** imzalanırsa,
> Setup'ın içine gömülen SHA-256 değerleri eskir ve kurulum bütünlük doğrulamasında durur.

Doğrulama:

```powershell
Get-AuthenticodeSignature .\artifacts\setup\Brosshair-Setup.exe | Format-List
Get-FileHash .\artifacts\setup\Brosshair-Setup.exe -Algorithm SHA256
```

### SignPath Foundation (ücretsiz, onaylanırsa)

Özel anahtar HSM'de olduğu için yerel `signtool` kullanılamaz. Süreç:

1. signpath.org/apply üzerinden başvuru (depo URL'si, indirme sayfası, açıklama).
2. Kabul sonrası SignPath.io'da proje ve imzalama politikası yapılandırması.
3. GitHub Actions iş akışında SignPath eylemi ile yapıyı gönderip imzalı çıktıyı alma.
4. Her sürüm için yetkili bir ekip üyesinin manuel onayı.
5. İmzalı çıktılar için SHA-256 raporlarını yeniden üretme.

### Ücretli Azure Artifact Signing

Azure aboneliği ve kimlik doğrulaması gerekir; aylık ücretlidir. SignTool yerine Azure CLI /
Artifact Signing istemcisiyle imzalanır. Ücretsiz bir seçenek değildir.

## 4. Güvenlik Notları

- PFX dosyasını, parolasını veya sertifika parmak izini depoya **eklemeyin**.
- Parolayı komut satırı yerine ortam değişkeni veya güvenli bir kasada tutun.
- İmzalama sonrası hash'leri yeniden üretin; eski `.sha256` dosyalarını yayınlamayın.
- İmza, davranışsal antivirüs tespitlerini sihirli biçimde ortadan kaldırmaz; itibar zamanla oluşur.
- Kendinden imzalı sertifikayla yayın yapmayın; son kullanıcıda güvenilir değildir.
