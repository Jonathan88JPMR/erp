using Erp.Infrastructure.Extensions;
using Erp.Infrastructure.Observability;
using Erp.Infrastructure.Security;
using Erp.Services.HR.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddErpControllers();
builder.Services.AddErpObservability(builder.Configuration, "hr");
builder.Services.AddErpTenancy();
builder.Services.AddErpJwtBearer(builder.Configuration);
builder.Services.AddErpDbContext<HRDbContext>(builder.Configuration);
builder.Services.AddErpMessaging(builder.Configuration, typeof(HRDbContext).Assembly);
builder.Services.AddErpOutbox<HRDbContext>();

var app = builder.Build();

await app.UseErpDatabaseAsync<HRDbContext>();
await HRSeeder.SeedAsync(
    app.Services.CreateScope().ServiceProvider.GetRequiredService<HRDbContext>());

app.UseAuthentication();
app.UseErpTenancy();
app.UseAuthorization();
app.MapControllers().RequireAuthorization();
app.MapHealthChecks("/health");

app.Run();
