using Erp.Infrastructure.Extensions;
using Erp.Infrastructure.Observability;
using Erp.Infrastructure.Security;
using Erp.Services.Finance.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddErpControllers();
builder.Services.AddErpObservability(builder.Configuration, "finance");
builder.Services.AddErpTenancy();
builder.Services.AddErpJwtBearer(builder.Configuration);
builder.Services.AddErpDbContext<FinanceDbContext>(builder.Configuration);
builder.Services.AddErpMessaging(builder.Configuration, typeof(FinanceDbContext).Assembly);
builder.Services.AddErpOutbox<FinanceDbContext>();

var app = builder.Build();

await app.UseErpDatabaseAsync<FinanceDbContext>();

app.UseAuthentication();
app.UseErpTenancy();
app.UseAuthorization();
app.MapControllers().RequireAuthorization();
app.MapHealthChecks("/health");

app.Run();
