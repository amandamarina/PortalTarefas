using System.ComponentModel.DataAnnotations;
using PortalTarefas.Web.Dominio;
using PortalTarefas.Web.ViewModels;

namespace PortalTarefas.Tests.Validacao;

/// <summary>Testes unitários da validação customizada que envolve Prioridade e Prazo.</summary>
public class PrazoCompativelComPrioridadeTests
{
    private static List<ValidationResult> Validar(TarefaInputModel modelo)
    {
        var resultados = new List<ValidationResult>();
        Validator.TryValidateObject(modelo, new ValidationContext(modelo), resultados, validateAllProperties: true);
        return resultados;
    }

    [Fact]
    public void Prioridade_alta_sem_prazo_e_invalida()
    {
        var erros = Validar(new TarefaInputModel { Titulo = "Corrigir falha", Prioridade = PrioridadeTarefa.Alta });
        Assert.Contains(erros, e => e.MemberNames.Contains(nameof(TarefaInputModel.Prazo)));
    }

    [Fact]
    public void Prioridade_alta_com_prazo_alem_do_limite_e_invalida()
    {
        var erros = Validar(new TarefaInputModel
        {
            Titulo = "Corrigir falha",
            Prioridade = PrioridadeTarefa.Alta,
            Prazo = DateTime.Today.AddDays(PrazoCompativelComPrioridadeAttribute.DiasMaximosPrioridadeAlta + 1)
        });
        Assert.Contains(erros, e => e.MemberNames.Contains(nameof(TarefaInputModel.Prazo)));
    }

    [Fact]
    public void Prioridade_alta_com_prazo_dentro_do_limite_e_valida()
    {
        var erros = Validar(new TarefaInputModel
        {
            Titulo = "Corrigir falha",
            Prioridade = PrioridadeTarefa.Alta,
            Prazo = DateTime.Today.AddDays(5)
        });
        Assert.Empty(erros);
    }

    [Fact]
    public void Prioridade_baixa_sem_prazo_e_valida()
    {
        var erros = Validar(new TarefaInputModel { Titulo = "Organizar notas", Prioridade = PrioridadeTarefa.Baixa });
        Assert.Empty(erros);
    }
}
