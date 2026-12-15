using Erp.Infrastructure.Extensions;
using Erp.Infrastructure.Observability;
using Erp.Infrastructure.Security;
using Erp.Services.Identity.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddErpControllers();
builder.Services.AddErpObservability(builder.Configuration, "identity");
builder.Services.AddErpTenancy();
builder.Services.AddErpJwtBearer(builder.Configuration);
builder.Services.AddErpDbContext<IdentityDbContext>(builder.Configuration);
builder.Services.AddErpMessaging(builder.Configuration, typeof(IdentityDbContext).Assembly);
builder.Services.AddErpOutbox<IdentityDbContext>();
builder.Services.AddScoped<TokenService>();

var app = builder.Build();

await app.UseErpDatabaseAsync<IdentityDbContext>();
await IdentitySeeder.SeedAsync(
    app.Services.CreateScope().ServiceProvider.GetRequiredService<IdentityDbContext>());

app.UseAuthentication();
app.UseErpTenancy();
app.UseAuthorization();
app.MapControllers().RequireAuthorization();
app.MapHealthChecks("/health");

app.Run();
