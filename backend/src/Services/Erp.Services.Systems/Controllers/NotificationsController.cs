using Erp.Infrastructure.Security;
using Erp.Services.Systems.Domain;
using Erp.Services.Systems.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Systems.Controllers;

[ApiController]
[Route("api/[controller]")]
public class NotificationsController : ControllerBase
{
    private readonly SystemsDbContext _db;
    private readonly EmailSender _email;

    public NotificationsController(SystemsDbContext db, EmailSender email)
    {
        _db = db;
        _email = email;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] bool? unreadOnly, CancellationToken ct)
    {
        var query = _db.Notifications.AsQueryable();
        if (unreadOnly == true) query = query.Where(n => !n.IsRead);
        return Ok(await query.OrderByDescending(n => n.CreatedAtUtc).Take(100).ToListAsync(ct));
    }

    [HttpPost]
    [RequirePermission("systems.notifications.create")]
    public async Task<IActionResult> Create([FromBody] Notification notification, CancellationToken ct)
    {
        _db.Notifications.Add(notification);
        await _db.SaveChangesAsync(ct);
        await _email.SendAsync($"[ERP] {notification.Title}", notification.Message, ct: ct);
        return CreatedAtAction(nameof(GetAll), new { id = notification.Id }, notification);
    }

    [HttpPost("{id:guid}/read")]
    [RequirePermission("systems.notifications.read")]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken ct)
    {
        var notification = await _db.Notifications.FindAsync([id], ct);
        if (notification is null) return NotFound();
        notification.IsRead = true;
        await _db.SaveChangesAsync(ct);
        return Ok(notification);
    }
}
