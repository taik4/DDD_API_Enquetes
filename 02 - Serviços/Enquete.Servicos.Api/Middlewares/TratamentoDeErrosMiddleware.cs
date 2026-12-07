using System.Net;
using System.Text.Json;

namespace Enquete.Servicos.Api.Middlewares;

/// <summary>
/// Converte exceções de domínio em respostas HTTP e registra erros nos logs.
/// </summary>
public class TratamentoDeErrosMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<TratamentoDeErrosMiddleware> _logger;

    public TratamentoDeErrosMiddleware(RequestDelegate next, ILogger<TratamentoDeErrosMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning("Recurso não encontrado em {Metodo} {Caminho}: {Mensagem}",
                context.Request.Method, context.Request.Path, ex.Message);
            await Escrever(context, HttpStatusCode.NotFound, ex.Message);
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
        {
            _logger.LogWarning("Regra de negócio violada em {Metodo} {Caminho}: {Mensagem}",
                context.Request.Method, context.Request.Path, ex.Message);
            await Escrever(context, HttpStatusCode.BadRequest, ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro não tratado em {Metodo} {Caminho}",
                context.Request.Method, context.Request.Path);
            await Escrever(context, HttpStatusCode.InternalServerError, "Erro interno no servidor.");
        }
    }

    private static Task Escrever(HttpContext context, HttpStatusCode status, string mensagem)
    {
        context.Response.StatusCode = (int)status;
        context.Response.ContentType = "application/json";
        return context.Response.WriteAsync(JsonSerializer.Serialize(new { erro = mensagem }));
    }
}
