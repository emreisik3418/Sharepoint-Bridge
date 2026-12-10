using Microsoft.Extensions.DependencyInjection;
using NPrintingSharePointBridge.Core.Abstractions;
using NPrintingSharePointBridge.Infrastructure.DocumentService;
using NPrintingSharePointBridge.Infrastructure.Persistence;

namespace NPrintingSharePointBridge.Infrastructure;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddBridgeInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<IDocumentUploader, WcfDocumentUploader>();

        // TODO(DB): Veritabanı bağlantısı eklendiğinde burayı gerçek uygulamayla değiştirin.
        services.AddSingleton<IReportPublicationStore, LoggingReportPublicationStore>();

        return services;
    }
}
