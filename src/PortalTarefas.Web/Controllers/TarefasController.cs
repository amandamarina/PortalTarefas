using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PortalTarefas.Web.Aplicacao;
using PortalTarefas.Web.Dominio;
using PortalTarefas.Web.Seguranca;
using PortalTarefas.Web.ViewModels;

namespace PortalTarefas.Web.Controllers;

/// <summary>
/// Controller MVC enxuto: valida pelo ModelState, delega ao ITarefaService e escolhe a view.
/// Não acessa dados diretamente nem contém regra de negócio.
/// R6: as páginas de cadastro e edição exigem as mesmas políticas da API. Sem isso, o formulário MVC
/// seria um caminho para gravar "fora da SPA" sem autorização. Leitura continua pública.
/// </summary>
public sealed class TarefasController(ITarefaService servico, TimeProvider relogio) : Controller
{
    private DateOnly Hoje => DateOnly.FromDateTime(relogio.GetLocalNow().DateTime);

    public async Task<IActionResult> Index(SituacaoTarefa? situacao, CancellationToken ct)
    {
        var tarefas = await servico.ListarAsync(situacao, null, ct);
        var itens = tarefas.Select(t => TarefaResumoViewModel.De(t, Hoje)).ToList();
        return View(new ListaTarefasViewModel(situacao, itens));
    }

    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var tarefa = await servico.ObterAsync(id, ct);
        return tarefa is null ? TarefaNaoEncontrada(id) : View(TarefaDetalhesViewModel.De(tarefa, Hoje));
    }

    [HttpGet]
    [Authorize(Policy = Politicas.CriarTarefa)]
    public IActionResult Create() => View(new TarefaInputModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Politicas.CriarTarefa)]
    public async Task<IActionResult> Create(TarefaInputModel entrada, CancellationToken ct)
    {
        // Com erros, a mesma view volta com os dados digitados e as mensagens de cada campo.
        if (!ModelState.IsValid)
            return View(entrada);

        var nova = entrada.ParaNovaTarefa();
        nova.Equipe = User.FindFirstValue(TiposClaim.Equipe) ?? Tarefa.EquipePadrao;
        var criada = await servico.CriarAsync(nova, ct);
        TempData["Mensagem"] = $"Tarefa {criada.Id} cadastrada.";
        return RedirectToAction(nameof(Details), new { id = criada.Id });
    }

    [HttpGet]
    [Authorize(Policy = Politicas.EditarTarefa)]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var tarefa = await servico.ObterAsync(id, ct);
        if (tarefa is null)
            return TarefaNaoEncontrada(id);
        if (!await PodeEditarAsync(tarefa))
            return Forbid();
        ViewData["Id"] = id;
        return View(TarefaInputModel.De(tarefa));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Politicas.EditarTarefa)]
    public async Task<IActionResult> Edit(int id, TarefaInputModel entrada, CancellationToken ct)
    {
        var atual = await servico.ObterAsync(id, ct);
        if (atual is null)
            return TarefaNaoEncontrada(id);
        if (!await PodeEditarAsync(atual))
            return Forbid();

        ViewData["Id"] = id;
        if (!ModelState.IsValid)
            return View(entrada);

        // R3: a versão do campo oculto é comparada com a do banco; se outra pessoa salvou antes, há conflito.
        var resultado = await servico.AtualizarAsync(id, entrada.Versao, t => entrada.AplicarEm(t), ct: ct);
        switch (resultado)
        {
            case ResultadoAtualizacao.NaoEncontrada:
                return TarefaNaoEncontrada(id);
            case ResultadoAtualizacao.Conflito:
                ModelState.AddModelError(string.Empty,
                    "Esta tarefa foi alterada por outra pessoa depois que você abriu o formulário. Recarregue a página para ver a versão atual.");
                return View(entrada);
            default:
                TempData["Mensagem"] = $"Tarefa {id} atualizada.";
                return RedirectToAction(nameof(Details), new { id });
        }
    }

    // Mesma política baseada em recurso usada pela API (equipe ou permissão para outras equipes).
    // O serviço é obtido da requisição para não alterar o construtor usado pelos testes do Roteiro 2.
    private async Task<bool> PodeEditarAsync(Tarefa tarefa)
    {
        var autorizacao = HttpContext.RequestServices.GetRequiredService<IAuthorizationService>();
        return (await autorizacao.AuthorizeAsync(User, tarefa, Politicas.EditarTarefaDaEquipe)).Succeeded;
    }

    private ViewResult TarefaNaoEncontrada(int id)
    {
        var view = View("NaoEncontrada", id);
        view.StatusCode = StatusCodes.Status404NotFound;
        return view;
    }
}
