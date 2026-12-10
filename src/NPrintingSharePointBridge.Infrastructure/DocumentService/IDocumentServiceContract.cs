using System.ServiceModel;

namespace NPrintingSharePointBridge.Infrastructure.DocumentService;

/// <summary>
/// Kurum içi IDocumentService (WCF, BasicHttpBinding) sözleşmesinin yalnızca kullandığımız operasyonu.
///
/// ÖNEMLİ: Bu sözleşme Java Axis stub'ındaki çağrıdan çıkarıldı
/// (service.uploadFileToPath(userId, extraParams, siteUrl, webPath, path, fileName, fileAsByte)).
/// Parametre adları SOAP mesajında element adı olarak gittiği için WSDL ile birebir aynı olmalı.
/// WSDL'i aldığınızda iki seçenek var:
///   1) Bu dosyadaki parametre adlarını WSDL'deki UploadFileToPath request elemanlarıyla karşılaştırıp düzeltin, veya
///   2) dotnet-svcutil ile istemci üretip WcfDocumentUploader içinde onu kullanın (README'de anlatıldı).
/// WcfDocumentUploader dışında hiçbir sınıf bu sözleşmeye bağımlı değil.
/// </summary>
[ServiceContract(Namespace = "http://tempuri.org/", Name = "IDocumentService")]
public interface IDocumentServiceContract
{
    [OperationContract(
        Action = "http://tempuri.org/IDocumentService/UploadFileToPath",
        ReplyAction = "http://tempuri.org/IDocumentService/UploadFileToPathResponse")]
    Task<bool> UploadFileToPathAsync(
        int userId,
        string[] extraParams,
        string siteUrl,
        string webPath,
        string path,
        string fileName,
        byte[] file);
}

public interface IDocumentServiceChannel : IDocumentServiceContract, IClientChannel;
