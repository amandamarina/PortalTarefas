using Microsoft.AspNetCore.Mvc;
using PortalTarefas.Web.Aplicacao;
using PortalTarefas.Web.Dominio;
using PortalTarefas.Web.ViewModels;

namespace PortalTarefas.Web.Controllers;

/// <summary>
/// Controller MVC enxuto: valida pelo ModelState, delega ao ITarefaService e escolhe a view.
/// Não acessa dados diretamente nem contém regra de negócio.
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
    public IActionResult Create() => View(new TarefaInputModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TarefaInputModel entrada, CancellationToken ct)
    {
        // Com erros, a mesma view volta com os dados digitados e as mensagens de cada campo.
        if (!ModelState.IsValid)
            return View(entrada);

        var criada = await servico.CriarAsync(entrada.ParaNovaTarefa(), ct);
        TempData["Mensagem"] = $"Tarefa {criada.Id} cadastrada.";
        return RedirectToAction(nameof(Details), new { id = criada.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var tarefa = await servico.ObterAsync(id, ct);
        if (tarefa is null)
            return TarefaNaoEncontrada(id);
        ViewData["Id"] = id;
        return View(TarefaInputModel.De(tarefa));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, TarefaInputModel entrada, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            ViewData["Id"] = id;
            return View(entrada);
        }

        var tarefa = await servico.ObterAsync(id, ct);
        if (tarefa is null)
            return TarefaNaoEncontrada(id);

        await servico.AtualizarAsync(entrada.AplicarEm(tarefa), ct);
        TempData["Mensagem"] = $"Tarefa {id} atualizada.";
        return RedirectToAction(nameof(Details), new { id });
    }

    private ViewResult TarefaNaoEncontrada(int id)
    {
        var view = View("NaoEncontrada", id);
        view.StatusCode = StatusCodes.Status404NotFound;
        return view;
    }
}
