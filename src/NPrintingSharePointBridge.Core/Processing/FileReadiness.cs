namespace NPrintingSharePointBridge.Core.Processing;

/// <summary>NPrinting dosyayı yazmayı bitirene kadar bekler: boyut sabit kalmalı ve dosya kilitsiz açılabilmeli.</summary>
public static class FileReadiness
{
    public static async Task<bool> WaitUntilReadyAsync(
        string path,
        TimeSpan stableDelay,
        TimeSpan timeout,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var deadline = timeProvider.GetUtcNow() + timeout;
        long lastSize = -1;

        while (timeProvider.GetUtcNow() <= deadline)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var info = new FileInfo(path);
            if (!info.Exists)
            {
                return false;
            }

            if (info.Length > 0 && info.Length == lastSize && CanOpenExclusively(path))
            {
                return true;
            }

            lastSize = info.Length;
            await Task.Delay(stableDelay, timeProvider, cancellationToken);
        }

        return false;
    }

    private static bool CanOpenExclusively(string path)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }
}
