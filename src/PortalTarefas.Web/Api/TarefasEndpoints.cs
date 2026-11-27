using Microsoft.AspNetCore.Mvc;
using PortalTarefas.Web.Aplicacao;
using PortalTarefas.Web.Aplicacao.Contratos;
using PortalTarefas.Web.Dominio;

namespace PortalTarefas.Web.Api;

/// <summary>Endpoints de tarefas em Minimal API, registrados em um grupo de rotas próprio.</summary>
public static class TarefasEndpoints
{
    public const string CabecalhoCliente = "X-Cliente-Id";

    public static RouteGroupBuilder MapTarefasEndpoints(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/", ListarAsync);
        grupo.MapGet("/{id:int}", ObterAsync).WithName("ObterTarefa");
        grupo.MapPost("/", CriarAsync).AddEndpointFilter<ValidacaoFiltro<NovaTarefaRequest>>();
        grupo.MapPut("/{id:int}", AtualizarAsync).AddEndpointFilter<ValidacaoFiltro<AtualizarTarefaRequest>>();
        grupo.MapGet("/{id:int}/auditoria", ListarAuditoriaAsync);
        return grupo;
    }

    // Binding de três fontes: filtros pela query string e identificação do cliente pelo cabeçalho (opcional).
    private static async Task<IResult> ListarAsync(
        [FromQuery] SituacaoTarefa? situacao,
        [FromQuery] string? busca,
        [FromHeader(Name = CabecalhoCliente)] string? clienteId,
        HttpContext http,
        ITarefaService servico,
        CancellationToken ct)
    {
        if (clienteId is not null)
        {
            if (clienteId.Length > 50 || !clienteId.All(c => char.IsAsciiLetterOrDigit(c) || c == '-'))
                return TypedResults.ValidationProblem(new Dictionary<string, string[]>
                {
                    [CabecalhoCliente] = ["Use até 50 caracteres entre letras, dígitos e hífen."]
                });
            http.Response.Headers["X-Cliente-Atendido"] = clienteId;
        }

        var tarefas = await servico.ListarAsync(situacao, busca, ct);
        return TypedResults.Ok(tarefas.Select(TarefaDto.De));
    }

    // Binding pela rota: a restrição {id:int} rejeita valores não numéricos antes do handler.
    private static async Task<IResult> ObterAsync(int id, ITarefaService servico, CancellationToken ct)
    {
        if (id <= 0)
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["id"] = ["O identificador deve ser maior que zero."]
            });

        var tarefa = await servico.ObterAsync(id, ct);
        return tarefa is null ? NaoEncontrada(id) : TypedResults.Ok(TarefaDto.De(tarefa));
    }

    // Binding pelo corpo JSON; a validação acontece no ValidacaoFiltro antes deste método.
    private static async Task<IResult> CriarAsync(NovaTarefaRequest entrada, ITarefaService servico, CancellationToken ct)
    {
        var criada = await servico.CriarAsync(new Tarefa
        {
            Titulo = entrada.Titulo.Trim(),
            Descricao = entrada.Descricao?.Trim(),
            Situacao = entrada.Situacao
        }, ct);
        return TypedResults.CreatedAtRoute(TarefaDto.De(criada), "ObterTarefa", new { id = criada.Id });
    }

    // R3: edição com token de concorrência e auditoria na mesma transação.
    // simularFalha só é aceito em Development, para provocar o rollback.
    private static async Task<IResult> AtualizarAsync(int id, AtualizarTarefaRequest entrada,
        [FromQuery] bool? simularFalha, IHostEnvironment ambiente, ITarefaService servico, CancellationToken ct)
    {
        var falhar = simularFalha == true && ambiente.IsDevelopment();
        var resultado = await servico.AtualizarAsync(id, entrada.Versao!.Value, t =>
        {
            t.Titulo = entrada.Titulo.Trim();
            t.Descricao = entrada.Descricao?.Trim();
            t.Situacao = entrada.Situacao;
        }, falhar, ct);

        switch (resultado)
        {
            case ResultadoAtualizacao.NaoEncontrada:
                return NaoEncontrada(id);
            case ResultadoAtualizacao.Conflito:
                var atual = await servico.ObterAsync(id, ct);
                return TypedResults.Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Conflito de concorrência.",
                    detail: "A tarefa foi alterada depois da sua leitura. Leia novamente e reaplique a alteração.",
                    extensions: new Dictionary<string, object?> { ["versaoAtual"] = atual?.Versao });
            default:
                var atualizada = await servico.ObterAsync(id, ct);
                return TypedResults.Ok(TarefaDto.De(atualizada!));
        }
    }

    private static async Task<IResult> ListarAuditoriaAsync(int id, ITarefaService servico, CancellationToken ct)
    {
        var eventos = await servico.ListarAuditoriaAsync(id, ct);
        return TypedResults.Ok(eventos.Select(EventoAuditoriaDto.De));
    }

    private static IResult NaoEncontrada(int id) =>
        TypedResults.Problem(statusCode: StatusCodes.Status404NotFound,
            title: "Tarefa não encontrada.", detail: $"Não existe tarefa com o identificador {id}.");
}
