using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MimeKit;

namespace Erp.Services.Systems.Infrastructure;

/// <summary>
/// Envía correos por SMTP según la sección "Smtp" de configuración.
/// Si "Smtp:Enabled" no es true, las llamadas son no-op (dev sin buzón).
/// En docker-compose de dev se apunta a Mailpit (buzón en :8025).
/// </summary>
public class EmailSender(IConfiguration configuration, ILogger<EmailSender> logger)
{
    public async Task SendAsync(string subject, string body, string? to = null, CancellationToken ct = default)
    {
        if (!string.Equals(configuration["Smtp:Enabled"], "true", StringComparison.OrdinalIgnoreCase))
            return;

        var host = configuration["Smtp:Host"];
        var from = configuration["Smtp:From"];
        var recipient = to ?? configuration["Smtp:DefaultRecipient"];
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(recipient))
        {
            logger.LogWarning("Smtp habilitado pero falta Host/From/destinatario; correo '{Subject}' no enviado", subject);
            return;
        }

        var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse(from));
        message.To.Add(MailboxAddress.Parse(recipient));
        message.Subject = subject;
        message.Body = new TextPart("plain") { Text = body };

        try
        {
            using var client = new SmtpClient();
            var port = int.TryParse(configuration["Smtp:Port"], out var p) ? p : 25;
            var useSsl = string.Equals(configuration["Smtp:UseSsl"], "true", StringComparison.OrdinalIgnoreCase);
            await client.ConnectAsync(host, port, useSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.Auto, ct);

            var user = configuration["Smtp:User"];
            if (!string.IsNullOrWhiteSpace(user))
                await client.AuthenticateAsync(user, configuration["Smtp:Password"] ?? string.Empty, ct);

            await client.SendAsync(FormatOptions.Default, message, cancellationToken: ct);
            await client.DisconnectAsync(true, ct);
            logger.LogInformation("Correo '{Subject}' enviado a {To}", subject, recipient);
        }
        catch (Exception ex)
        {
            // El correo es best-effort: la notificación in-app ya quedó persistida.
            logger.LogWarning(ex, "No se pudo enviar el correo '{Subject}' a {To}", subject, recipient);
        }
    }
}
