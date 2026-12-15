using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Xml;

namespace Erp.Services.Sales.Application;

/// <summary>
/// Firma digital XMLDSig enveloped para comprobantes UBL 2.1 (SUNAT Perú):
/// inserta ext:UBLExtensions con el ds:Signature y enlaza la referencia
/// cac:Signature con cac:DigitalSignatureAttachment.
/// Config: Sunat:CertificatePath (.pfx) y Sunat:CertificatePassword.
/// </summary>
public static class XmlSigner
{
    private const string SignatureId = "SignatureSP";

    /// <summary>
    /// Firma el XML UBL con el certificado indicado y devuelve el documento firmado.
    /// </summary>
    public static string Sign(string ublXml, X509Certificate2 certificate, string signatureUri)
    {
        var doc = new XmlDocument { PreserveWhitespace = true };
        doc.LoadXml(ublXml);
        var root = doc.DocumentElement
            ?? throw new InvalidOperationException("El XML UBL no tiene elemento raíz.");

        // 1) Firma enveloped RSA-SHA256 sobre el documento completo.
        var signedXml = new SignedXml(doc)
        {
            SigningKey = certificate.GetRSAPrivateKey()
                     ?? throw new InvalidOperationException("El certificado no tiene clave privada RSA.")
        };
        signedXml.SignedInfo!.CanonicalizationMethod = SignedXml.XmlDsigC14NTransformUrl;
        signedXml.SignedInfo.SignatureMethod = SignedXml.XmlDsigRSASHA256Url;
        signedXml.Signature!.Id = SignatureId;

        var reference = new Reference { Uri = "", DigestMethod = SignedXml.XmlDsigSHA256Url };
        reference.AddTransform(new XmlDsigEnvelopedSignatureTransform());
        reference.AddTransform(new XmlDsigC14NTransform());
        signedXml.AddReference(reference);

        var keyInfo = new KeyInfo();
        keyInfo.AddClause(new KeyInfoX509Data(certificate));
        signedXml.KeyInfo = keyInfo;

        signedXml.ComputeSignature();
        var signatureElement = signedXml.GetXml();

        // 2) ext:UBLExtensions como primer hijo del documento.
        const string extNs = "urn:oasis:names:specification:ubl:schema:xsd:CommonExtensionComponents-2";
        var ublExtensions = doc.CreateElement("ext", "UBLExtensions", extNs);
        var ublExtension = doc.CreateElement("ext", "UBLExtension", extNs);
        var extensionContent = doc.CreateElement("ext", "ExtensionContent", extNs);
        extensionContent.AppendChild(doc.ImportNode(signatureElement, true));
        ublExtension.AppendChild(extensionContent);
        ublExtensions.AppendChild(ublExtension);
        root.InsertBefore(ublExtensions, root.FirstChild);

        // 3) cac:DigitalSignatureAttachment dentro del cac:Signature referenciando la firma.
        const string cacNs = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
        const string cbcNs = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";
        var signatureRef = root.GetElementsByTagName("cac:Signature", cacNs).Item(0);
        if (signatureRef is not null)
        {
            var attachment = doc.CreateElement("cac", "DigitalSignatureAttachment", cacNs);
            var externalRef = doc.CreateElement("cac", "ExternalReference", cacNs);
            var uri = doc.CreateElement("cbc", "URI", cbcNs);
            uri.InnerText = signatureUri;
            externalRef.AppendChild(uri);
            attachment.AppendChild(externalRef);
            signatureRef.AppendChild(attachment);
        }

        return doc.OuterXml;
    }

    /// <summary>Carga el certificado .pfx configurado o null si no aplica.</summary>
    public static X509Certificate2? LoadCertificate(IConfiguration configuration)
    {
        var path = configuration["Sunat:CertificatePath"];
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            return null;
#pragma warning disable SYSLIB0057 // X509CertificateLoader ambiguo con Microsoft.Bcl.Cryptography transitivo
        return new X509Certificate2(path, configuration["Sunat:CertificatePassword"] ?? string.Empty,
            X509KeyStorageFlags.EphemeralKeySet);
#pragma warning restore SYSLIB0057
    }
}
