using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using NPrintingSharePointBridge.Core.Configuration;
using NPrintingSharePointBridge.Core.Processing;
using NPrintingSharePointBridge.Core.Rules;

namespace NPrintingSharePointBridge.Core;

public static class CoreServiceCollectionExtensions
{
    public static IServiceCollection AddBridgeCore(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<BridgeOptions>()
            .Bind(configuration.GetSection(BridgeOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<DocumentServiceOptions>()
            .Bind(configuration.GetSection(DocumentServiceOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<ReportCatalogOptions>()
            .Bind(configuration.GetSection(ReportCatalogOptions.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<ReportCatalogOptions>, ReportCatalogValidator>();

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<ReportMatcher>();
        services.AddSingleton<UploadPlanBuilder>();
        services.AddSingleton<ReportFileProcessor>();
        services.AddSingleton<BackupCleaner>();

        return services;
    }
}
