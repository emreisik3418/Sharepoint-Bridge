using System.ComponentModel.DataAnnotations;

namespace NPrintingSharePointBridge.Core.Configuration;

/// <summary>
/// Klasör ve dosya yaşam döngüsü ayarları (eski locations.properties karşılığı).
/// </summary>
public sealed class BridgeOptions
{
    public const string SectionName = "Bridge";

    /// <summary>NPrinting'in PDF bıraktığı klasör (eski: filePath).</summary>
    [Required]
    public string InboxFolder { get; set; } = string.Empty;

    /// <summary>Başarıyla yüklenen dosyaların taşındığı klasör (eski: backupPath).</summary>
    [Required]
    public string BackupFolder { get; set; } = string.Empty;

    /// <summary>Yüklenemeyen dosyaların taşındığı klasör. Tekrar denemek için dosyayı Inbox'a geri taşımak yeterli.</summary>
    [Required]
    public string FailedFolder { get; set; } = string.Empty;

    /// <summary>Hiçbir rapor tanımıyla eşleşmeyen dosyaların taşındığı klasör.</summary>
    [Required]
    public string UnmatchedFolder { get; set; } = string.Empty;

    public string FileFilter { get; set; } = "*.pdf";

    /// <summary>Yedek dosya adı şablonu. Varsayılan eski davranışla aynıdır: dosyaAdi.pdf_yyyy_MM_dd-HH_mm_ss</summary>
    [Required]
    public string BackupFileNameTemplate { get; set; } = "{fileName}_{now:yyyy_MM_dd-HH_mm_ss}";

    /// <summary>Yedek klasöründe bu kadar gün ve daha eski dosyalar silinir (eski: elapsedDays &gt;= 6).</summary>
    [Range(1, 3650)]
    public int BackupRetentionDays { get; set; } = 6;

    public TimeSpan BackupCleanupInterval { get; set; } = TimeSpan.FromHours(1);

    /// <summary>FileSystemWatcher olay kaçırırsa diye Inbox'ın periyodik tam taranma aralığı.</summary>
    public TimeSpan RescanInterval { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>Dosya boyutunun değişmemesi beklenen süre (NPrinting yazmayı bitirdi mi kontrolü).</summary>
    public TimeSpan FileStableDelay { get; set; } = TimeSpan.FromSeconds(3);

    public TimeSpan FileReadyTimeout { get; set; } = TimeSpan.FromMinutes(10);

    [Range(1, 10)]
    public int MaxUploadAttempts { get; set; } = 3;

    /// <summary>Denemeler arası bekleme; her denemede doğrusal artar (5sn, 10sn, ...).</summary>
    public TimeSpan UploadRetryDelay { get; set; } = TimeSpan.FromSeconds(5);
}
