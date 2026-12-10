using System.ServiceModel;
using System.ServiceModel.Channels;
using System.Xml;
using Microsoft.Extensions.Options;
using NPrintingSharePointBridge.Core.Abstractions;
using NPrintingSharePointBridge.Core.Configuration;
using NPrintingSharePointBridge.Core.Rules;

namespace NPrintingSharePointBridge.Infrastructure.DocumentService;

/// <summary>
/// IDocumentUploader'ın WCF uygulaması (eski DocumentServiceLocator + getBasicHttpBinding_IDocumentService).
/// ChannelFactory bir kez oluşturulur (pahalı), her çağrı kendi kanalını açıp kapatır (thread-safe).
/// </summary>
public sealed class WcfDocumentUploader : IDocumentUploader, IDisposable
{
    private readonly DocumentServiceOptions _options;
    private readonly ChannelFactory<IDocumentServiceChannel> _factory;

    public WcfDocumentUploader(IOptions<DocumentServiceOptions> options)
    {
        _options = options.Value;
        _factory = new ChannelFactory<IDocumentServiceChannel>(
            CreateBinding(_options),
            new EndpointAddress(_options.Endpoint));
    }

    public async Task<bool> UploadAsync(UploadRequest request, byte[] content, CancellationToken cancellationToken)
    {
        var channel = _factory.CreateChannel();
        var closed = false;
        try
        {
            var result = await channel
                .UploadFileToPathAsync(
                    _options.UserId,
                    request.ExtraParams.ToArray(),
                    _options.SiteUrl,
                    request.WebPath,
                    request.Path,
                    request.FileName,
                    content)
                .WaitAsync(cancellationToken);

            channel.Close();
            closed = true;
            return result;
        }
        finally
        {
            if (!closed)
            {
                channel.Abort();
            }
        }
    }

    public void Dispose()
    {
        try
        {
            _factory.Close();
        }
        catch (Exception ex) when (ex is CommunicationException or TimeoutException)
        {
            _factory.Abort();
        }
    }

    private static Binding CreateBinding(DocumentServiceOptions options)
    {
        var binding = new BasicHttpBinding(Enum.Parse<BasicHttpSecurityMode>(options.SecurityMode, ignoreCase: true))
        {
            MaxReceivedMessageSize = options.MaxMessageSizeBytes,
            MaxBufferSize = (int)Math.Min(options.MaxMessageSizeBytes, int.MaxValue),
            ReaderQuotas = XmlDictionaryReaderQuotas.Max,
            OpenTimeout = options.Timeout,
            SendTimeout = options.Timeout,
            ReceiveTimeout = options.Timeout,
            CloseTimeout = options.Timeout,
        };

        binding.Security.Transport.ClientCredentialType =
            Enum.Parse<HttpClientCredentialType>(options.ClientCredentialType, ignoreCase: true);

        return binding;
    }
}
