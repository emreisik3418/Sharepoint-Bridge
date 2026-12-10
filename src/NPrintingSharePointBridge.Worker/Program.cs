using NPrintingSharePointBridge.Core;
using NPrintingSharePointBridge.Infrastructure;
using NPrintingSharePointBridge.Worker.Services;
using Serilog;

// Windows Service olarak çalışırken çalışma dizini system32 olur; göreli yollar (logs/) exe yanında kalsın.
Directory.SetCurrentDirectory(AppContext.BaseDirectory);

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory,
});

// Rapor tanımları ayrı dosyada; kaydedildiğinde servis yeniden başlatılmadan yeniden okunur.
builder.Configuration
    .AddJsonFile("reports.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"reports.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true);

builder.Services.AddSerilog((_, logger) => logger.ReadFrom.Configuration(builder.Configuration));
builder.Services.AddWindowsService(options => options.ServiceName = "NPrinting SharePoint Bridge");

builder.Services.AddBridgeCore(builder.Configuration);
builder.Services.AddBridgeInfrastructure();

builder.Services.AddHostedService<FolderWatcherService>();
builder.Services.AddHostedService<BackupCleanupService>();

var host = builder.Build();
await host.RunAsync();
