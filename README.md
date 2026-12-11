# NPrinting SharePoint Bridge (.NET 8)

NPrinting'in ürettiği PDF'leri bir klasörden alıp, `reports.json` içindeki kurallara göre kurum içi
`IDocumentService` (WSDL/WCF) üzerinden SharePoint'e yükleyen Windows servisi.
Eski Java uygulamasının (`nprinting-sharepoint-bridge`) yeniden yazımıdır.

## Proje yapısı

```
src/
  NPrintingSharePointBridge.Core            Kural motoru ve iş akışı (dış bağımlılık yok)
    Configuration/   BridgeOptions, DocumentServiceOptions, ReportCatalogOptions, ReportCatalogValidator
    Rules/           ReportMatcher, UploadPlanBuilder, TemplateRenderer, FileNameTokens
    Processing/      ReportFileProcessor, BackupCleaner, FileReadiness, FileMover
    Abstractions/    IDocumentUploader, IReportPublicationStore
  NPrintingSharePointBridge.Infrastructure  WCF istemcisi (IDocumentService), geçici kayıt deposu
  NPrintingSharePointBridge.Worker          Windows Service host, klasör dinleyici, appsettings.json, reports.json
tests/
  NPrintingSharePointBridge.Tests           xUnit; eski Java davranışını dosya adı örnekleriyle doğrular
```

## Akış

1. `FolderWatcherService`, Inbox klasörünü `FileSystemWatcher` ile dinler. Olay kaçırılmasına karşı klasörü dakikada bir de tarar.
2. Dosyanın boyutu sabitlenip kilidi kalkınca (NPrinting yazmayı bitirince) işleme alınır.
3. `ReportMatcher`, dosya adını `reports.json`'daki tanımlarla karşılaştırır. Regex tanımları önceliklidir; `FileNameContains`
   tanımlarından en uzun (en özel) eşleşen kazanır. Bu yüzden dosyadaki sıra sonucu etkilemez.
4. `UploadPlanBuilder`, tanımdaki her hedef için yol, dosya adı ve `Title|...` parametresini şablondan üretir.
5. Her hedefe yükleme yapılır (varsayılan 3 deneme). Zorunlu hedeflerin hepsi başarılıysa dosya `Backup`'a taşınır ve kayıt yazılır.
   Değilse `Failed` klasörüne, hiçbir tanımla eşleşmeyen dosya ise `Unmatched` klasörüne taşınır.
6. `BackupCleanupService`, 6 günden eski yedekleri siler (eski `clearBackups`).

`Failed` veya `Unmatched` klasöründeki bir dosyayı tekrar işletmek için Inbox'a geri taşımanız yeterli.

## Yeni rapor eklemek

`reports.json` dosyasındaki `Reports` dizisine bir kayıt ekleyin. Dosya kaydedildiğinde servis yeniden başlatılmadan devreye girer.

Dosya, takip kolaylığı için önce WebPath'e (Standard, Performans), sonra hedef yolun kök klasörüne
(`/AylikYonetimRaporlari`, `/GunlukYonetimRaporlari`, ...) ve rapor adına göre sıralıdır; gruplar arasında boş satır vardır.
Sıra eşleşmeyi etkilemediği için yeni raporu ait olduğu grupta alfabetik sıradaki yerine eklemeniz yeterli.
Aynı `FileNameContains` değerinin iki aktif raporda kullanılması doğrulamada hata verir.

```json
{
  "Name": "HaftalikSatisRaporu",
  "FileNameContains": "HaftalikSatisRaporu",
  "Targets": [
    { "WebPath": "Standard", "Path": "/SatisRaporlari/{date:yyyy}", "FileName": "{p0}_Haftalık Satış Raporu.pdf" }
  ]
}
```

Aynı PDF'i iki yere yüklemek için `Targets` dizisine ikinci bir hedef ekleyin. Başarısız olması dosyayı başarısız saymaması
gereken hedeflere `"Required": false` yazın.

Daha esnek eşleştirme için `FileNameContains` yerine regex kullanabilirsiniz. Adlandırılmış gruplar şablonda kullanılabilir:

```json
"FileNamePattern": "^(?<tarih>\\d{8})_\\d{4}_Satis_(?<bolge>\\w+)\\.pdf$",
"Targets": [ { "WebPath": "Standard", "Path": "/Satis/{bolge}", "FileName": "{tarih}_Satış_{bolge}.pdf" } ]
```

Yeni bir SharePoint alanı gerekiyorsa `appsettings.json` → `DocumentService:WebPaths` altına bir anahtar ekleyip hedefte o anahtarı kullanın.

### Şablon değerleri

| Değer | Örnek (`20241210_0700_BolgeRaporu.pdf`) |
|---|---|
| `{fileName}` | `20241210_0700_BolgeRaporu.pdf` |
| `{baseName}` / `{ext}` | `20241210_0700_BolgeRaporu` / `.pdf` |
| `{p0}`, `{p1}`, `{p2}`... | `_` ile bölünmüş parçalar: `20241210`, `0700`, `BolgeRaporu.pdf` (eski `fNameSplitted[i]`) |
| `{date}` / `{date:yyyy-MM}` | Dosya adının ilk 8 karakteri tarih olarak: `2024-12` |
| `{now:yyyy_MM_dd-HH_mm_ss}` | İşlem anı |
| `{grupAdi}` | Regex'teki adlandırılmış grup |

Olmayan bir değer kullanılırsa (ör. dosyada 4. parça yokken `{p3}`) dosya yanlış adla yüklenmez, `Failed` klasörüne taşınır.

### Doğrulama

Servis açılırken `reports.json` doğrulanır: tekrar eden isim, geçersiz regex, tanımsız WebPath, hatalı şablon,
içinde `TODO` geçen değer. Hata varsa servis başlamaz ve hangi raporun hangi alanının hatalı olduğunu loglar.
Testler de aynı dosyayı kullandığı için yeni bir rapora `LegacyBehaviorTests` içinde bir test satırı eklemeniz önerilir.

## Canlıya almadan önce doldurulacaklar

1. **appsettings.json → DocumentService:** `service.properties` içindeki `endpoint`, `siteUrl`, `userId`.
   (`webPath=/argus` ve `webPathPerformans=/performans` girildi.)
2. **appsettings.json → Bridge:** `locations.properties` içindeki `filePath` (InboxFolder) ve `backupPath` (BackupFolder).
3. **WSDL:** `IDocumentServiceContract.cs` içindeki parametre adlarını WSDL ile karşılaştırın (aşağıya bakın).

`reports.json` içindeki tüm klasör yolları `service.properties`'teki `path_*` değerlerinden dolduruldu.

## WSDL / IDocumentService

`Infrastructure/DocumentService/IDocumentServiceContract.cs`, Java'daki `uploadFileToPath` çağrısından çıkarılmış elle yazılmış bir sözleşmedir.
SOAP'ta parametre adları element adı olarak gittiğinden, adlar WSDL'deki `UploadFileToPath` isteğindeki adlarla birebir aynı olmalıdır.

Alternatif olarak istemciyi WSDL'den üretebilirsiniz:

```
dotnet tool install --global dotnet-svcutil
cd src/NPrintingSharePointBridge.Infrastructure
dotnet-svcutil http://<sunucu>/DocumentService.svc?wsdl --namespace "*,NPrintingSharePointBridge.Infrastructure.DocumentService.Generated" --outputDir DocumentService/Generated
```

Üretilen istemciyi kullanmak için yalnızca `WcfDocumentUploader.UploadAsync` metodunu değiştirmeniz yeterli. Başka hiçbir sınıf WCF'e bağımlı değil.

Kimlik doğrulama gerekiyorsa `DocumentService:SecurityMode` (`None`/`Transport`/`TransportCredentialOnly`) ve
`ClientCredentialType` (`None`/`Windows`/`Ntlm`) ayarlarını kullanın. `Windows`/`Ntlm` seçildiğinde servis hesabının kimliği kullanılır.

## Çalıştırma ve kurulum

```
dotnet test
dotnet run --project src/NPrintingSharePointBridge.Worker --environment Development

dotnet publish src/NPrintingSharePointBridge.Worker -c Release -r win-x64 --self-contained false -o C:\Services\NPrintingBridge
sc.exe create "NPrintingSharePointBridge" binPath= "C:\Services\NPrintingBridge\NPrintingSharePointBridge.exe" start= delayed-auto
sc.exe failure "NPrintingSharePointBridge" reset= 86400 actions= restart/60000/restart/60000/restart/60000
sc.exe start "NPrintingSharePointBridge"
```

Servis hesabının Inbox, Backup, Failed ve Unmatched klasörlerinde okuma/yazma/silme yetkisi olmalı. Loglar exe'nin yanındaki
`logs/` klasörüne günlük dosya olarak yazılır (30 gün saklanır).

## Eski uygulamadan farklar

| Konu | Eski (Java) | Yeni |
|---|---|---|
| Çalışma şekli | Tek seferlik çalışma (zamanlanmış görev) | Sürekli çalışan servis, dosya gelince işler |
| Rapor kuralları | 4 ayrı if/else zinciri, kodda sabit | `reports.json`, servis yeniden başlatılmadan değişir |
| Başarısız yükleme | Dosya yerinde kalır, her çalışmada tekrar denenir | 3 deneme, sonra `Failed` klasörü |
| Eşleşmeyen dosya | `path = null` ile servise gönderilir | `Unmatched` klasörü, servise gitmez |
| Yedekte aynı ad | `renameTo` sessizce başarısız, dosya yeniden yüklenir | Hedef ad `ad (1)` olarak seçilir |
| Kayıttaki URL | Orijinal dosya adı + her zaman `webPath` (Performans raporlarında yanlış link) | Gerçekten yüklenen ilk zorunlu hedefin adresi |
| DB kaydı | Toplu, çalışma sonunda | Dosya başına (şimdilik yalnızca log) |

## Eski koddan devralınan tuhaflıklar (bilinçli korundu)

- `acquireName` içinde ilk kontrol `contains("Haftalik")` olduğu için **IsBirimleriHaftalikGelisim** ve **IhtiyacTTKHaftalikTrendRaporu**
  için yazılmış özel adlar hiç kullanılmıyordu; dosyalar `{p0}_{p2}_{p3}` adıyla yükleniyordu. Bu davranış korundu. Özel adları istiyorsanız
  `reports.json`'da `FileName` alanını değiştirin (tanımın `Description` alanında yazıyor).
- Günlük Takip raporlarının standart yüklemesinin sonucu eski kodda yok sayılıyordu; yeni yapıda bu hedef `Required: false`.

## Açık sorular

1. **Yalnızca service.properties'te görülen raporlar:** Vadeli Mevduat Hacim Aralıkları (~50 şube/bölge), SLA analizleri,
   Executive Summary vb. Bunlar için `acquireName` kodunu görmediğim için varsayılan ad kuralı (`{p0}_{p2}`) kullanıldı.
   Eski kodda bu raporlara özel ad verildiyse ilgili `FileName` alanlarını güncelleyin.
2. **Hangi raporlar iki yere yükleniyor:** `uploadNewFiles` içindeki koşulların sağa taşan kısmı görünmedi.
   Varsayım: 4 Günlük Takip raporu Performans + Standart (standart `Required: false`), diğer performans raporları yalnızca Performans.
3. **SegmentBazindaTLVadesizRaporu:** `acquirePathPerformans` bu rapor için `null` döndürüyor; şimdilik `Enabled: false`.
4. **Güney Ege / Ege:** `GuneyEgeBolgeVadeliMevduat` adı `EgeBolgeVadeliMevduat` metnini içerir. Yeni yapıda en uzun eşleşme
   kazandığı için doğru klasöre gider. Eski kodda sıra properties'teki gibiyse Güney Ege dosyaları Ege klasörüne gidiyor olabilir.
5. Günlük Saha Gelişim ve Önemli Kalemler raporları eski kodda yorum satırındaydı; katalogda `Enabled: false` olarak duruyor.

## Sonraki adımlar

- **DB:** `IReportPublicationStore` için EF Core/Dapper uygulaması yazın (`REPORT_NAME`, `REPORT_URL`) ve
  `InfrastructureServiceCollectionExtensions` içindeki kaydı değiştirin.
- **Sbox / EnvironmentUtil:** Kodları gelince ayrı bir servis olarak eklenecek.
