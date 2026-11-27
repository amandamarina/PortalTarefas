import { useCallback } from "react";
import { Link, useParams } from "react-router";
import { api, executar } from "../api/http";
import { rotuloPrioridade, rotuloSituacao, type TarefaDetalhes } from "../api/tipos";
import { useRequisicao } from "../hooks/useRequisicao";
import { Carregando, MensagemErro } from "../componentes/Avisos";

/** Detalhes por identificador da URL (/tarefas/:id). O 404 da API chega como Problem Details. */
export default function DetalhesTarefa() {
  const { id } = useParams();
  const numero = Number(id);

  const carregar = useCallback(
    (signal: AbortSignal) => executar((s) => api.obterTarefa(numero, s), signal),
    [numero],
  );
  const { estado, tentarNovamente } = useRequisicao<TarefaDetalhes>(carregar, [numero]);

  return (
    <section>
      <p><Link to="/">← Voltar à lista</Link></p>
      {estado.fase === "carregando" && <Carregando texto="Carregando tarefa…" />}
      {estado.fase === "erro" && (
        <MensagemErro erro={estado.erro}
          tentarNovamente={estado.erro.tipo === "rede" ? tentarNovamente : undefined} />
      )}
      {estado.fase === "sucesso" && (
        <article className="detalhes">
          <h1>{estado.dados.titulo}</h1>
          <dl>
            <dt>Identificador</dt><dd>{estado.dados.id}</dd>
            <dt>Situação</dt><dd>{rotuloSituacao[estado.dados.situacao]}</dd>
            <dt>Prioridade</dt><dd>{rotuloPrioridade[estado.dados.prioridade]}</dd>
            <dt>Prazo</dt><dd>{estado.dados.prazo ?? "sem prazo"}</dd>
            <dt>Descrição</dt><dd>{estado.dados.descricao ?? "sem descrição"}</dd>
            <dt>Criada em</dt><dd>{new Date(estado.dados.criadaEm).toLocaleString("pt-BR")}</dd>
            <dt>Versão (concorrência)</dt><dd>{estado.dados.versao}</dd>
          </dl>
        </article>
      )}
    </section>
  );
}
