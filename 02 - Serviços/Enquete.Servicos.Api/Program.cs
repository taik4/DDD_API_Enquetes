using System.Text.Json;
using Enquete.Infra.Data.Contextos;
using Enquete.Infra.IoC;
using Enquete.Servicos.Api.Middlewares;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Enquete API", Version = "v1" });
});

builder.Services.AddInfrastructure(builder.Configuration);

// Observabilidade: /health/live (processo de pé) e /health (inclui banco de dados)
builder.Services.AddHealthChecks()
    .AddCheck("self", () => HealthCheckResult.Healthy(), tags: new[] { "live" })
    .AddDbContextCheck<EnqueteContexto>("mysql", tags: new[] { "ready" });

builder.Services.AddCors(options =>
{
    options.AddPolicy("Allow", policy =>
    {
        policy.AllowAnyOrigin()
            .AllowAnyMethod()
            .AllowAnyHeader();
    });
});

var app = builder.Build();

app.UseMiddleware<TratamentoDeErrosMiddleware>();
app.UseCors("Allow");

// Swagger habilitado em Development ou quando ENABLE_SWAGGER=true (útil no container)
if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("ENABLE_SWAGGER"))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();
app.MapControllers();

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = c => c.Tags.Contains("live")
});
app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = async (ctx, report) =>
    {
        ctx.Response.ContentType = "application/json";
        await ctx.Response.WriteAsync(JsonSerializer.Serialize(new
        {
            status = report.Status.ToString(),
            versao = app.Configuration["APP_VERSION"] ?? "dev",
            checks = report.Entries.Select(e => new { nome = e.Key, status = e.Value.Status.ToString() })
        }));
    }
});

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<EnqueteContexto>();
    db.Database.Migrate();
}

app.Logger.LogInformation("Enquete API iniciada. Versão: {Versao}", app.Configuration["APP_VERSION"] ?? "dev");

app.Run();
