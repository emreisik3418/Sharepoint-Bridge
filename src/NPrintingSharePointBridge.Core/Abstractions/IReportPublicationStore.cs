namespace NPrintingSharePointBridge.Core.Abstractions;

/// <summary>Yüklenen raporun kaydı (eski ReportDetailEntity: REPORT_NAME, REPORT_URL).</summary>
public sealed record ReportPublication(
    string ReportName,
    string ReportUrl,
    string ReportDefinition,
    DateTimeOffset PublishedAt);

/// <summary>
/// Yüklenen raporların kalıcı kaydı. Eski kodda Hibernate + QlikSharepointBridgeDao ile yapılıyordu;
/// DB bağlantısı eklendiğinde bu arayüzün EF Core / Dapper uygulaması yazılacak.
/// </summary>
public interface IReportPublicationStore
{
    Task SaveAsync(ReportPublication publication, CancellationToken cancellationToken);
}
