using MposApi.Api.Middleware;
using MposApi.Application;
using MposApi.Application.Options;
using MposApi.Infrastructure;
using MposApi.Infrastructure.Persistence;
using MposApi.Infrastructure.Persistence.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddJsonFile(
    $"appsettings.{builder.Environment.EnvironmentName}.local.json",
    optional: true,
    reloadOnChange: true);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Info.Title = "Mpos API";
        document.Info.Version = "v1";

        return Task.CompletedTask;
    });
});

var clientApps = builder.Configuration.GetSection("ClientApps").Get<List<ClientAppOptions>>() ?? [];
builder.Services.AddSingleton<IOptions<List<ClientAppOptions>>>(new OptionsWrapper<List<ClientAppOptions>>(clientApps));

var legacyCors = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
var corsOrigins = clientApps
    .SelectMany(a => a.AllowedOrigins ?? [])
    .Concat(legacyCors)
    .Where(o => !string.IsNullOrWhiteSpace(o))
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();

if (corsOrigins.Length > 0)
{
    builder.Services.AddCors(options =>
    {
        options.AddDefaultPolicy(policy =>
            policy.WithOrigins(corsOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod());
    });
}

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await dbContext.Database.MigrateAsync();

    var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();

    if (app.Environment.IsDevelopment() && configuration.GetValue("Seed:Enabled", false))
    {
        var seeder = scope.ServiceProvider.GetRequiredService<IDevelopmentDataSeeder>();
        await seeder.SeedAsync();
    }
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options => options.WithTitle("Mpos API"));
}

if (corsOrigins.Length > 0)
{
    app.UseCors();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseMiddleware<AppClientMiddleware>();
app.UseAuthentication();
app.UseMiddleware<TenantContextMiddleware>();
app.UseAuthorization();
app.MapControllers();

app.Run();
