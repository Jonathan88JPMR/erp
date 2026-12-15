using Erp.Infrastructure.Security;
using System.Text.Json;
using Erp.Infrastructure.Tenancy;
using Erp.Services.CRM.Domain;
using Erp.Services.CRM.Infrastructure;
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

    public WhatsAppController(CRMDbContext db, EvolutionApiClient evolution, ITenantContext tenant)
    {
        _db = db;
        _evolution = evolution;
        _tenant = tenant;
    }

    public record SendMessageRequest(Guid CustomerId, string Instance, string Text);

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

        var text = data.TryGetProperty("message", out var message) &&
                   message.TryGetProperty("conversation", out var conversation)
            ? conversation.GetString() ?? string.Empty
            : string.Empty;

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
            ExternalMessageId = externalId,
            TenantId = tenantId
        });
        await _db.SaveChangesAsync(ct);

        return Accepted();
    }
}
