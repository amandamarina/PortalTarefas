using System.ComponentModel.DataAnnotations;

namespace PortalTarefas.Web.Api;

/// <summary>
/// Filtro de endpoint que valida as Data Annotations do argumento do tipo T antes do handler.
/// Se houver erros, devolve 400 com ValidationProblemDetails e o handler não é executado.
/// </summary>
public sealed class ValidacaoFiltro<T> : IEndpointFilter where T : class
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext contexto, EndpointFilterDelegate proximo)
    {
        var modelo = contexto.Arguments.OfType<T>().FirstOrDefault();
        if (modelo is null)
            return TypedResults.Problem(statusCode: StatusCodes.Status400BadRequest, title: "O corpo da requisição é obrigatório.");

        var resultados = new List<ValidationResult>();
        if (!Validator.TryValidateObject(modelo, new ValidationContext(modelo), resultados, validateAllProperties: true))
        {
            var erros = resultados
                .SelectMany(r => r.MemberNames.DefaultIfEmpty(string.Empty),
                            (r, campo) => (Campo: campo, Mensagem: r.ErrorMessage ?? "Valor inválido."))
                .GroupBy(e => e.Campo)
                .ToDictionary(g => g.Key, g => g.Select(e => e.Mensagem).ToArray());
            return TypedResults.ValidationProblem(erros, title: "Dados inválidos."); // R4: título em português
        }

        return await proximo(contexto);
    }
}
