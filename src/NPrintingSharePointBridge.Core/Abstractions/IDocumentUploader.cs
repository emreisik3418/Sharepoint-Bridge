using NPrintingSharePointBridge.Core.Rules;

namespace NPrintingSharePointBridge.Core.Abstractions;

/// <summary>
/// SharePoint'e yükleme yapan servis. Bugün WSDL tabanlı IDocumentService (WCF) ile uygulanıyor;
/// ileride Graph/CSOM'a geçilirse yalnızca bu arayüzün yeni bir uygulaması yazılır.
/// </summary>
public interface IDocumentUploader
{
    /// <returns>Servis başarılı döndüyse true.</returns>
    Task<bool> UploadAsync(UploadRequest request, byte[] content, CancellationToken cancellationToken);
}
