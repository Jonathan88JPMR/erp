using Erp.Infrastructure.Extensions;
using Erp.Infrastructure.Observability;
using Erp.Infrastructure.Security;
using Erp.Services.Logistics.Application;
using Erp.Services.Logistics.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddErpControllers();
builder.Services.AddErpObservability(builder.Configuration, "logistics");
builder.Services.AddErpTenancy();
builder.Services.AddErpJwtBearer(builder.Configuration);
builder.Services.AddErpDbContext<LogisticsDbContext>(builder.Configuration);
builder.Services.AddErpMessaging(builder.Configuration, typeof(LogisticsDbContext).Assembly);
builder.Services.AddErpOutbox<LogisticsDbContext>();
builder.Services.AddErpSequences<LogisticsDbContext>();
builder.Services.AddErpCompanyParameters();
builder.Services.AddScoped<CostingService>();

var app = builder.Build();

await app.UseErpDatabaseAsync<LogisticsDbContext>();
await LogisticsSeeder.SeedAsync(
    app.Services.CreateScope().ServiceProvider.GetRequiredService<LogisticsDbContext>());

app.UseAuthentication();
app.UseErpTenancy();
app.UseAuthorization();
app.MapControllers().RequireAuthorization();
app.MapHealthChecks("/health");

app.Run();
