using Erp.Infrastructure.Extensions;
using Erp.Infrastructure.Observability;
using Erp.Infrastructure.Security;
using Erp.Services.Accounting.Application;
using Erp.Services.Accounting.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddErpControllers();
builder.Services.AddErpObservability(builder.Configuration, "accounting");
builder.Services.AddErpTenancy();
builder.Services.AddErpJwtBearer(builder.Configuration);
builder.Services.AddErpDbContext<AccountingDbContext>(builder.Configuration);
builder.Services.AddErpMessaging(builder.Configuration, typeof(AccountingDbContext).Assembly);
builder.Services.AddErpOutbox<AccountingDbContext>();
builder.Services.AddErpSequences<AccountingDbContext>();
builder.Services.AddScoped<DepreciationService>();
builder.Services.AddHostedService<DepreciationJob>();

var app = builder.Build();

await app.UseErpDatabaseAsync<AccountingDbContext>();
await AccountingSeeder.SeedAsync(
    app.Services.CreateScope().ServiceProvider.GetRequiredService<AccountingDbContext>());

app.UseAuthentication();
app.UseErpTenancy();
app.UseAuthorization();
app.MapControllers().RequireAuthorization();
app.MapHealthChecks("/health");

app.Run();
