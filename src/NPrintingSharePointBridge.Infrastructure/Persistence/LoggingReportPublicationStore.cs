using Microsoft.Extensions.Logging;
using NPrintingSharePointBridge.Core.Abstractions;

namespace NPrintingSharePointBridge.Infrastructure.Persistence;

/// <summary>
/// Geçici uygulama: DB bağlantısı eklenene kadar yüklenen raporları yalnızca loglar.
/// DB geldiğinde (eski QlikSharepointBridgeDao / ReportDetailEntity) bunun yerine
/// EF Core veya Dapper tabanlı bir IReportPublicationStore yazıp DI kaydını değiştirmek yeterli.
/// </summary>
public sealed class LoggingReportPublicationStore(ILogger<LoggingReportPublicationStore> logger) : IReportPublicationStore
{
    public Task SaveAsync(ReportPublication publication, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Rapor yayınlandı: REPORT_NAME={ReportName}, REPORT_URL={ReportUrl}, Tanım={Definition}",
            publication.ReportName, publication.ReportUrl, publication.ReportDefinition);
        return Task.CompletedTask;
    }
}
