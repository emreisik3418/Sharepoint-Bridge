using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using NPrintingSharePointBridge.Core.Abstractions;
using NPrintingSharePointBridge.Core.Configuration;
using NPrintingSharePointBridge.Core.Rules;

namespace NPrintingSharePointBridge.Tests;

internal sealed class StaticOptionsMonitor<T>(T value) : IOptionsMonitor<T>
{
    public T CurrentValue { get; set; } = value;

    public T Get(string? name) => CurrentValue;

    public IDisposable? OnChange(Action<T, string?> listener) => null;
}

internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow() => Now;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}

internal sealed class FakeUploader : IDocumentUploader
{
    public List<UploadRequest> Calls { get; } = new();

    /// <summary>Bu WebPath değerine yapılan yüklemeler başarısız döner.</summary>
    public HashSet<string> FailingWebPaths { get; } = new();

    public Task<bool> UploadAsync(UploadRequest request, byte[] content, CancellationToken cancellationToken)
    {
        Calls.Add(request);
        return Task.FromResult(!FailingWebPaths.Contains(request.WebPath));
    }
}

internal sealed class FakePublicationStore : IReportPublicationStore
{
    public List<ReportPublication> Saved { get; } = new();

    public Task SaveAsync(ReportPublication publication, CancellationToken cancellationToken)
    {
        Saved.Add(publication);
        return Task.CompletedTask;
    }
}

internal static class TestCatalog
{
    public const string StandardWebPath = "/sites/raporlar/Shared Documents";
    public const string PerformansWebPath = "/sites/performans/Shared Documents";

    public static DocumentServiceOptions DocumentService() => new()
    {
        Endpoint = "http://spservice.local/DocumentService.svc",
        SiteUrl = "http://sharepoint.local",
        UserId = 42,
        WebPaths = new Dictionary<string, string>
        {
            ["Standard"] = StandardWebPath,
            ["Performans"] = PerformansWebPath,
        },
    };

    /// <summary>Worker projesindeki gerçek reports.json dosyasını yükler.</summary>
    public static ReportCatalogOptions LoadShippedCatalog()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("reports.json", optional: false)
            .Build();

        var catalog = new ReportCatalogOptions();
        configuration.GetSection(ReportCatalogOptions.SectionName).Bind(catalog);
        return catalog;
    }
}
