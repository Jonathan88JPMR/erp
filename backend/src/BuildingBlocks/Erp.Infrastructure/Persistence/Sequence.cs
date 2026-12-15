using Erp.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;

namespace Erp.Infrastructure.Persistence;

/// <summary>
/// Numerador correlativo por empresa, tipo de documento y serie
/// (ej. facturas F001-00000001, cotizaciones COT-000001).
/// Cada servicio tiene su tabla propia al heredar de ErpDbContext.
/// </summary>
public class DocumentSequence : Entity, ITenantEntity, ISkipAudit
{
    public Guid TenantId { get; set; }
    /// <summary>Tipo lógico: "Invoice", "Quote", "JournalEntry", "PurchaseOrder"…</summary>
    public string DocumentType { get; set; } = string.Empty;
    /// <summary>Serie física del comprobante: "F001", "B001", "" si no aplica.</summary>
    public string Series { get; set; } = string.Empty;
    public long CurrentNumber { get; set; }
    /// <summary>Relleno del correlativo (por defecto 8 dígitos).</summary>
    public int Padding { get; set; } = 8;

    public string Format()
        => string.IsNullOrEmpty(Series)
            ? CurrentNumber.ToString("D" + Math.Max(Padding, 6))
            : $"{Series}-{CurrentNumber.ToString("D" + Padding)}";
}

/// <summary>Genera correlativos únicos por empresa/serie dentro del DbContext del servicio.</summary>
public interface ISequenceGenerator
{
    /// <summary>Devuelve el siguiente número formateado para el tenant actual y persiste el incremento.</summary>
    Task<string> NextAsync(string documentType, string series = "", int padding = 8,
        CancellationToken cancellationToken = default);

    /// <summary>Igual que NextAsync pero para un tenant explícito (procesos en segundo plano sin contexto).</summary>
    Task<string> NextForTenantAsync(Guid tenantId, string documentType, string series = "", int padding = 8,
        CancellationToken cancellationToken = default);
}

public sealed class SequenceGenerator<TContext>(TContext db) : ISequenceGenerator
    where TContext : ErpDbContext
{
    public Task<string> NextAsync(string documentType, string series = "", int padding = 8,
        CancellationToken cancellationToken = default)
        => NextForTenantAsync(db.CurrentTenantId, documentType, series, padding, cancellationToken);

    public async Task<string> NextForTenantAsync(Guid tenantId, string documentType, string series = "",
        int padding = 8, CancellationToken cancellationToken = default)
    {
        var seq = await db.Set<DocumentSequence>()
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(s => s.TenantId == tenantId
                && s.DocumentType == documentType && s.Series == series, cancellationToken);

        if (seq is null)
        {
            seq = new DocumentSequence
            {
                TenantId = tenantId,
                DocumentType = documentType,
                Series = series,
                CurrentNumber = 0,
                Padding = padding
            };
            db.Set<DocumentSequence>().Add(seq);
        }

        seq.CurrentNumber++;
        await db.SaveChangesAsync(cancellationToken);
        return seq.Format();
    }
}
