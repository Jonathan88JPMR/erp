using Erp.Services.Sales.Domain;

namespace Erp.Services.Sales.Application;

public record EInvoiceSendResult(string Status, string ResponseCode, string Description, string? Ticket);

/// <summary>Transporte de envío a SUNAT directo u OSE (Nubefact, PSE, etc.).</summary>
public interface IEInvoiceProvider
{
    string Name { get; }
    Task<EInvoiceSendResult> SendAsync(Invoice invoice, string ublXml, CancellationToken ct);
}

/// <summary>Proveedor simulado para desarrollo: acepta el documento y devuelve un CDR ficticio.</summary>
public class SimulatedEInvoiceProvider(IConfiguration configuration) : IEInvoiceProvider
{
    public string Name => "Simulated";

    public Task<EInvoiceSendResult> SendAsync(Invoice invoice, string ublXml, CancellationToken ct)
    {
        // Simula rechazo SUNAT cuando el RUC emisor no está configurado o el cliente no tiene doc.
        if (string.IsNullOrWhiteSpace(configuration["Sunat:Ruc"]))
            return Task.FromResult(new EInvoiceSendResult("Rejected", "2324", "El RUC del emisor no está configurado (Sunat:Ruc).", null));
        if (invoice.DocumentType == "Factura" && invoice.CustomerTaxId.Length != 11)
            return Task.FromResult(new EInvoiceSendResult("Rejected", "4017", "La factura exige cliente con RUC de 11 dígitos.", null));

        return Task.FromResult(new EInvoiceSendResult(
            "Accepted", "0", $"La Factura numero {invoice.Number}, ha sido aceptada (simulado).",
            $"SIM-{DateTime.UtcNow:yyyyMMddHHmmss}"));
    }
}

/// <summary>Envío a un OSE/PSE por HTTP POST (Sunat:Url). Adapta el payload al proveedor real.</summary>
public class OseEInvoiceProvider(IConfiguration configuration, IHttpClientFactory httpClientFactory) : IEInvoiceProvider
{
    public string Name => "Ose";

    public async Task<EInvoiceSendResult> SendAsync(Invoice invoice, string ublXml, CancellationToken ct)
    {
        var url = configuration["Sunat:Url"]
            ?? throw new InvalidOperationException("Sunat:Url no configurado para el proveedor OSE.");

        var client = httpClientFactory.CreateClient("sunat");
        var payload = new
        {
            ruc = configuration["Sunat:Ruc"],
            solUser = configuration["Sunat:SolUser"],
            solPassword = configuration["Sunat:SolPassword"],
            documentNumber = invoice.Number,
            documentType = UblInvoiceBuilder.DocumentTypeCode(invoice.DocumentType),
            xml = ublXml
        };

        using var response = await client.PostAsJsonAsync(url, payload, ct);
        if (!response.IsSuccessStatusCode)
            return new EInvoiceSendResult("Error", ((int)response.StatusCode).ToString(), $"OSE respondió {(int)response.StatusCode}.", null);

        var body = await response.Content.ReadFromJsonAsync<OseResponse>(ct);
        return new EInvoiceSendResult(
            body?.Accepted == true ? "Accepted" : "Rejected",
            body?.Code ?? "0",
            body?.Description ?? "Sin descripción",
            body?.Ticket);
    }

    private sealed record OseResponse(bool Accepted, string? Code, string? Description, string? Ticket);
}
