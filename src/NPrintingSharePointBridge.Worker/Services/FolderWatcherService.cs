using System.Collections.Concurrent;
using System.IO.Enumeration;
using System.Threading.Channels;
using Microsoft.Extensions.Options;
using NPrintingSharePointBridge.Core.Configuration;
using NPrintingSharePointBridge.Core.Processing;

namespace NPrintingSharePointBridge.Worker.Services;

/// <summary>
/// Inbox klasörünü dinler. FileSystemWatcher olayları + periyodik tam tarama bir kuyruğa yazar,
/// tek bir tüketici dosyaları sırayla işler (eski uygulama da dosyaları sırayla yüklüyordu).
/// Not: klasör ayarları (Bridge:*) değişirse servisin yeniden başlatılması gerekir; rapor tanımları ise anında yansır.
/// </summary>
public sealed class FolderWatcherService(
    ReportFileProcessor processor,
    IOptions<BridgeOptions> options,
    TimeProvider timeProvider,
    ILogger<FolderWatcherService> logger) : BackgroundService
{
    private readonly Channel<string> _queue = Channel.CreateUnbounded<string>(
        new UnboundedChannelOptions { SingleReader = true });

    private readonly ConcurrentDictionary<string, byte> _pending = new(StringComparer.OrdinalIgnoreCase);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        foreach (var folder in new[] { settings.InboxFolder, settings.BackupFolder, settings.FailedFolder, settings.UnmatchedFolder })
        {
            Directory.CreateDirectory(folder);
        }

        using var watcher = new FileSystemWatcher(settings.InboxFolder, settings.FileFilter)
        {
            IncludeSubdirectories = false,
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size,
            InternalBufferSize = 64 * 1024,
        };
        watcher.Created += (_, e) => Enqueue(e.FullPath);
        watcher.Renamed += (_, e) => Enqueue(e.FullPath);
        watcher.Error += (_, e) =>
        {
            logger.LogWarning(e.GetException(), "FileSystemWatcher hatası; klasör yeniden taranıyor.");
            ScanInbox();
        };
        watcher.EnableRaisingEvents = true;

        logger.LogInformation("{Folder} klasörü dinleniyor (filtre: {Filter}).", settings.InboxFolder, settings.FileFilter);

        var rescanLoop = RescanLoopAsync(settings.RescanInterval, stoppingToken);
        try
        {
            await ProcessQueueAsync(settings, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Servis durduruluyor.
        }

        await rescanLoop;
    }

    private async Task RescanLoopAsync(TimeSpan interval, CancellationToken stoppingToken)
    {
        ScanInbox();
        using var timer = new PeriodicTimer(interval, timeProvider);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                ScanInbox();
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Servis durduruluyor.
        }
    }

    private void ScanInbox()
    {
        try
        {
            foreach (var file in Directory.EnumerateFiles(options.Value.InboxFolder, options.Value.FileFilter))
            {
                Enqueue(file);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogError(ex, "Inbox klasörü taranamadı.");
        }
    }

    private void Enqueue(string path)
    {
        if (!FileSystemName.MatchesSimpleExpression(options.Value.FileFilter, Path.GetFileName(path)))
        {
            return;
        }

        if (_pending.TryAdd(path, 0))
        {
            _queue.Writer.TryWrite(path);
        }
    }

    private async Task ProcessQueueAsync(BridgeOptions settings, CancellationToken stoppingToken)
    {
        await foreach (var path in _queue.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                if (!File.Exists(path))
                {
                    continue;
                }

                var ready = await FileReadiness.WaitUntilReadyAsync(
                    path, settings.FileStableDelay, settings.FileReadyTimeout, timeProvider, stoppingToken);
                if (!ready)
                {
                    logger.LogWarning("{File} hâlâ yazılıyor veya kilitli; sonraki taramada tekrar denenecek.", path);
                    continue;
                }

                var outcome = await processor.ProcessAsync(path, stoppingToken);
                logger.LogInformation("{File} işlendi: {Outcome}", Path.GetFileName(path), outcome);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "{File} işlenirken beklenmeyen hata; sonraki taramada tekrar denenecek.", path);
            }
            finally
            {
                _pending.TryRemove(path, out _);
            }
        }
    }
}
