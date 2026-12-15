using Erp.SharedKernel.Domain;

namespace Erp.Services.Systems.Domain;

/// <summary>Documento adjunto de la gestión documental (GED), guardado como base64.</summary>
public class StoredDocument : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = "General"; // Contrato, Factura, Plano, Certificado, Otro
    public string ContentType { get; set; } = "application/octet-stream";
    public string DataBase64 { get; set; } = string.Empty;
    public long Size { get; set; }
    /// <summary>Vínculo opcional a un registro: "Customer"+"guid", "Invoice"+"F001-1", etc.</summary>
    public string? EntityName { get; set; }
    public string? EntityId { get; set; }
    public string? UploadedBy { get; set; }
}
