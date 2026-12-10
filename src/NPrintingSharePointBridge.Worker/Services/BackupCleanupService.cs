using Microsoft.Extensions.Options;
using NPrintingSharePointBridge.Core.Configuration;
using NPrintingSharePointBridge.Core.Processing;

namespace NPrintingSharePointBridge.Worker.Services;

/// <summary>Yedek klasörünü açılışta ve sonra belirli aralıklarla temizler.</summary>
public sealed class BackupCleanupService(
    BackupCleaner cleaner,
    IOptions<BridgeOptions> options,
    TimeProvider timeProvider,
    ILogger<BackupCleanupService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(options.Value.BackupCleanupInterval, timeProvider);
        try
        {
            do
            {
                try
                {
                    cleaner.Clean();
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Yedek temizliği başarısız.");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Servis durduruluyor.
        }
    }
}
