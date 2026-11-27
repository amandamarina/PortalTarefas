import { useCallback, useState } from "react";
import { Link, useNavigate, useParams } from "react-router";
import { api, executar, type ErroApi } from "../api/http";
import {
  PAPEL_ADMINISTRADOR, rotuloPrioridade, rotuloSituacao, type EventoAuditoria, type TarefaDetalhes,
} from "../api/tipos";
import { useAutenticacao } from "../autenticacao/ContextoAutenticacao";
import { useRequisicao } from "../hooks/useRequisicao";
import { Carregando, MensagemErro, Vazio } from "../componentes/Avisos";

/**
 * Detalhes por identificador da URL (/tarefas/:id). O 404 da API chega como Problem Details.
 * R6: a auditoria (leitura privada) só é pedida com sessão; o botão Excluir só aparece para
 * Administrador. Esconder o botão é apenas experiência de uso: a API recusa a exclusão com 403.
 */
export default function DetalhesTarefa() {
  const { id } = useParams();
  const numero = Number(id);
  const navegar = useNavigate();
  const { estado: sessao, temPapel, podeEditar, sessaoEncerrada } = useAutenticacao();
  const autenticado = sessao.fase === "autenticado";
  const [erroAcao, setErroAcao] = useState<ErroApi | null>(null);

  const carregar = useCallback(
    (signal: AbortSignal) => executar((s) => api.obterTarefa(numero, s), signal),
    [numero],
  );
  const { estado, tentarNovamente } = useRequisicao<TarefaDetalhes>(carregar, [numero]);

  const carregarAuditoria = useCallback(
    (signal: AbortSignal) => executar((s) => api.listarAuditoriaTarefa(numero, s), signal),
    [numero],
  );
  const auditoria = useRequisicao<EventoAuditoria[]>(
    autenticado ? carregarAuditoria : null, [numero, autenticado], (lista) => lista.length === 0);

  const excluir = async () => {
    setErroAcao(null);
    const r = await executar((s) => api.excluirTarefa(numero, s), new AbortController().signal);
    if (r.ok) navegar("/", { replace: true });
    else {
      if (r.erro.tipo === "problema" && r.erro.status === 401) sessaoEncerrada();
      setErroAcao(r.erro);
    }
  };

  return (
    <section>
      <p><Link to="/">← Voltar à lista</Link></p>
      {estado.fase === "carregando" && <Carregando texto="Carregando tarefa…" />}
      {estado.fase === "erro" && (
        <MensagemErro erro={estado.erro}
          tentarNovamente={estado.erro.tipo === "rede" ? tentarNovamente : undefined} />
      )}
      {estado.fase === "sucesso" && (
        <>
          <article className="detalhes">
            <h1>{estado.dados.titulo}</h1>
            <dl>
              <dt>Identificador</dt><dd>{estado.dados.id}</dd>
              <dt>Equipe</dt><dd>{estado.dados.equipe}</dd>
              <dt>Situação</dt><dd>{rotuloSituacao[estado.dados.situacao]}</dd>
              <dt>Prioridade</dt><dd>{rotuloPrioridade[estado.dados.prioridade]}</dd>
              <dt>Prazo</dt><dd>{estado.dados.prazo ?? "sem prazo"}</dd>
              <dt>Descrição</dt><dd>{estado.dados.descricao ?? "sem descrição"}</dd>
              <dt>Criada em</dt><dd>{new Date(estado.dados.criadaEm).toLocaleString("pt-BR")}</dd>
              <dt>Versão (concorrência)</dt><dd>{estado.dados.versao}</dd>
              {autenticado && (
                <>
                  <dt>Você pode editar?</dt>
                  <dd>{podeEditar(estado.dados.equipe) ? "Sim" : "Não (tarefa de outra equipe)"}</dd>
                </>
              )}
            </dl>
          </article>

          {temPapel(PAPEL_ADMINISTRADOR) && (
            <p className="acoes">
              <button type="button" className="perigo" onClick={excluir}>Excluir tarefa</button>
            </p>
          )}
          {erroAcao && <MensagemErro erro={erroAcao} />}

          <h2>Auditoria</h2>
          {!autenticado && <p className="aviso">Entre para ver o histórico desta tarefa.</p>}
          {auditoria.estado.fase === "carregando" && <Carregando texto="Carregando auditoria…" />}
          {auditoria.estado.fase === "vazio" && <Vazio texto="Nenhum evento registrado." />}
          {auditoria.estado.fase === "erro" && <MensagemErro erro={auditoria.estado.erro} />}
          {auditoria.estado.fase === "sucesso" && (
            <ul className="auditoria">
              {auditoria.estado.dados.map((e) => (
                <li key={e.id}>
                  {new Date(e.ocorridoEm).toLocaleString("pt-BR")} · {e.acao}{e.detalhe ? ` · ${e.detalhe}` : ""}
                </li>
              ))}
            </ul>
          )}
        </>
      )}
    </section>
  );
}
