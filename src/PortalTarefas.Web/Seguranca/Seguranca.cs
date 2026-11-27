namespace PortalTarefas.Web.Seguranca;

/// <summary>Roles (papéis) usados na autorização.</summary>
public static class Papeis
{
    public const string Usuario = "Usuario";
    public const string Administrador = "Administrador";
}

/// <summary>Tipos de claim próprios da aplicação.</summary>
public static class TiposClaim
{
    /// <summary>Equipe do usuário (ex.: "Plataforma", "Suporte").</summary>
    public const string Equipe = "equipe";

    /// <summary>Permissão pontual concedida ao usuário.</summary>
    public const string Permissao = "permissao";
}

/// <summary>Valores possíveis da claim "permissao".</summary>
public static class Permissoes
{
    public const string EditarOutrasEquipes = "tarefas:editar-outras-equipes";
}

/// <summary>
/// Políticas de autorização. Cada operação usa uma política com requisito diferente:
/// leitura privada exige só autenticação; criar e editar exigem um dos papéis;
/// editar tarefa de outra equipe exige a claim de permissão; excluir exige Administrador.
/// </summary>
public static class Politicas
{
    public const string LeituraPrivada = "LeituraPrivada";
    public const string CriarTarefa = "CriarTarefa";
    public const string EditarTarefa = "EditarTarefa";
    public const string EditarTarefaDaEquipe = "EditarTarefaDaEquipe";
    public const string Administrar = "Administrar";
}
