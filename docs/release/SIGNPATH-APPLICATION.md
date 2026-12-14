# SignPath Foundation Başvuru Paketi (Hazırlık)

> **Durum: GÖNDERİLMEDİ.** Bu dosya yalnızca başvuru için gereken bilgileri ve yapılacakları
> toplar. Hiçbir hesap açılmadı, form gönderilmedi, sertifika talep edilmedi.

## Başvuru Bilgileri

| Alan | Değer | Durum |
|---|---|---|
| Proje adı | Brosshair | ✅ |
| Depo | https://github.com/yaazwav/Brosshair | ✅ |
| Lisans | MIT (OSI onaylı) | ✅ |
| İndirme sayfası | https://github.com/yaazwav/Brosshair/releases | ✅ |
| Açıklama | Windows için nişangah stüdyosu ve tıklamaları geçiren masaüstü katmanı | ✅ |
| Platform | Windows (WPF, .NET 10; kurulum aracı .NET Framework 4.8) | ✅ |
| Kod imzalama politikası | `docs/release/CODE-SIGNING-POLICY.md` | ✅ hazır, README'den bağlantı verilmeli |
| Başvuru adresi | https://signpath.org/apply | ⏳ insan tarafından yapılacak |
| Yetkili kişi | Depo sahibi `@yaazwav` | ⏳ onayı gerekli |
| Roller (yazar/gözden geçiren/onaylayan) | Henüz atanmadı | ⏳ ekip onayı gerekli |
| MFA (GitHub + SignPath) | Depodan doğrulanamaz | ⏳ her üye onaylamalı |

## Uygunluk Değerlendirmesi

| SignPath şartı | Brosshair durumu |
|---|---|
| Zararlı/istenmeyen yazılım içermemeli | ✅ Kaynakta gizleme/obfuscation yok; kurulum davranışları denetlendi |
| OSI onaylı lisans, ticari çift lisans yok | ✅ MIT |
| Tescilli bileşen yok | ✅ Proje kodu MIT; çalışma zamanı Microsoft .NET/system kütüphaneleri; geliştirme bağımlılıkları (xunit) dağıtılmıyor |
| Aktif bakım | ✅ Aktif geliştirme ve CI |
| Yayınlanmış olmalı | ✅ v1.0.0 GitHub release mevcut |
| İşlevsellik belgelenmiş | ✅ README.md / README.en.md |
| MFA | ⏳ doğrulanamıyor |
| Roller ve kod incelemesi | ⏳ tanımlanmalı |
| Yayın başına manuel onay | ⏳ süreç tanımlanmalı |
| Çalıştırılabilir uygulama için doğrulanabilir itibar | ⚠️ SignPath takdirine bağlı; kabul garanti değil |
| Otomatik/doğrulanabilir yapı | ⚠️ `build-setup.ps1` var; GitHub Actions'ta Setup üreten bir yayın iş akışı yok |

## Başvurudan Önce Yapılması Gerekenler

1. README'de "Code signing policy" bölümünü yayına al ve `docs/release/CODE-SIGNING-POLICY.md` dosyasına bağla.
2. Ekip üyelerini ve rolleri (yazar/gözden geçiren/onaylayan) yazılı olarak ata; her üyenin MFA kullandığını doğrula.
3. Setup üreten doğrulanabilir bir CI iş akışını depoya ekle (mevcut `ci.yml` yalnızca derleyip test ediyor).
4. SignPath hesabı aç ve https://signpath.org/apply formunu gönder (insan işlemi).
5. Kabul edilirse HSM tabanlı SignPath iş akışını yapılandır; yerel `signtool` kullanılamaz.

## Notlar

- SignPath sertifikası SignPath Foundation adına düzenlenir; kullanıcıların göreceği yayıncı
  "Brosshair" değil "SignPath Foundation" olur.
- Ücretsiz seçenek yalnızca bu programdır. Azure Artifact Signing (9,99 USD/ay) ve OV/EV
  sertifikaları ücretlidir; ücretsiz gibi sunulmamalıdır.
- Güncel şartlar: https://signpath.org/terms.html (Aralık 2026'da incelendi).
