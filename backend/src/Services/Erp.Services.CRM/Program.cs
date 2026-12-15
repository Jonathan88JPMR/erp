using Erp.Infrastructure.Extensions;
using Erp.Infrastructure.Observability;
using Erp.Infrastructure.Security;
using Erp.Services.CRM.Application;
using Erp.Services.CRM.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddErpControllers();
builder.Services.AddErpObservability(builder.Configuration, "crm");
builder.Services.AddErpTenancy();
builder.Services.AddErpJwtBearer(builder.Configuration);
builder.Services.AddErpDbContext<CRMDbContext>(builder.Configuration);
builder.Services.AddErpMessaging(builder.Configuration, typeof(CRMDbContext).Assembly);
builder.Services.AddErpOutbox<CRMDbContext>();
builder.Services.AddHttpClient<EvolutionApiClient>();
builder.Services.AddHostedService<RentalMaintenanceJob>();

var app = builder.Build();

await app.UseErpDatabaseAsync<CRMDbContext>();
await CRMSeeder.SeedAsync(
    app.Services.CreateScope().ServiceProvider.GetRequiredService<CRMDbContext>());

app.UseAuthentication();
app.UseErpTenancy();
app.UseAuthorization();
app.MapControllers().RequireAuthorization();
app.MapHealthChecks("/health");

app.Run();
