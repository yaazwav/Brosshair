# Brosshair

Windows için şık bir nişangah (crosshair) stüdyosu ve tıklamaları geçiren masaüstü katmanı.

Brosshair, oyunların üzerinde görünen şeffaf bir katman çizer; bu katman her zaman üstte kalır, fare tıklamalarını oyuna geçirir ve odağı asla çalmaz. Hazır ayarlar, canlı önizleme ve ince ayar kontrolleriyle nişangahını dakikalar içinde kendine göre şekillendirebilirsin.

## Özellikler

- Tıklamaları geçiren, her zaman üstte kalan ve odağı çalmayan katman
- Çoklu monitör ve yüksek DPI desteği (Per-Monitor v2)
- Canlı önizlemeli nişangah düzenleyici: çizgiler, nokta, halka, kare, dış çizgi, renk, opaklık, döndürme ve kaydırma
- Hazır ayar kitaplığı, kategoriler, favoriler ve son kullanılanlar
- `BRX1` paylaşım kodlarıyla hazır ayar paylaşma
- Genel klavye kısayolları ve sistem tepsisi menüsü
- İsteğe bağlı Discord Rich Presence (yalnızca yerel Discord IPC; oyun verisi paylaşılmaz)
- Fluent tabanlı açık/koyu tema, Windows Mica arka planı

## Gereksinimler

- Windows 10 veya Windows 11 (x64)
- Geliştirme için **.NET 10 SDK**

## Derleme, test ve çalıştırma

```powershell
dotnet build Brosshair.slnx
dotnet test Brosshair.slnx
dotnet run --project src/Brosshair.App/Brosshair.App.csproj
```

Kendi kendine yeterli (self-contained) bir yayın çıktısı:

```powershell
dotnet publish src/Brosshair.App/Brosshair.App.csproj -c Release -r win-x64 --self-contained true
```

## Proje yapısı

| Klasör | İçerik |
| --- | --- |
| `src/Brosshair.App` | WPF arayüz, MVVM, temalar, servisler |
| `src/Brosshair.Core` | Modeller, geometri, hazır ayar ve Discord protokol mantığı |
| `src/Brosshair.Infrastructure` | Depolama, ayar/hazır ayar depoları, günlükleme, Discord RPC |
| `src/Brosshair.Overlay` | Şeffaf katman penceresi ve nişangah çizimi |
| `tests/Brosshair.Core.Tests` | Çekirdek birim testleri |
| `tests/Brosshair.App.Tests` | Depolama, XAML kaynak ve uygulama testleri |

## Veri konumu

Ayarlar, hazır ayarlar, günlükler ve yedekler kullanıcı profilinde tutulur:

```
%APPDATA%\Brosshair\
```

Bu klasörü uygulamadaki **Ayarlar → Veri** sekmesinden açabilirsin.

## Gizlilik

Brosshair telemetri toplamaz ve hesap gerektirmez. İsteğe bağlı Discord Rich Presence yalnızca yerel Discord istemcisiyle konuşur; yalnızca etkin nişangah adı ve katman durumu paylaşılır. Oyun verisi veya sistem bilgisi hiçbir yere gönderilmez.

## Katkı

Hata bildirimi ve öneriler için GitHub issue'larını kullan. Değişiklik göndermeden önce:

```powershell
dotnet build Brosshair.slnx
dotnet test Brosshair.slnx
```

## Lisans

[MIT](LICENSE)
