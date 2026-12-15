using Erp.Infrastructure.Security;
using System.Text.Json;
using Erp.Infrastructure.Tenancy;
using Erp.Services.CRM.Domain;
using Erp.Services.CRM.Infrastructure;
using Erp.SharedKernel.Contracts;
using MassTransit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.CRM.Controllers;

[ApiController]
[Route("api/[controller]")]
public class WhatsAppController : ControllerBase
{
    private readonly CRMDbContext _db;
    private readonly EvolutionApiClient _evolution;
    private readonly ITenantContext _tenant;
    private readonly IPublishEndpoint _bus;

    public WhatsAppController(CRMDbContext db, EvolutionApiClient evolution,
        ITenantContext tenant, IPublishEndpoint bus)
    {
        _db = db;
        _evolution = evolution;
        _tenant = tenant;
        _bus = bus;
    }

    public record SendMessageRequest(Guid CustomerId, string Instance, string Text);
    public record SendMediaRequest(Guid CustomerId, string Instance, string MediaType,
        string Media, string? Caption, string? FileName);
    public record AssignRequest(string AgentId);

    /// <summary>Conversaciones abiertas con su último mensaje.</summary>
    [HttpGet("conversations")]
    public async Task<IActionResult> GetConversations(CancellationToken ct)
        => Ok(await _db.WhatsAppConversations
            .Include(c => c.Messages.OrderByDescending(m => m.SentAtUtc).Take(1))
            .Where(c => c.Status != "Closed")
            .ToListAsync(ct));

    /// <summary>Historial de mensajes de una conversación.</summary>
    [HttpGet("conversations/{id:guid}/messages")]
    public async Task<IActionResult> GetMessages(Guid id, CancellationToken ct)
        => Ok(await _db.WhatsAppMessages
            .Where(m => m.ConversationId == id)
            .OrderBy(m => m.SentAtUtc)
            .ToListAsync(ct));

    /// <summary>Envía un WhatsApp al teléfono del cliente y registra la conversación.</summary>
    [HttpPost("send")]
    [RequirePermission("crm.whatsapp.send")]
    public async Task<IActionResult> Send([FromBody] SendMessageRequest request, CancellationToken ct)
    {
        var customer = await _db.Customers.FindAsync([request.CustomerId], ct);
        if (customer?.Phone is null)
            return BadRequest(new { error = "Cliente sin teléfono registrado." });

        var sent = await _evolution.SendTextAsync(request.Instance, customer.Phone, request.Text, ct);
        if (!sent)
            return StatusCode(502, new { error = "Evolution API no aceptó el mensaje." });

        var conversation = await _db.WhatsAppConversations
            .FirstOrDefaultAsync(c => c.CustomerId == customer.Id && c.Status != "Closed", ct);
        if (conversation is null)
        {
            conversation = new WhatsAppConversation
            {
                CustomerId = customer.Id,
                PhoneNumber = customer.Phone,
                InstanceName = request.Instance
            };
            _db.WhatsAppConversations.Add(conversation);
        }

        _db.WhatsAppMessages.Add(new WhatsAppMessage
        {
            ConversationId = conversation.Id,
            Direction = "Out",
            Text = request.Text
        });
        await _db.SaveChangesAsync(ct);

        return Ok(new { sent = true });
    }

    /// <summary>Envía media (imagen/audio/video/documento) por URL o base64.</summary>
    [HttpPost("send-media")]
    [RequirePermission("crm.whatsapp.send")]
    public async Task<IActionResult> SendMedia([FromBody] SendMediaRequest request, CancellationToken ct)
    {
        if (request.MediaType is not ("image" or "audio" or "video" or "document"))
            return BadRequest(new { error = "MediaType debe ser image, audio, video o document." });

        var customer = await _db.Customers.FindAsync([request.CustomerId], ct);
        if (customer?.Phone is null)
            return BadRequest(new { error = "Cliente sin teléfono registrado." });

        var sent = await _evolution.SendMediaAsync(request.Instance, customer.Phone,
            request.MediaType, request.Media, request.Caption, request.FileName, ct);
        if (!sent)
            return StatusCode(502, new { error = "Evolution API no aceptó la media." });

        var conversation = await _db.WhatsAppConversations
            .FirstOrDefaultAsync(c => c.CustomerId == customer.Id && c.Status != "Closed", ct);
        if (conversation is null)
        {
            conversation = new WhatsAppConversation
            {
                CustomerId = customer.Id,
                PhoneNumber = customer.Phone,
                InstanceName = request.Instance
            };
            _db.WhatsAppConversations.Add(conversation);
        }

        _db.WhatsAppMessages.Add(new WhatsAppMessage
        {
            ConversationId = conversation.Id,
            Direction = "Out",
            Text = request.Caption ?? $"[{request.MediaType}]",
            MediaType = request.MediaType,
            MediaUrl = request.Media.StartsWith("http") ? request.Media : null
        });
        await _db.SaveChangesAsync(ct);

        return Ok(new { sent = true });
    }

    /// <summary>Asigna la conversación a un agente y le envía una notificación.</summary>
    [HttpPost("conversations/{id:guid}/assign")]
    [RequirePermission("crm.whatsapp.assign")]
    public async Task<IActionResult> Assign(Guid id, [FromBody] AssignRequest request, CancellationToken ct)
    {
        var conversation = await _db.WhatsAppConversations
            .FirstOrDefaultAsync(c => c.Id == id, ct);
        if (conversation is null) return NotFound();
        if (string.IsNullOrWhiteSpace(request.AgentId))
            return BadRequest(new { error = "AgentId es requerido." });

        conversation.AssignedAgentId = request.AgentId;
        conversation.Status = "Assigned";
        var customerName = await _db.Customers
            .Where(c => c.Id == conversation.CustomerId)
            .Select(c => c.Name)
            .FirstOrDefaultAsync(ct);
        await _db.SaveChangesAsync(ct);

        await _bus.Publish(new NotificationRequested
        {
            TenantId = conversation.TenantId,
            Title = "Conversación asignada",
            Message = $"Se te asignó la conversación de WhatsApp con {customerName ?? conversation.PhoneNumber}.",
            Type = "Info",
            TargetUserId = request.AgentId
        }, ct);

        return Ok(conversation);
    }

    /// <summary>Desasigna la conversación (vuelve a Open).</summary>
    [HttpPost("conversations/{id:guid}/unassign")]
    [RequirePermission("crm.whatsapp.assign")]
    public async Task<IActionResult> Unassign(Guid id, CancellationToken ct)
    {
        var conversation = await _db.WhatsAppConversations.FindAsync([id], ct);
        if (conversation is null) return NotFound();

        conversation.AssignedAgentId = null;
        conversation.Status = "Open";
        await _db.SaveChangesAsync(ct);
        return Ok(conversation);
    }

    /// <summary>Cierra la conversación.</summary>
    [HttpPost("conversations/{id:guid}/close")]
    [RequirePermission("crm.whatsapp.assign")]
    public async Task<IActionResult> Close(Guid id, CancellationToken ct)
    {
        var conversation = await _db.WhatsAppConversations.FindAsync([id], ct);
        if (conversation is null) return NotFound();

        conversation.Status = "Closed";
        await _db.SaveChangesAsync(ct);
        return Ok(conversation);
    }

    /// <summary>Webhook para mensajes entrantes configurados en Evolution API.</summary>
    [AllowAnonymous]
    [HttpPost("webhook")]
    public async Task<IActionResult> Webhook([FromBody] JsonElement payload, CancellationToken ct)
    {
        // Formato Evolution API (messages.upsert):
        // { event, instance, data: { key: { remoteJid, fromMe, id }, message: { conversation } } }
        if (!payload.TryGetProperty("event", out var eventProp) ||
            eventProp.GetString() != "messages.upsert")
            return Accepted();

        var data = payload.GetProperty("data");
        var key = data.GetProperty("key");

        if (key.TryGetProperty("fromMe", out var fromMe) && fromMe.GetBoolean())
            return Accepted();

        var remoteJid = key.GetProperty("remoteJid").GetString() ?? string.Empty;
        var phone = remoteJid.Split('@')[0].TrimStart('+');
        if (string.IsNullOrEmpty(phone) || remoteJid.Contains("@g.us"))
            return Accepted(); // ignora grupos

        // Texto plano o media (imageMessage, documentMessage, etc. con caption/url).
        var text = string.Empty;
        var mediaType = "text";
        string? mediaUrl = null;
        if (data.TryGetProperty("message", out var message))
        {
            if (message.TryGetProperty("conversation", out var conversation))
            {
                text = conversation.GetString() ?? string.Empty;
            }
            else if (message.TryGetProperty("extendedTextMessage", out var extended)
                     && extended.TryGetProperty("text", out var extendedText))
            {
                text = extendedText.GetString() ?? string.Empty;
            }
            else
            {
                foreach (var prop in message.EnumerateObject())
                {
                    if (!prop.Name.EndsWith("Message")) continue;
                    var kind = prop.Name.Replace("Message", "").ToLowerInvariant();
                    if (kind is "image" or "audio" or "video" or "document" or "sticker")
                    {
                        mediaType = kind;
                        var inner = prop.Value;
                        if (inner.TryGetProperty("caption", out var caption))
                            text = caption.GetString() ?? string.Empty;
                        if (inner.TryGetProperty("url", out var url))
                            mediaUrl = url.GetString();
                        if (string.IsNullOrEmpty(text))
                            text = $"[{kind}]";
                        break;
                    }
                }
            }
        }

        var externalId = key.TryGetProperty("id", out var id) ? id.GetString() : null;
        var instance = payload.TryGetProperty("instance", out var inst) ? inst.GetString() ?? "" : "";

        // Idempotencia por id externo.
        if (externalId is not null && await _db.WhatsAppMessages
                .IgnoreQueryFilters().AnyAsync(m => m.ExternalMessageId == externalId, ct))
            return Accepted();

        var tenantId = _tenant.TenantId;
        var phoneSuffix = phone.Length > 9 ? phone.Substring(phone.Length - 9) : phone;
        var customer = await _db.Customers
            .FirstOrDefaultAsync(c => c.Phone != null && c.Phone.Contains(phoneSuffix), ct);

        // Si el número no existe, se crea un lead automáticamente.
        if (customer is null)
        {
            customer = new Customer { Name = $"WhatsApp {phone}", Phone = phone, Stage = "Lead" };
            _db.Customers.Add(customer);
        }

        var conv = await _db.WhatsAppConversations
            .FirstOrDefaultAsync(c => c.PhoneNumber == phone && c.Status != "Closed", ct);
        if (conv is null)
        {
            conv = new WhatsAppConversation
            {
                CustomerId = customer.Id,
                PhoneNumber = phone,
                InstanceName = instance,
                TenantId = tenantId
            };
            _db.WhatsAppConversations.Add(conv);
        }

        _db.WhatsAppMessages.Add(new WhatsAppMessage
        {
            ConversationId = conv.Id,
            Direction = "In",
            Text = text,
            MediaType = mediaType,
            MediaUrl = mediaUrl,
            ExternalMessageId = externalId,
            TenantId = tenantId
        });
        await _db.SaveChangesAsync(ct);

        return Accepted();
    }
}
