using NPrintingSharePointBridge.Core.Configuration;
using NPrintingSharePointBridge.Core.Rules;

namespace NPrintingSharePointBridge.Tests;

public sealed class CatalogAndTemplateTests
{
    private static readonly IReadOnlyDictionary<string, string> NoGroups = new Dictionary<string, string>();

    [Fact]
    public void Template_supports_parts_dates_and_regex_groups()
    {
        var tokens = FileNameTokens.Create(
            "20241210_0700_BolgeRaporu.pdf",
            new Dictionary<string, string> { ["region"] = "Marmara" },
            new DateTime(2024, 12, 10, 7, 30, 15));

        var result = TemplateRenderer.Render("{date:yyyy}/{date:MM}/{region}/{p0}_{baseName}{ext} {now:HH_mm_ss}", tokens);

        Assert.Equal("2024/12/Marmara/20241210_20241210_0700_BolgeRaporu.pdf 07_30_15", result);
    }

    [Fact]
    public void Template_throws_for_missing_token()
    {
        var tokens = FileNameTokens.Create("abc.pdf", NoGroups, DateTime.Now);

        var ex = Assert.Throws<TemplateException>(() => TemplateRenderer.Render("{p5}", tokens));
        Assert.Contains("p5", ex.Message);
    }

    [Fact]
    public void Regex_definitions_expose_named_groups()
    {
        var catalog = new ReportCatalogOptions
        {
            Reports =
            {
                new ReportDefinition
                {
                    Name = "Satis",
                    FileNamePattern = @"^Satis_(?<region>\w+)_(?<day>\d{8})\.pdf$",
                    Targets = { new UploadTargetDefinition { Path = "/{region}", FileName = "Satış {day}.pdf" } },
                },
            },
        };
        var matcher = new ReportMatcher(new StaticOptionsMonitor<ReportCatalogOptions>(catalog));
        var builder = new UploadPlanBuilder(
            new StaticOptionsMonitor<DocumentServiceOptions>(TestCatalog.DocumentService()),
            TimeProvider.System);

        var match = matcher.Match("Satis_Ege_20241210.pdf");
        Assert.NotNull(match);
        var request = Assert.Single(builder.Build("Satis_Ege_20241210.pdf", match));

        Assert.Equal("/Ege", request.Path);
        Assert.Equal("Satış 20241210.pdf", request.FileName);
    }

    [Fact]
    public void Most_specific_contains_definition_wins_regardless_of_order()
    {
        var catalog = new ReportCatalogOptions
        {
            Reports =
            {
                new ReportDefinition { Name = "Ege", FileNameContains = "EgeBolgeVadeliMevduat" },
                new ReportDefinition { Name = "GuneyEge", FileNameContains = "GuneyEgeBolgeVadeliMevduat" },
            },
        };
        var matcher = new ReportMatcher(new StaticOptionsMonitor<ReportCatalogOptions>(catalog));

        Assert.Equal("GuneyEge", matcher.Match("20241210_0700_GuneyEgeBolgeVadeliMevduat.pdf")?.Report.Name);
        Assert.Equal("Ege", matcher.Match("20241210_0700_EgeBolgeVadeliMevduat.pdf")?.Report.Name);
    }

    [Fact]
    public void Shipped_catalog_is_valid()
    {
        var validator = new ReportCatalogValidator(
            new StaticOptionsMonitor<DocumentServiceOptions>(TestCatalog.DocumentService()));

        var result = validator.Validate(null, TestCatalog.LoadShippedCatalog());

        Assert.True(result.Succeeded, result.FailureMessage);
    }

    [Fact]
    public void Validator_reports_structural_errors()
    {
        var catalog = new ReportCatalogOptions
        {
            Reports =
            {
                new ReportDefinition { Name = "A", FileNameContains = "A", FileNamePattern = "A", Targets = { new UploadTargetDefinition { Path = "/x", FileName = "a.pdf" } } },
                new ReportDefinition { Name = "A", FileNameContains = "B", Targets = { new UploadTargetDefinition { WebPath = "Yok", Path = "/x", FileName = "{p0.pdf" } } },
                new ReportDefinition { Name = "D", FileNameContains = "B", Targets = { new UploadTargetDefinition { Path = "/x", FileName = "d.pdf" } } },
                new ReportDefinition { Name = "C", FileNamePattern = "([", Targets = { new UploadTargetDefinition { Required = false, Path = "/x", FileName = "c.pdf" } } },
            },
        };
        var validator = new ReportCatalogValidator(
            new StaticOptionsMonitor<DocumentServiceOptions>(TestCatalog.DocumentService()));

        var failures = validator.Validate(null, catalog).Failures!.ToList();

        Assert.Contains(failures, f => f.Contains("tam olarak biri"));
        Assert.Contains(failures, f => f.Contains("birden fazla"));
        Assert.Contains(failures, f => f.Contains("'Yok'"));
        Assert.Contains(failures, f => f.Contains("süslü parantez"));
        Assert.Contains(failures, f => f.Contains("geçersiz regex"));
        Assert.Contains(failures, f => f.Contains("Required=true"));
        Assert.Contains(failures, f => f.Contains("zaten 'A' raporunda"));
    }
}
