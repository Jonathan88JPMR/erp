using Erp.Infrastructure.Extensions;
using Erp.Infrastructure.Observability;
using Erp.Infrastructure.Security;
using Erp.Services.Tenant.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddErpControllers();
builder.Services.AddErpObservability(builder.Configuration, "tenant");
builder.Services.AddErpTenancy();
builder.Services.AddErpJwtBearer(builder.Configuration);
builder.Services.AddErpDbContext<TenantDbContext>(builder.Configuration);
builder.Services.AddErpMessaging(builder.Configuration, typeof(TenantDbContext).Assembly);
builder.Services.AddErpOutbox<TenantDbContext>();

var app = builder.Build();

await app.UseErpDatabaseAsync<TenantDbContext>();
await TenantSeeder.SeedAsync(
    app.Services.CreateScope().ServiceProvider.GetRequiredService<TenantDbContext>());

app.UseAuthentication();
app.UseErpTenancy();
app.UseAuthorization();
app.MapControllers().RequireAuthorization();
app.MapHealthChecks("/health");

app.Run();
