using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using Erp.Services.Sales.Domain;

namespace Erp.Services.Sales.Application;

/// <summary>
/// Genera el XML UBL 2.1 de un comprobante según el estándar de SUNAT (Perú).
/// Cubre el envelope y los totales/impuestos básicos de Factura (01) y Boleta (03).
/// </summary>
public static class UblInvoiceBuilder
{
    private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";
    private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
    private static readonly XNamespace Ubl = "urn:oasis:names:specification:ubl:schema:xsd:Invoice-2";

    /// <summary>Tipo de documento SUNAT: 01 Factura, 03 Boleta, 07 NC, 08 ND.</summary>
    public static string DocumentTypeCode(string documentType) => documentType switch
    {
        "Boleta" => "03",
        "NotaCredito" => "07",
        "NotaDebito" => "08",
        _ => "01"
    };

    public static string Build(Invoice invoice, string issuerRuc, string issuerName)
        => invoice.DocumentType == "NotaCredito"
            ? BuildCreditNote(invoice, issuerRuc, issuerName)
            : BuildInvoice(invoice, issuerRuc, issuerName);

    private static string BuildInvoice(Invoice invoice, string issuerRuc, string issuerName)
    {
        XNamespace sac = "urn:sunat:names:specification:ubl:peru:schema:xsd:SunatAggregateComponents-1";
        var docType = DocumentTypeCode(invoice.DocumentType);
        var custDocType = invoice.CustomerTaxId.Length == 11 ? "6" : "1"; // RUC / DNI

        var doc = new XDocument(new XDeclaration("1.0", "utf-8", "no"),
            new XElement(Ubl + "Invoice",
                new XAttribute(XNamespace.Xmlns + "cac", Cac),
                new XAttribute(XNamespace.Xmlns + "cbc", Cbc),
                new XAttribute(XNamespace.Xmlns + "sac", sac),
                new XElement(Cbc + "UBLVersionID", "2.1"),
                new XElement(Cbc + "CustomizationID", "2.0"),
                new XElement(Cbc + "ID", invoice.Number),
                new XElement(Cbc + "IssueDate", invoice.IssuedAtUtc?.ToString("yyyy-MM-dd") ?? DateTime.UtcNow.ToString("yyyy-MM-dd")),
                new XElement(Cbc + "InvoiceTypeCode", docType),
                new XElement(Cbc + "DocumentCurrencyCode", invoice.Currency),
                new XElement(Cac + "Signature",
                    new XElement(Cbc + "ID", invoice.Number),
                    new XElement(Cac + "SignatoryParty",
                        new XElement(Cac + "PartyIdentification", new XElement(Cbc + "ID", issuerRuc)),
                        new XElement(Cac + "PartyName", new XElement(Cbc + "Name", issuerName)))),
                new XElement(Cac + "AccountingSupplierParty",
                    new XElement(Cac + "Party",
                        new XElement(Cac + "PartyIdentification",
                            new XElement(Cbc + "ID", new XAttribute("schemeID", "6"), issuerRuc)),
                        new XElement(Cac + "PartyLegalEntity",
                            new XElement(Cbc + "RegistrationName", issuerName)))),
                new XElement(Cac + "AccountingCustomerParty",
                    new XElement(Cac + "Party",
                        new XElement(Cac + "PartyIdentification",
                            new XElement(Cbc + "ID", new XAttribute("schemeID", custDocType), invoice.CustomerTaxId)),
                        new XElement(Cac + "PartyLegalEntity",
                            new XElement(Cbc + "RegistrationName", invoice.CustomerName)))),
                new XElement(Cac + "TaxTotal",
                    new XElement(Cbc + "TaxAmount", new XAttribute("currencyID", invoice.Currency), F(invoice.TaxAmount)),
                    new XElement(Cac + "TaxSubtotal",
                        new XElement(Cbc + "TaxableAmount", new XAttribute("currencyID", invoice.Currency), F(invoice.Subtotal)),
                        new XElement(Cbc + "TaxAmount", new XAttribute("currencyID", invoice.Currency), F(invoice.TaxAmount)),
                        new XElement(Cac + "TaxCategory",
                            new XElement(Cac + "TaxScheme",
                                new XElement(Cbc + "ID", "1000"),
                                new XElement(Cbc + "Name", invoice.TaxName),
                                new XElement(Cbc + "TaxTypeCode", "VAT"))))),
                new XElement(Cac + "LegalMonetaryTotal",
                    new XElement(Cbc + "LineExtensionAmount", new XAttribute("currencyID", invoice.Currency), F(invoice.Subtotal)),
                    new XElement(Cbc + "TaxInclusiveAmount", new XAttribute("currencyID", invoice.Currency), F(invoice.Total)),
                    new XElement(Cbc + "PayableAmount", new XAttribute("currencyID", invoice.Currency), F(invoice.Total))),
                invoice.Lines.Select((l, i) => new XElement(Cac + "InvoiceLine",
                    new XElement(Cbc + "ID", i + 1),
                    new XElement(Cbc + "InvoicedQuantity", new XAttribute("unitCode", "NIU"), F(l.Quantity)),
                    new XElement(Cbc + "LineExtensionAmount", new XAttribute("currencyID", invoice.Currency), F(l.NetAmount)),
                    new XElement(Cac + "PricingReference",
                        new XElement(Cac + "AlternativeConditionPrice",
                            new XElement(Cbc + "PriceAmount", new XAttribute("currencyID", invoice.Currency), F(l.UnitPrice)),
                            new XElement(Cbc + "PriceTypeCode", "01"))),
                    new XElement(Cac + "TaxTotal",
                        new XElement(Cbc + "TaxAmount", new XAttribute("currencyID", invoice.Currency), F(l.TaxAmount)),
                        new XElement(Cac + "TaxSubtotal",
                            new XElement(Cbc + "TaxableAmount", new XAttribute("currencyID", invoice.Currency), F(l.NetAmount)),
                            new XElement(Cbc + "TaxAmount", new XAttribute("currencyID", invoice.Currency), F(l.TaxAmount)),
                            new XElement(Cac + "TaxCategory",
                                new XElement(Cbc + "Percent", F(l.TaxRate * 100)),
                                new XElement(Cbc + "TaxExemptionReasonCode", TaxExemptionCode(l.TaxCode)),
                                new XElement(Cac + "TaxScheme",
                                    new XElement(Cbc + "ID", "1000"),
                                    new XElement(Cbc + "Name", l.TaxName),
                                    new XElement(Cbc + "TaxTypeCode", "VAT"))))),
                    new XElement(Cac + "Item",
                        new XElement(Cbc + "Description", l.Description)),
                    new XElement(Cac + "Price",
                        new XElement(Cbc + "PriceAmount", new XAttribute("currencyID", invoice.Currency), F(l.UnitPrice)))))));

        return doc.Declaration + doc.ToString(SaveOptions.DisableFormatting);
    }

    /// <summary>UBL CreditNote (tipo 07) con DiscrepancyResponse + BillingReference al comprobante origen.</summary>
    private static string BuildCreditNote(Invoice invoice, string issuerRuc, string issuerName)
    {
        XNamespace cn = "urn:oasis:names:specification:ubl:schema:xsd:CreditNote-2";
        var custDocType = invoice.CustomerTaxId.Length == 11 ? "6" : "1";

        var doc = new XDocument(new XDeclaration("1.0", "utf-8", "no"),
            new XElement(cn + "CreditNote",
                new XAttribute(XNamespace.Xmlns + "cac", Cac),
                new XAttribute(XNamespace.Xmlns + "cbc", Cbc),
                new XElement(Cbc + "UBLVersionID", "2.1"),
                new XElement(Cbc + "CustomizationID", "2.0"),
                new XElement(Cbc + "ID", invoice.Number),
                new XElement(Cbc + "IssueDate", invoice.IssuedAtUtc?.ToString("yyyy-MM-dd") ?? DateTime.UtcNow.ToString("yyyy-MM-dd")),
                new XElement(Cbc + "DocumentCurrencyCode", invoice.Currency),
                new XElement(Cac + "DiscrepancyResponse",
                    new XElement(Cbc + "ReferenceID", invoice.ReferenceNumber ?? string.Empty),
                    new XElement(Cbc + "ResponseCode", "01"),
                    new XElement(Cbc + "Description", invoice.ReferenceReason ?? "Anulación de la operación")),
                new XElement(Cac + "BillingReference",
                    new XElement(Cac + "InvoiceDocumentReference",
                        new XElement(Cbc + "ID", invoice.ReferenceNumber ?? string.Empty),
                        new XElement(Cbc + "DocumentTypeCode", "01"))),
                new XElement(Cac + "AccountingSupplierParty",
                    new XElement(Cac + "Party",
                        new XElement(Cac + "PartyIdentification",
                            new XElement(Cbc + "ID", new XAttribute("schemeID", "6"), issuerRuc)),
                        new XElement(Cac + "PartyLegalEntity",
                            new XElement(Cbc + "RegistrationName", issuerName)))),
                new XElement(Cac + "AccountingCustomerParty",
                    new XElement(Cac + "Party",
                        new XElement(Cac + "PartyIdentification",
                            new XElement(Cbc + "ID", new XAttribute("schemeID", custDocType), invoice.CustomerTaxId)),
                        new XElement(Cac + "PartyLegalEntity",
                            new XElement(Cbc + "RegistrationName", invoice.CustomerName)))),
                new XElement(Cac + "TaxTotal",
                    new XElement(Cbc + "TaxAmount", new XAttribute("currencyID", invoice.Currency), F(invoice.TaxAmount)),
                    new XElement(Cac + "TaxSubtotal",
                        new XElement(Cbc + "TaxableAmount", new XAttribute("currencyID", invoice.Currency), F(invoice.Subtotal)),
                        new XElement(Cbc + "TaxAmount", new XAttribute("currencyID", invoice.Currency), F(invoice.TaxAmount)),
                        new XElement(Cac + "TaxCategory",
                            new XElement(Cac + "TaxScheme",
                                new XElement(Cbc + "ID", "1000"),
                                new XElement(Cbc + "Name", invoice.TaxName),
                                new XElement(Cbc + "TaxTypeCode", "VAT"))))),
                new XElement(Cac + "LegalMonetaryTotal",
                    new XElement(Cbc + "PayableAmount", new XAttribute("currencyID", invoice.Currency), F(invoice.Total))),
                invoice.Lines.Select((l, i) => new XElement(Cac + "CreditNoteLine",
                    new XElement(Cbc + "ID", i + 1),
                    new XElement(Cbc + "CreditedQuantity", new XAttribute("unitCode", "NIU"), F(l.Quantity)),
                    new XElement(Cbc + "LineExtensionAmount", new XAttribute("currencyID", invoice.Currency), F(l.NetAmount)),
                    new XElement(Cac + "TaxTotal",
                        new XElement(Cbc + "TaxAmount", new XAttribute("currencyID", invoice.Currency), F(l.TaxAmount)),
                        new XElement(Cac + "TaxSubtotal",
                            new XElement(Cbc + "TaxableAmount", new XAttribute("currencyID", invoice.Currency), F(l.NetAmount)),
                            new XElement(Cbc + "TaxAmount", new XAttribute("currencyID", invoice.Currency), F(l.TaxAmount)),
                            new XElement(Cac + "TaxCategory",
                                new XElement(Cbc + "Percent", F(l.TaxRate * 100)),
                                new XElement(Cbc + "TaxExemptionReasonCode", TaxExemptionCode(l.TaxCode)),
                                new XElement(Cac + "TaxScheme",
                                    new XElement(Cbc + "ID", "1000"),
                                    new XElement(Cbc + "Name", l.TaxName),
                                    new XElement(Cbc + "TaxTypeCode", "VAT"))))),
                    new XElement(Cac + "Item",
                        new XElement(Cbc + "Description", l.Description)),
                    new XElement(Cac + "Price",
                        new XElement(Cbc + "PriceAmount", new XAttribute("currencyID", invoice.Currency), F(l.UnitPrice)))))));

        return doc.Declaration + doc.ToString(SaveOptions.DisableFormatting);
    }

    public static string ComputeHash(string xml)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(xml))).ToLowerInvariant();

    /// <summary>Catálogo 07 SUNAT: afectación del IGV según regla de impuesto interna.</summary>
    private static string TaxExemptionCode(string taxCode) => taxCode switch
    {
        "EXONERADA" => "20",
        "INAFECTA" => "30",
        _ => "10" // Gravado - operación onerosa
    };

    private static string F(decimal v) => v.ToString("0.00", CultureInfo.InvariantCulture);
}
