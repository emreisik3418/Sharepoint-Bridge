using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using NPrintingSharePointBridge.Core.Configuration;

namespace NPrintingSharePointBridge.Core.Rules;

public sealed record ReportMatch(ReportDefinition Report, IReadOnlyDictionary<string, string> Groups);

/// <summary>
/// Dosya adını katalogdaki rapor tanımlarıyla eşleştirir. Eski kodun if/else zincirlerinin yerini alır.
/// Katalog IOptionsMonitor ile okunduğu için reports.json değişiklikleri anında yansır.
/// </summary>
public sealed class ReportMatcher(IOptionsMonitor<ReportCatalogOptions> catalog)
{
    private static readonly IReadOnlyDictionary<string, string> NoGroups = new Dictionary<string, string>();
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(1);

    public ReportMatch? Match(string fileName)
    {
        foreach (var report in catalog.CurrentValue.Reports)
        {
            if (!report.Enabled)
            {
                continue;
            }

            if (!string.IsNullOrEmpty(report.FileNameContains))
            {
                if (fileName.Contains(report.FileNameContains, StringComparison.Ordinal))
                {
                    return new ReportMatch(report, NoGroups);
                }

                continue;
            }

            if (!string.IsNullOrEmpty(report.FileNamePattern))
            {
                var match = Regex.Match(fileName, report.FileNamePattern, RegexOptions.CultureInvariant, RegexTimeout);
                if (match.Success)
                {
                    return new ReportMatch(report, ExtractNamedGroups(match));
                }
            }
        }

        return null;
    }

    private static IReadOnlyDictionary<string, string> ExtractNamedGroups(Match match)
    {
        var groups = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (Group group in match.Groups)
        {
            if (group.Success && !int.TryParse(group.Name, out _))
            {
                groups[group.Name] = group.Value;
            }
        }

        return groups;
    }
}
