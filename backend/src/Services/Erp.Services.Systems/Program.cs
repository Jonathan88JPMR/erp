using Erp.Infrastructure.Extensions;
using Erp.Infrastructure.Observability;
using Erp.Infrastructure.Security;
using Erp.Services.Systems.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddErpControllers();
builder.Services.AddErpObservability(builder.Configuration, "systems");
builder.Services.AddErpTenancy();
builder.Services.AddErpJwtBearer(builder.Configuration);
builder.Services.AddErpDbContext<SystemsDbContext>(builder.Configuration);
builder.Services.AddErpMessaging(builder.Configuration, typeof(SystemsDbContext).Assembly);
builder.Services.AddErpOutbox<SystemsDbContext>();
builder.Services.AddSingleton<EmailSender>();

var app = builder.Build();

await app.UseErpDatabaseAsync<SystemsDbContext>();
await SystemsSeeder.SeedAsync(
    app.Services.CreateScope().ServiceProvider.GetRequiredService<SystemsDbContext>());

app.UseAuthentication();
app.UseErpTenancy();
app.UseAuthorization();
app.MapControllers().RequireAuthorization();
app.MapHealthChecks("/health");

app.Run();
