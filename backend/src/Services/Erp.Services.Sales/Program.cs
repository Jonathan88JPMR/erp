using Erp.Infrastructure.Extensions;
using Erp.Infrastructure.Observability;
using Erp.Infrastructure.Security;
using Erp.Services.Sales.Application;
using Erp.Services.Sales.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddErpControllers();
builder.Services.AddErpObservability(builder.Configuration, "sales");
builder.Services.AddErpTenancy();
builder.Services.AddErpJwtBearer(builder.Configuration);
builder.Services.AddErpDbContext<SalesDbContext>(builder.Configuration);
builder.Services.AddErpMessaging(builder.Configuration, typeof(SalesDbContext).Assembly);
builder.Services.AddErpOutbox<SalesDbContext>();
builder.Services.AddErpSequences<SalesDbContext>();
builder.Services.AddHttpClient("sunat");
builder.Services.AddErpCompanyParameters();
builder.Services.AddScoped<EffectiveTaxEngine>();
builder.Services.AddScoped<EInvoiceService>();
builder.Services.AddScoped<IEInvoiceProvider>(sp =>
    string.Equals(sp.GetRequiredService<IConfiguration>()["Sunat:Provider"], "Ose", StringComparison.OrdinalIgnoreCase)
        ? new OseEInvoiceProvider(sp.GetRequiredService<IConfiguration>(), sp.GetRequiredService<IHttpClientFactory>())
        : new SimulatedEInvoiceProvider(sp.GetRequiredService<IConfiguration>()));

var app = builder.Build();

await app.UseErpDatabaseAsync<SalesDbContext>();

app.UseAuthentication();
app.UseErpTenancy();
app.UseAuthorization();
app.MapControllers().RequireAuthorization();
app.MapHealthChecks("/health");

app.Run();
