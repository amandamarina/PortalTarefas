// Tipos do contrato, gerados a partir do OpenAPI (cliente.ts). Nenhum tipo é redefinido à mão:
// quando o contrato muda, basta regenerar o cliente.
export type {
  PaginaTarefasDto as PaginaTarefas,
  TarefaResumoDto as TarefaResumo,
  TarefaDetalhesDto as TarefaDetalhes,
  CriarTarefaDto as NovaTarefa,
  SituacaoTarefa,
  PrioridadeTarefa,
} from "./cliente";

export const SITUACOES = ["Pendente", "EmAndamento", "Concluida"] as const;
export const PRIORIDADES = ["Baixa", "Media", "Alta"] as const;
export const CAMPOS_ORDENACAO = ["id", "titulo", "prazo", "criadaEm"] as const;

export const rotuloSituacao: Record<string, string> = { Pendente: "Pendente", EmAndamento: "Em andamento", Concluida: "Concluída" };
export const rotuloPrioridade: Record<string, string> = { Baixa: "Baixa", Media: "Média", Alta: "Alta" };
