using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using PortalTarefas.Tests.Apoio;
using PortalTarefas.Web.Controllers;
using PortalTarefas.Web.Dominio;
using PortalTarefas.Web.ViewModels;

namespace PortalTarefas.Tests.Controllers;

/// <summary>Testes unitários do TarefasController com um serviço falso.</summary>
public class TarefasControllerTests
{
    private static TarefasController CriarController(ServicoTarefasFalso servico)
    {
        var http = new DefaultHttpContext();
        return new TarefasController(servico, TimeProvider.System)
        {
            ControllerContext = new ControllerContext { HttpContext = http },
            TempData = new TempDataDictionary(http, new ProvedorTempDataFalso())
        };
    }

    [Fact]
    public async Task Create_com_modelo_invalido_devolve_a_view_com_os_dados_e_nao_grava()
    {
        var servico = new ServicoTarefasFalso();
        var controller = CriarController(servico);
        var entrada = new TarefaInputModel { Titulo = "", Descricao = "texto já digitado" };
        controller.ModelState.AddModelError(nameof(TarefaInputModel.Titulo), "Informe o título da tarefa.");

        var resultado = await controller.Create(entrada, CancellationToken.None);

        var view = Assert.IsType<ViewResult>(resultado);
        Assert.Same(entrada, view.Model);
        Assert.Equal(0, servico.Criacoes);
    }

    [Fact]
    public async Task Create_com_modelo_valido_grava_e_redireciona_para_os_detalhes()
    {
        var servico = new ServicoTarefasFalso();
        var controller = CriarController(servico);

        var resultado = await controller.Create(new TarefaInputModel { Titulo = "Nova tarefa válida" }, CancellationToken.None);

        var redirecionamento = Assert.IsType<RedirectToActionResult>(resultado);
        Assert.Equal(nameof(TarefasController.Details), redirecionamento.ActionName);
        Assert.Equal(1, servico.Criacoes);
    }

    [Fact]
    public async Task Details_de_identificador_inexistente_devolve_404()
    {
        var controller = CriarController(new ServicoTarefasFalso());

        var resultado = await controller.Details(999, CancellationToken.None);

        var view = Assert.IsType<ViewResult>(resultado);
        Assert.Equal("NaoEncontrada", view.ViewName);
        Assert.Equal(StatusCodes.Status404NotFound, view.StatusCode);
    }

    [Fact]
    public async Task Details_de_identificador_existente_devolve_a_view_de_detalhes()
    {
        var servico = new ServicoTarefasFalso();
        servico.Tarefas.Add(new Tarefa { Id = 1, Titulo = "Existente", Situacao = SituacaoTarefa.Pendente });
        var controller = CriarController(servico);

        var resultado = await controller.Details(1, CancellationToken.None);

        var view = Assert.IsType<ViewResult>(resultado);
        Assert.IsType<TarefaDetalhesViewModel>(view.Model);
    }
}
