using Microsoft.Extensions.Logging.Abstractions;
using NPrintingSharePointBridge.Core.Configuration;
using NPrintingSharePointBridge.Core.Processing;
using NPrintingSharePointBridge.Core.Rules;

namespace NPrintingSharePointBridge.Tests;

public sealed class ProcessingTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "bridge-tests-" + Guid.NewGuid().ToString("N"));
    private readonly BridgeOptions _bridge;
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2024, 12, 10, 7, 30, 15, TimeSpan.Zero));
    private readonly FakeUploader _uploader = new();
    private readonly FakePublicationStore _store = new();

    public ProcessingTests()
    {
        _bridge = new BridgeOptions
        {
            InboxFolder = Path.Combine(_root, "Inbox"),
            BackupFolder = Path.Combine(_root, "Backup"),
            FailedFolder = Path.Combine(_root, "Failed"),
            UnmatchedFolder = Path.Combine(_root, "Unmatched"),
            MaxUploadAttempts = 2,
            UploadRetryDelay = TimeSpan.Zero,
        };
        Directory.CreateDirectory(_bridge.InboxFolder);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public async Task Successful_upload_moves_file_to_backup_and_records_publication()
    {
        var file = CreateInboxFile("20241210_0700_SiniflamaSonuclariOzel.pdf");

        var outcome = await CreateProcessor().ProcessAsync(file, CancellationToken.None);

        Assert.Equal(ProcessOutcome.Uploaded, outcome);
        Assert.False(File.Exists(file));
        Assert.True(File.Exists(Path.Combine(_bridge.BackupFolder, "20241210_0700_SiniflamaSonuclariOzel.pdf_2024_12_10-07_30_15")));

        var publication = Assert.Single(_store.Saved);
        Assert.Equal("20241210_0700_SiniflamaSonuclariOzel.pdf", publication.ReportName);
        Assert.Equal(
            "http://sharepoint.local" + TestCatalog.PerformansWebPath + "/OzelSubelerPerformansRaporlari/20241210_Sınıflama Sonuçları (Özel).pdf",
            publication.ReportUrl);
    }

    [Fact]
    public async Task Required_target_failure_moves_file_to_failed_after_retries()
    {
        var file = CreateInboxFile("20241210_0700_SiniflamaSonuclariOzel.pdf");
        _uploader.FailingWebPaths.Add(TestCatalog.PerformansWebPath);

        var outcome = await CreateProcessor().ProcessAsync(file, CancellationToken.None);

        Assert.Equal(ProcessOutcome.Failed, outcome);
        Assert.Equal(2, _uploader.Calls.Count);
        Assert.True(File.Exists(Path.Combine(_bridge.FailedFolder, "20241210_0700_SiniflamaSonuclariOzel.pdf")));
        Assert.Empty(_store.Saved);
    }

    [Fact]
    public async Task Optional_target_failure_does_not_fail_the_file()
    {
        var catalog = new ReportCatalogOptions
        {
            Reports =
            {
                new ReportDefinition
                {
                    Name = "Ikili",
                    FileNameContains = "Ikili",
                    Targets =
                    {
                        new UploadTargetDefinition { WebPath = "Performans", Path = "/P", FileName = "p.pdf" },
                        new UploadTargetDefinition { WebPath = "Standard", Path = "/S", FileName = "s.pdf", Required = false },
                    },
                },
            },
        };
        _uploader.FailingWebPaths.Add(TestCatalog.StandardWebPath);
        var file = CreateInboxFile("20241210_0700_Ikili.pdf");

        var outcome = await CreateProcessor(catalog).ProcessAsync(file, CancellationToken.None);

        Assert.Equal(ProcessOutcome.Uploaded, outcome);
        Assert.Equal(new[] { "/P", "/S", "/S" }, _uploader.Calls.Select(c => c.Path).ToArray());
    }

    [Fact]
    public async Task Unmatched_file_is_moved_to_unmatched_folder()
    {
        var file = CreateInboxFile("20241210_0700_BilinmeyenRapor.pdf");

        var outcome = await CreateProcessor().ProcessAsync(file, CancellationToken.None);

        Assert.Equal(ProcessOutcome.Unmatched, outcome);
        Assert.True(File.Exists(Path.Combine(_bridge.UnmatchedFolder, "20241210_0700_BilinmeyenRapor.pdf")));
        Assert.Empty(_uploader.Calls);
    }

    [Fact]
    public void Backup_cleaner_deletes_files_older_than_retention()
    {
        Directory.CreateDirectory(_bridge.BackupFolder);
        var old = Touch(Path.Combine(_bridge.BackupFolder, "20241204_0700_A.pdf_2024_12_04-07_00_00"));
        var recent = Touch(Path.Combine(_bridge.BackupFolder, "20241205_0700_A.pdf_2024_12_05-07_00_00"));
        var undated = Touch(Path.Combine(_bridge.BackupFolder, "notlar.txt"));

        var cleaner = new BackupCleaner(new StaticOptionsMonitor<BridgeOptions>(_bridge), _time, NullLogger<BackupCleaner>.Instance);

        Assert.Equal(1, cleaner.Clean());
        Assert.False(File.Exists(old));
        Assert.True(File.Exists(recent));
        Assert.True(File.Exists(undated));
    }

    private ReportFileProcessor CreateProcessor(ReportCatalogOptions? catalog = null)
    {
        var documentService = new StaticOptionsMonitor<DocumentServiceOptions>(TestCatalog.DocumentService());
        return new ReportFileProcessor(
            new ReportMatcher(new StaticOptionsMonitor<ReportCatalogOptions>(catalog ?? TestCatalog.LoadShippedCatalog())),
            new UploadPlanBuilder(documentService, _time),
            _uploader,
            _store,
            new StaticOptionsMonitor<BridgeOptions>(_bridge),
            documentService,
            _time,
            NullLogger<ReportFileProcessor>.Instance);
    }

    private string CreateInboxFile(string name) => Touch(Path.Combine(_bridge.InboxFolder, name));

    private static string Touch(string path)
    {
        File.WriteAllBytes(path, "%PDF-1.4 test"u8.ToArray());
        return path;
    }
}
