using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.OutputCaching;
using PortalTarefas.Web.Aplicacao;
using PortalTarefas.Web.Aplicacao.Contratos;
using PortalTarefas.Web.Capacidade;
using PortalTarefas.Web.Dominio;
using PortalTarefas.Web.Observabilidade;
using PortalTarefas.Web.Seguranca;

namespace PortalTarefas.Web.Api;

/// <summary>
/// Recurso REST /api/tarefas (Roteiro 4). Contrato:
///   GET    /api/tarefas                 200 PaginaTarefasDto | 400
///   GET    /api/tarefas/{id}            200 TarefaDetalhesDto | 400 | 404
///   POST   /api/tarefas                 201 TarefaDetalhesDto + Location | 400
///   PUT    /api/tarefas/{id}            200 TarefaDetalhesDto | 400 | 404 | 409 (versão desatualizada)
///   DELETE /api/tarefas/{id}            204 | 404 | 409 (tarefa com histórico de auditoria)
///   GET    /api/tarefas/{id}/auditoria  200 EventoAuditoriaDto[] | 404
/// Os tipos de retorno (Results&lt;...&gt;) e os Produces* alimentam o documento OpenAPI.
/// R6 — autorização no servidor (vale para a SPA, curl ou qualquer outro cliente):
///   leitura da lista e dos detalhes: pública;
///   auditoria (leitura privada): usuário autenticado (401 se anônimo);
///   POST: papel Usuario ou Administrador; PUT: mesmo papel + mesma equipe da tarefa ou claim
///   "tarefas:editar-outras-equipes" (403 se faltar); DELETE: somente Administrador (403 para os demais).
/// R7: GET /{id} usa output caching (30 s, só para anônimos); POST, PUT e DELETE invalidam a tag "tarefas".
///   POST gera o span "Tarefas.Criar" e incrementa a métrica portaltarefas.tarefas.criadas.
/// </summary>
public static class TarefasEndpoints
{
    public static RouteGroupBuilder MapTarefasEndpoints(this RouteGroupBuilder grupo)
    {
        grupo.WithTags("Tarefas");

        grupo.MapGet("/", ListarAsync)
            .WithName("ListarTarefas")
            .WithSummary("Lista tarefas com paginação, ordenação e filtros.")
            .WithDescription("Filtros e ordenação são aplicados no banco antes da paginação. " +
                             "Página além da última devolve 200 com 'itens' vazio.");

        grupo.MapGet("/{id:int}", ObterAsync)
            .WithName("ObterTarefa")
            .WithSummary("Obtém uma tarefa pelo identificador.")
            .CacheOutput(CapacidadeExtensions.PoliticaCacheTarefa)
            .ProducesProblem(StatusCodes.Status404NotFound);

        grupo.MapPost("/", CriarAsync)
            .AddEndpointFilter<ValidacaoFiltro<CriarTarefaDto>>()
            .WithName("CriarTarefa")
            .WithSummary("Cadastra uma tarefa (situação inicial Pendente) na equipe do usuário.")
            .RequireAuthorization(Politicas.CriarTarefa)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        grupo.MapPut("/{id:int}", AtualizarAsync)
            .AddEndpointFilter<ValidacaoFiltro<AtualizarTarefaDto>>()
            .WithName("AtualizarTarefa")
            .WithSummary("Substitui os campos editáveis de uma tarefa (exige a versão lida).")
            .RequireAuthorization(Politicas.EditarTarefa)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        grupo.MapDelete("/{id:int}", ExcluirAsync)
            .WithName("ExcluirTarefa")
            .WithSummary("Exclui uma tarefa sem histórico de auditoria (somente Administrador).")
            .RequireAuthorization(Politicas.Administrar)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        grupo.MapGet("/{id:int}/auditoria", ListarAuditoriaAsync)
            .WithName("ListarAuditoriaTarefa")
            .WithSummary("Lista os eventos de auditoria de uma tarefa (usuário autenticado).")
            .RequireAuthorization(Politicas.LeituraPrivada)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return grupo;
    }

    private static async Task<Results<Ok<PaginaTarefasDto>, ValidationProblem>> ListarAsync(
        [AsParameters] ConsultaTarefasRequest parametros, ITarefaService servico, TimeProvider relogio, CancellationToken ct)
    {
        var erros = parametros.Validar();
        if (erros.Count > 0)
            return TypedResults.ValidationProblem(erros, title: "Parâmetros de consulta inválidos.");

        var hoje = DateOnly.FromDateTime(relogio.GetLocalNow().DateTime);
        return TypedResults.Ok(await servico.ConsultarAsync(parametros.ParaConsulta(hoje), ct));
    }

    private static async Task<Results<Ok<TarefaDetalhesDto>, ValidationProblem, ProblemHttpResult>> ObterAsync(
        int id, ITarefaService servico, CancellationToken ct)
    {
        if (id <= 0)
            return TypedResults.ValidationProblem(
                new Dictionary<string, string[]> { ["id"] = ["O identificador deve ser maior que zero."] },
                title: "Parâmetros inválidos.");

        var tarefa = await servico.ObterAsync(id, ct);
        return tarefa is null ? NaoEncontrada(id) : TypedResults.Ok(TarefaDetalhesDto.De(tarefa));
    }

    private static async Task<CreatedAtRoute<TarefaDetalhesDto>> CriarAsync(
        CriarTarefaDto entrada, ClaimsPrincipal usuario, ITarefaService servico,
        [Microsoft.AspNetCore.Mvc.FromServices] IOutputCacheStore cache, CancellationToken ct)
    {
        // R7: span customizado da operação de negócio (aparece dentro do span da requisição POST).
        using var span = Telemetria.Fonte.StartActivity("Tarefas.Criar");
        span?.SetTag("tarefa.prioridade", entrada.Prioridade.ToString());

        var criada = await servico.CriarAsync(new Tarefa
        {
            // A equipe vem da claim do usuário autenticado, nunca do corpo da requisição.
            Equipe = usuario.FindFirstValue(TiposClaim.Equipe) ?? Tarefa.EquipePadrao,
            Titulo = entrada.Titulo.Trim(),
            Descricao = string.IsNullOrWhiteSpace(entrada.Descricao) ? null : entrada.Descricao.Trim(),
            Situacao = SituacaoTarefa.Pendente,
            Prioridade = entrada.Prioridade,
            Prazo = entrada.Prazo
        }, ct);

        span?.SetTag("tarefa.id", criada.Id);
        Telemetria.TarefasCriadas.Add(1, Telemetria.Tag("prioridade", criada.Prioridade.ToString()));
        await cache.EvictByTagAsync(CapacidadeExtensions.TagCacheTarefas, ct);

        // 201 com Location apontando para o GET da tarefa criada.
        return TypedResults.CreatedAtRoute(TarefaDetalhesDto.De(criada), "ObterTarefa", new { id = criada.Id });
    }

    private static async Task<Results<Ok<TarefaDetalhesDto>, ProblemHttpResult, ForbidHttpResult>> AtualizarAsync(
        int id, AtualizarTarefaDto entrada, HttpContext http, IHostEnvironment ambiente, ITarefaService servico,
        IAuthorizationService autorizacao, [Microsoft.AspNetCore.Mvc.FromServices] IOutputCacheStore cache, CancellationToken ct)
    {
        // R6: autorização baseada em recurso. O papel já foi conferido pela política do endpoint;
        // aqui a política "EditarTarefaDaEquipe" compara as claims do usuário com a equipe da tarefa.
        var existente = await servico.ObterAsync(id, ct);
        if (existente is null)
            return NaoEncontrada(id);
        if (!(await autorizacao.AuthorizeAsync(http.User, existente, Politicas.EditarTarefaDaEquipe)).Succeeded)
            return TypedResults.Forbid();

        // Gatilho de teste do R3 (rollback). Lido direto da query para não fazer parte do contrato público,
        // e só honrado em Development.
        var simularFalha = ambiente.IsDevelopment() && http.Request.Query["simularFalha"] == "true";

        var resultado = await servico.AtualizarAsync(id, entrada.Versao!.Value, t =>
        {
            t.Titulo = entrada.Titulo.Trim();
            t.Descricao = string.IsNullOrWhiteSpace(entrada.Descricao) ? null : entrada.Descricao.Trim();
            t.Situacao = entrada.Situacao;
            t.Prioridade = entrada.Prioridade;
            t.Prazo = entrada.Prazo;
        }, simularFalha, ct);

        switch (resultado)
        {
            case ResultadoAtualizacao.NaoEncontrada:
                return NaoEncontrada(id);
            case ResultadoAtualizacao.Conflito:
                // Extensão útil e não sensível: a versão atual, para o cliente reler e decidir.
                var atual = await servico.ObterAsync(id, ct);
                return TypedResults.Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Conflito de concorrência.",
                    detail: "A tarefa foi alterada depois da sua leitura. Leia novamente e reaplique a alteração.",
                    extensions: new Dictionary<string, object?> { ["versaoAtual"] = atual?.Versao });
            default:
                await cache.EvictByTagAsync(CapacidadeExtensions.TagCacheTarefas, ct);
                var atualizada = await servico.ObterAsync(id, ct);
                return TypedResults.Ok(TarefaDetalhesDto.De(atualizada!));
        }
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> ExcluirAsync(
        int id, ITarefaService servico, [Microsoft.AspNetCore.Mvc.FromServices] IOutputCacheStore cache, CancellationToken ct)
    {
        var resultado = await servico.ExcluirAsync(id, ct);
        if (resultado == ResultadoExclusao.Excluida)
            await cache.EvictByTagAsync(CapacidadeExtensions.TagCacheTarefas, ct);

        return resultado switch
        {
            ResultadoExclusao.Excluida => TypedResults.NoContent(),
            ResultadoExclusao.PossuiHistorico => TypedResults.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Tarefa com histórico.",
                detail: "Tarefas com eventos de auditoria não podem ser excluídas; altere a situação para Concluida."),
            _ => NaoEncontrada(id)
        };
    }

    private static async Task<Results<Ok<IReadOnlyList<EventoAuditoriaDto>>, ProblemHttpResult>> ListarAuditoriaAsync(
        int id, ITarefaService servico, CancellationToken ct)
    {
        if (await servico.ObterAsync(id, ct) is null)
            return NaoEncontrada(id);
        var eventos = await servico.ListarAuditoriaAsync(id, ct);
        return TypedResults.Ok<IReadOnlyList<EventoAuditoriaDto>>(eventos.Select(EventoAuditoriaDto.De).ToList());
    }

    private static ProblemHttpResult NaoEncontrada(int id) =>
        TypedResults.Problem(statusCode: StatusCodes.Status404NotFound,
            title: "Tarefa não encontrada.", detail: $"Não existe tarefa com o identificador {id}.");
}
