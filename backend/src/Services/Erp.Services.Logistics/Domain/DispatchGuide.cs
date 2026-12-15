using Erp.SharedKernel.Domain;

namespace Erp.Services.Logistics.Domain;

/// <summary>Guía de remisión: documento que acompaña el traslado físico de mercadería.</summary>
public class DispatchGuide : TenantEntity
{
    public string Number { get; set; } = string.Empty; // GR-000001
    public Guid WarehouseId { get; set; }
    public Warehouse? Warehouse { get; set; }
    public string RecipientName { get; set; } = string.Empty;
    public string RecipientTaxId { get; set; } = string.Empty;
    public string DestinationAddress { get; set; } = string.Empty;
    public DateTime TransferDate { get; set; } = DateTime.UtcNow;
    public string TransportMode { get; set; } = "Propio"; // Propio, Tercero
    public string? VehiclePlate { get; set; }
    public string? DriverName { get; set; }
    /// <summary>Documento relacionado: factura (F001-...), OC, transferencia.</summary>
    public string? Reference { get; set; }
    public string Status { get; private set; } = "Issued"; // Issued, InTransit, Delivered, Cancelled
    public List<DispatchGuideLine> Lines { get; set; } = [];

    public void Dispatch()
    {
        if (Status is "Issued") Status = "InTransit";
    }

    public void Deliver()
    {
        if (Status is "InTransit") Status = "Delivered";
    }

    public void Cancel()
    {
        if (Status is "Issued") Status = "Cancelled";
    }
}

public class DispatchGuideLine : TenantEntity
{
    public Guid DispatchGuideId { get; set; }
    public Guid ProductId { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
}
