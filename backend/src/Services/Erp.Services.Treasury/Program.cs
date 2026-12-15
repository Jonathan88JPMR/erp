using Erp.Infrastructure.Extensions;
using Erp.Infrastructure.Observability;
using Erp.Infrastructure.Security;
using Erp.Services.Treasury.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddErpControllers();
builder.Services.AddErpObservability(builder.Configuration, "treasury");
builder.Services.AddErpTenancy();
builder.Services.AddErpJwtBearer(builder.Configuration);
builder.Services.AddErpDbContext<TreasuryDbContext>(builder.Configuration);
builder.Services.AddErpMessaging(builder.Configuration, typeof(TreasuryDbContext).Assembly);
builder.Services.AddErpOutbox<TreasuryDbContext>();

var app = builder.Build();

await app.UseErpDatabaseAsync<TreasuryDbContext>();
await TreasurySeeder.SeedAsync(
    app.Services.CreateScope().ServiceProvider.GetRequiredService<TreasuryDbContext>());

app.UseAuthentication();
app.UseErpTenancy();
app.UseAuthorization();
app.MapControllers().RequireAuthorization();
app.MapHealthChecks("/health");

app.Run();
