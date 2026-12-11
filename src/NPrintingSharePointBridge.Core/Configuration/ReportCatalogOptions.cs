namespace NPrintingSharePointBridge.Core.Configuration;

/// <summary>
/// reports.json içindeki rapor kataloğu. Yeni rapor eklemek için Reports dizisine bir kayıt eklemek yeterlidir;
/// dosya kaydedildiğinde servis yeniden başlatılmadan devreye girer.
/// </summary>
public sealed class ReportCatalogOptions
{
    public const string SectionName = "ReportCatalog";

    /// <summary>
    /// Sıra önemli değildir: regex tanımları önceliklidir, FileNameContains tanımlarından en uzun eşleşen kazanır.
    /// Takip kolaylığı için dosya WebPath ve kök klasöre göre gruplanmış tutulur.
    /// </summary>
    public List<ReportDefinition> Reports { get; set; } = new();
}

public sealed class ReportDefinition
{
    public string Name { get; set; } = string.Empty;

    public bool Enabled { get; set; } = true;

    public string? Description { get; set; }

    /// <summary>Dosya adı bu metni içeriyorsa eşleşir (büyük/küçük harf duyarlı, eski String.contains davranışı).</summary>
    public string? FileNameContains { get; set; }

    /// <summary>Alternatif: Regex. Adlandırılmış gruplar şablonlarda {grupAdi} olarak kullanılabilir.</summary>
    public string? FileNamePattern { get; set; }

    /// <summary>Dosyanın yükleneceği hedefler. Aynı PDF birden fazla yere yüklenebilir (ör. Standard + Performans).</summary>
    public List<UploadTargetDefinition> Targets { get; set; } = new();
}

public sealed class UploadTargetDefinition
{
    public bool Enabled { get; set; } = true;

    /// <summary>DocumentService:WebPaths içindeki anahtar (ör. "Standard", "Performans").</summary>
    public string WebPath { get; set; } = "Standard";

    /// <summary>Web path altındaki klasör yolu (şablon desteklenir), ör. "/BolgePerformansRaporlari".</summary>
    public string Path { get; set; } = string.Empty;

    /// <summary>SharePoint'teki dosya adı şablonu, ör. "{p0}_Stratejik Ürün Primleri.pdf".</summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>Title meta verisi şablonu. Boşsa FileName ile aynı (eski davranış).</summary>
    public string? Title { get; set; }

    /// <summary>Servise "Anahtar|Değer" biçiminde gönderilecek ek parametreler (şablon desteklenir).</summary>
    public Dictionary<string, string> ExtraParams { get; set; } = new();

    /// <summary>
    /// false ise bu hedefe yükleme başarısız olsa da dosya başarılı sayılır.
    /// Eski kodda Günlük Takip raporlarının standart yüklemesinin sonucu yok sayılıyordu.
    /// </summary>
    public bool Required { get; set; } = true;
}
