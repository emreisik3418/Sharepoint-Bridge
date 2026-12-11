using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using NPrintingSharePointBridge.Core.Rules;

namespace NPrintingSharePointBridge.Core.Configuration;

/// <summary>
/// reports.json'ı servis açılırken (ve her değişiklikte) doğrular. Hatalı tanım servisi baştan durdurur,
/// böylece yanlış yere yükleme yerine net bir hata mesajı alınır.
/// </summary>
public sealed class ReportCatalogValidator(IOptionsMonitor<DocumentServiceOptions> documentService)
    : IValidateOptions<ReportCatalogOptions>
{
    /// <summary>Doldurulmamış değerler için kullanılan işaret.</summary>
    public const string Placeholder = "TODO";

    public ValidateOptionsResult Validate(string? name, ReportCatalogOptions options)
    {
        var errors = new List<string>();
        var webPaths = documentService.CurrentValue.WebPaths;
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var containsKeys = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var (key, value) in webPaths)
        {
            if (IsPlaceholder(value))
            {
                errors.Add($"DocumentService:WebPaths:{key} doldurulmamış.");
            }
        }

        for (var i = 0; i < options.Reports.Count; i++)
        {
            var report = options.Reports[i];
            var label = string.IsNullOrWhiteSpace(report.Name) ? $"Reports[{i}]" : report.Name;

            if (string.IsNullOrWhiteSpace(report.Name))
            {
                errors.Add($"{label}: Name zorunlu.");
            }
            else if (!names.Add(report.Name))
            {
                errors.Add($"{label}: aynı Name birden fazla kez tanımlanmış.");
            }

            if (!report.Enabled)
            {
                continue;
            }

            var hasContains = !string.IsNullOrWhiteSpace(report.FileNameContains);
            var hasPattern = !string.IsNullOrWhiteSpace(report.FileNamePattern);
            if (hasContains == hasPattern)
            {
                errors.Add($"{label}: FileNameContains veya FileNamePattern alanlarından tam olarak biri dolu olmalı.");
            }

            if (hasContains && !hasPattern && !containsKeys.TryAdd(report.FileNameContains!, label))
            {
                errors.Add($"{label}: FileNameContains '{report.FileNameContains}' zaten '{containsKeys[report.FileNameContains!]}' raporunda kullanılıyor.");
            }

            if (hasPattern)
            {
                try
                {
                    _ = new Regex(report.FileNamePattern!, RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
                }
                catch (ArgumentException ex)
                {
                    errors.Add($"{label}: FileNamePattern geçersiz regex: {ex.Message}");
                }
            }

            var activeTargets = report.Targets.Where(t => t.Enabled).ToList();
            if (activeTargets.Count == 0)
            {
                errors.Add($"{label}: en az bir aktif hedef (Targets) tanımlanmalı.");
            }
            else if (!activeTargets.Any(t => t.Required))
            {
                errors.Add($"{label}: aktif hedeflerden en az biri Required=true olmalı.");
            }

            foreach (var target in activeTargets)
            {
                var targetLabel = $"{label} -> {target.WebPath}";

                if (string.IsNullOrWhiteSpace(target.Path) || IsPlaceholder(target.Path))
                {
                    errors.Add($"{targetLabel}: Path doldurulmamış ({target.Path}).");
                }

                if (string.IsNullOrWhiteSpace(target.FileName))
                {
                    errors.Add($"{targetLabel}: FileName zorunlu.");
                }

                if (!webPaths.ContainsKey(target.WebPath))
                {
                    errors.Add($"{targetLabel}: WebPath '{target.WebPath}' DocumentService:WebPaths içinde yok.");
                }

                foreach (var template in new[] { target.Path, target.FileName, target.Title }
                             .Concat(target.ExtraParams.Values))
                {
                    if (template is not null && !TemplateRenderer.HasBalancedBraces(template))
                    {
                        errors.Add($"{targetLabel}: şablonda hatalı süslü parantez: '{template}'.");
                    }
                }
            }
        }

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }

    private static bool IsPlaceholder(string? value) =>
        value is not null && value.Contains(Placeholder, StringComparison.Ordinal);
}
