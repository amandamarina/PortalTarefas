using System.ComponentModel.DataAnnotations;
using PortalTarefas.Web.Dominio;

namespace PortalTarefas.Web.ViewModels;

/// <summary>
/// Validação customizada que envolve dois campos (Prioridade e Prazo):
/// tarefas de prioridade Alta exigem prazo, e esse prazo não pode passar de 30 dias a partir de hoje.
/// O erro é associado ao campo Prazo, para aparecer ao lado dele no formulário.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class PrazoCompativelComPrioridadeAttribute : ValidationAttribute
{
    public const int DiasMaximosPrioridadeAlta = 30;

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not TarefaInputModel modelo || modelo.Prioridade != PrioridadeTarefa.Alta)
            return ValidationResult.Success;

        if (modelo.Prazo is null)
            return new ValidationResult("Tarefas de prioridade Alta exigem um prazo.", [nameof(TarefaInputModel.Prazo)]);

        var limite = DateTime.Today.AddDays(DiasMaximosPrioridadeAlta);
        if (modelo.Prazo.Value.Date > limite)
            return new ValidationResult(
                $"Tarefas de prioridade Alta devem ter prazo de até {DiasMaximosPrioridadeAlta} dias (até {limite:dd/MM/yyyy}).",
                [nameof(TarefaInputModel.Prazo)]);

        return ValidationResult.Success;
    }
}
