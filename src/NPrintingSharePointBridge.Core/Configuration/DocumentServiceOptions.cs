using System.ComponentModel.DataAnnotations;

namespace NPrintingSharePointBridge.Core.Configuration;

/// <summary>
/// Kurum içi SharePoint doküman servisi (WSDL / IDocumentService) ayarları.
/// Eski service.properties içindeki endpoint, siteUrl, userId, webPath, webPathPerformans karşılığı.
/// </summary>
public sealed class DocumentServiceOptions
{
    public const string SectionName = "DocumentService";

    [Required, Url]
    public string Endpoint { get; set; } = string.Empty;

    [Required]
    public string SiteUrl { get; set; } = string.Empty;

    public int UserId { get; set; }

    /// <summary>
    /// Adlandırılmış web path'ler. Rapor hedefleri bu anahtarlarla referans verir.
    /// Eski kodda: "Standard" = webPath, "Performans" = webPathPerformans.
    /// Yeni bir SharePoint alanı gerekiyorsa buraya bir anahtar eklemek yeterli.
    /// </summary>
    public Dictionary<string, string> WebPaths { get; set; } = new();

    public TimeSpan Timeout { get; set; } = TimeSpan.FromMinutes(2);

    [Range(1024, long.MaxValue)]
    public long MaxMessageSizeBytes { get; set; } = 200L * 1024 * 1024;

    /// <summary>BasicHttpSecurityMode: None | Transport | TransportCredentialOnly</summary>
    public string SecurityMode { get; set; } = "None";

    /// <summary>HttpClientCredentialType: None | Windows | Ntlm | Basic</summary>
    public string ClientCredentialType { get; set; } = "None";
}
