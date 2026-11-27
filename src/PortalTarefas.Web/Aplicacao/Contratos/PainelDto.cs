namespace PortalTarefas.Web.Aplicacao.Contratos;

/// <summary>Totais do painel. Os nomes coincidem com as colunas da consulta Dapper.</summary>
public sealed record PainelDto(int Total, int Pendentes, int EmAndamento, int Concluidas, int Vencidas);
