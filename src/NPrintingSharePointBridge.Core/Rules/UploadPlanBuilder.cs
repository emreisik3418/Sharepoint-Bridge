using Microsoft.Extensions.Options;
using NPrintingSharePointBridge.Core.Configuration;

namespace NPrintingSharePointBridge.Core.Rules;

/// <summary>Servise gönderilecek tek bir yükleme çağrısı (uploadFileToPath parametreleri).</summary>
public sealed record UploadRequest(
    string TargetLabel,
    string WebPath,
    string Path,
    string FileName,
    IReadOnlyList<string> ExtraParams,
    bool Required);

/// <summary>Eşleşen rapor tanımından, dosya için somut yükleme isteklerini üretir.</summary>
public sealed class UploadPlanBuilder(IOptionsMonitor<DocumentServiceOptions> documentService, TimeProvider timeProvider)
{
    public IReadOnlyList<UploadRequest> Build(string fileName, ReportMatch match)
    {
        var tokens = FileNameTokens.Create(fileName, match.Groups, timeProvider.GetLocalNow().DateTime);
        var webPaths = documentService.CurrentValue.WebPaths;
        var requests = new List<UploadRequest>();

        for (var i = 0; i < match.Report.Targets.Count; i++)
        {
            var target = match.Report.Targets[i];
            if (!target.Enabled)
            {
                continue;
            }

            if (!webPaths.TryGetValue(target.WebPath, out var webPath))
            {
                throw new TemplateException(
                    $"'{match.Report.Name}' raporu '{target.WebPath}' web path'ini kullanıyor ama DocumentService:WebPaths içinde tanımlı değil.");
            }

            var uploadName = TemplateRenderer.Render(target.FileName, tokens);
            var extraParams = new List<string>();
            if (!target.ExtraParams.ContainsKey("Title"))
            {
                // Eski davranış: {"Title|" + yeniDosyaAdi}
                extraParams.Add($"Title|{TemplateRenderer.Render(target.Title ?? target.FileName, tokens)}");
            }

            foreach (var (key, valueTemplate) in target.ExtraParams)
            {
                extraParams.Add($"{key}|{TemplateRenderer.Render(valueTemplate, tokens)}");
            }

            requests.Add(new UploadRequest(
                TargetLabel: $"{match.Report.Name}/{target.WebPath}",
                WebPath: webPath,
                Path: TemplateRenderer.Render(target.Path, tokens),
                FileName: uploadName,
                ExtraParams: extraParams,
                Required: target.Required));
        }

        return requests;
    }
}
