using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NPrintingSharePointBridge.Core.Configuration;
using NPrintingSharePointBridge.Core.Rules;

namespace NPrintingSharePointBridge.Core.Processing;

/// <summary>
/// Yedek klasöründeki eski dosyaları siler (eski clearBackups). Tarih, dosya adının ilk 8 karakterinden
/// (yyyyMMdd) okunur; okunamayan dosyalara dokunulmaz.
/// </summary>
public sealed class BackupCleaner(
    IOptionsMonitor<BridgeOptions> options,
    TimeProvider timeProvider,
    ILogger<BackupCleaner> logger)
{
    public int Clean()
    {
        var current = options.CurrentValue;
        if (!Directory.Exists(current.BackupFolder))
        {
            return 0;
        }

        var now = timeProvider.GetLocalNow().DateTime;
        var deleted = 0;

        foreach (var file in Directory.EnumerateFiles(current.BackupFolder))
        {
            if (!FileNameTokens.TryParseLeadingDate(Path.GetFileName(file), out var fileDate)
                || (now - fileDate).TotalDays < current.BackupRetentionDays)
            {
                continue;
            }

            try
            {
                File.Delete(file);
                deleted++;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning(ex, "Yedek dosya silinemedi: {File}", file);
            }
        }

        if (deleted > 0)
        {
            logger.LogInformation("{Count} eski yedek dosya silindi.", deleted);
        }

        return deleted;
    }
}
