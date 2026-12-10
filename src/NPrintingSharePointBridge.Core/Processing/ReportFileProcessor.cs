using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NPrintingSharePointBridge.Core.Abstractions;
using NPrintingSharePointBridge.Core.Configuration;
using NPrintingSharePointBridge.Core.Rules;

namespace NPrintingSharePointBridge.Core.Processing;

public enum ProcessOutcome
{
    Uploaded,
    Unmatched,
    Failed,
}

/// <summary>
/// Tek bir PDF'in uçtan uca işlenmesi (eski uploadNewFiles döngüsünün gövdesi):
/// eşleştir → yükleme planı → yükle (yeniden denemeli) → yedeğe taşı → kaydet.
/// </summary>
public sealed class ReportFileProcessor(
    ReportMatcher matcher,
    UploadPlanBuilder planBuilder,
    IDocumentUploader uploader,
    IReportPublicationStore publicationStore,
    IOptionsMonitor<BridgeOptions> bridgeOptions,
    IOptionsMonitor<DocumentServiceOptions> documentServiceOptions,
    TimeProvider timeProvider,
    ILogger<ReportFileProcessor> logger)
{
    public async Task<ProcessOutcome> ProcessAsync(string filePath, CancellationToken cancellationToken)
    {
        var options = bridgeOptions.CurrentValue;
        var fileName = Path.GetFileName(filePath);
        using var scope = logger.BeginScope(new Dictionary<string, object> { ["FileName"] = fileName });

        var match = matcher.Match(fileName);
        if (match is null)
        {
            var moved = FileMover.MoveToFolder(filePath, options.UnmatchedFolder);
            logger.LogWarning("Dosya hiçbir rapor tanımıyla eşleşmedi, {Destination} konumuna taşındı.", moved);
            return ProcessOutcome.Unmatched;
        }

        IReadOnlyList<UploadRequest> plan;
        try
        {
            plan = planBuilder.Build(fileName, match);
        }
        catch (TemplateException ex)
        {
            var moved = FileMover.MoveToFolder(filePath, options.FailedFolder);
            logger.LogError(ex, "{Report} raporu için yükleme planı oluşturulamadı, dosya {Destination} konumuna taşındı.",
                match.Report.Name, moved);
            return ProcessOutcome.Failed;
        }

        var content = await File.ReadAllBytesAsync(filePath, cancellationToken);
        var allRequiredSucceeded = true;

        foreach (var request in plan)
        {
            var uploaded = await UploadWithRetryAsync(request, content, options, cancellationToken);
            if (uploaded)
            {
                logger.LogInformation("{Target}: {WebPath}{Path}/{UploadName} yüklendi.",
                    request.TargetLabel, request.WebPath, request.Path, request.FileName);
            }
            else if (request.Required)
            {
                allRequiredSucceeded = false;
            }
            else
            {
                logger.LogWarning("{Target}: opsiyonel hedefe yükleme başarısız, dosya yine de başarılı sayılıyor.",
                    request.TargetLabel);
            }
        }

        if (!allRequiredSucceeded)
        {
            var moved = FileMover.MoveToFolder(filePath, options.FailedFolder);
            logger.LogError("{Report} raporu yüklenemedi, dosya {Destination} konumuna taşındı. " +
                            "Tekrar denemek için dosyayı Inbox klasörüne geri taşıyın.", match.Report.Name, moved);
            return ProcessOutcome.Failed;
        }

        var now = timeProvider.GetLocalNow();
        var tokens = FileNameTokens.Create(fileName, match.Groups, now.DateTime);
        var backupPath = FileMover.MoveTo(filePath,
            Path.Combine(options.BackupFolder, TemplateRenderer.Render(options.BackupFileNameTemplate, tokens)));
        logger.LogDebug("Dosya yedeğe taşındı: {BackupPath}", backupPath);

        await SavePublicationAsync(fileName, match.Report.Name, plan.First(r => r.Required), now, cancellationToken);
        return ProcessOutcome.Uploaded;
    }

    private async Task<bool> UploadWithRetryAsync(
        UploadRequest request,
        byte[] content,
        BridgeOptions options,
        CancellationToken cancellationToken)
    {
        for (var attempt = 1; attempt <= options.MaxUploadAttempts; attempt++)
        {
            try
            {
                if (await uploader.UploadAsync(request, content, cancellationToken))
                {
                    return true;
                }

                logger.LogWarning("{Target}: servis başarısız döndü (deneme {Attempt}/{Max}).",
                    request.TargetLabel, attempt, options.MaxUploadAttempts);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "{Target}: yükleme hatası (deneme {Attempt}/{Max}).",
                    request.TargetLabel, attempt, options.MaxUploadAttempts);
            }

            if (attempt < options.MaxUploadAttempts)
            {
                await Task.Delay(options.UploadRetryDelay * attempt, timeProvider, cancellationToken);
            }
        }

        return false;
    }

    private async Task SavePublicationAsync(
        string originalFileName,
        string reportName,
        UploadRequest primary,
        DateTimeOffset publishedAt,
        CancellationToken cancellationToken)
    {
        // Eski kod URL'de SharePoint'teki yeni adı değil orijinal dosya adını ve her zaman webPath'i kullanıyordu
        // (Performans raporlarında yanlış link). Burada gerçekten yüklenen ilk zorunlu hedefin adresi kaydediliyor.
        var url = string.Concat(documentServiceOptions.CurrentValue.SiteUrl, primary.WebPath, primary.Path, "/", primary.FileName);

        try
        {
            await publicationStore.SaveAsync(
                new ReportPublication(originalFileName, url, reportName, publishedAt), cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Dosya zaten yüklendi ve yedeğe taşındı; kayıt hatası tekrar yüklemeye sebep olmamalı.
            logger.LogError(ex, "Rapor yüklendi ancak kaydı yazılamadı: {ReportUrl}", url);
        }
    }
}
