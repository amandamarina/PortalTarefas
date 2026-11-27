import { useCallback, type FormEvent } from "react";
import { Link, useSearchParams } from "react-router";
import { api, executar } from "../api/http";
import {
  CAMPOS_ORDENACAO, PRIORIDADES, SITUACOES, rotuloPrioridade, rotuloSituacao,
  type PaginaTarefas, type PrioridadeTarefa, type SituacaoTarefa,
} from "../api/tipos";
import { useRequisicao } from "../hooks/useRequisicao";
import { Carregando, Inicial, MensagemErro, Vazio } from "../componentes/Avisos";

const numero = (v: string | null) => (v === null || v === "" ? undefined : Number(v));
const texto = (v: string | null) => (v === null || v === "" ? undefined : v);

/**
 * Lista paginada. Filtros, ordenação e página ficam na URL (useSearchParams): a página pode ser
 * aberta diretamente por um link, e voltar/avançar no navegador restaura a consulta.
 * Os valores da URL são enviados como estão; a validação é da API (ex.: tamanho=51 → 400).
 */
export default function ListaTarefas() {
  const [params, setParams] = useSearchParams();
  const manual = params.get("carregar") === "manual"; // estado inicial observável: só carrega após o clique

  const consulta = {
    pagina: numero(params.get("pagina")),
    tamanho: numero(params.get("tamanho")),
    ordenarPor: texto(params.get("ordenarPor")),
    direcao: texto(params.get("direcao")),
    situacao: texto(params.get("situacao")) as SituacaoTarefa | undefined,
    prioridade: texto(params.get("prioridade")) as PrioridadeTarefa | undefined,
    busca: texto(params.get("busca")),
  };
  const chave = params.toString();

  const carregar = useCallback(
    (signal: AbortSignal) =>
      executar((s) => api.listarTarefas(consulta.pagina, consulta.tamanho, consulta.ordenarPor, consulta.direcao,
        consulta.situacao, consulta.prioridade, consulta.busca, s), signal),
    // eslint-disable-next-line react-hooks/exhaustive-deps
    [chave],
  );
  const { estado, tentarNovamente } = useRequisicao<PaginaTarefas>(
    manual ? null : carregar, [chave, manual], (p) => p.itens.length === 0);

  // Atualiza a URL preservando parâmetros de diagnóstico (ex.: atraso).
  const atualizar = (mudancas: Record<string, string | undefined>) => {
    const novos = new URLSearchParams(params);
    for (const [k, v] of Object.entries(mudancas)) (v ? novos.set(k, v) : novos.delete(k));
    setParams(novos);
  };

  const aplicarFiltros = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    const f = new FormData(e.currentTarget);
    const valor = (k: string) => (f.get(k) as string) || undefined;
    atualizar({
      situacao: valor("situacao"), prioridade: valor("prioridade"), busca: valor("busca"),
      ordenarPor: valor("ordenarPor"), direcao: valor("direcao"), tamanho: valor("tamanho"), pagina: undefined,
    });
  };

  return (
    <section>
      <div className="cabecalho">
        <h1>Tarefas</h1>
        <Link className="botao" to="/tarefas/nova">Nova tarefa</Link>
      </div>

      <form className="filtros" onSubmit={aplicarFiltros} key={chave} aria-label="Filtros da lista">
        <label>Situação
          <select name="situacao" defaultValue={consulta.situacao ?? ""}>
            <option value="">Todas</option>
            {SITUACOES.map((s) => <option key={s} value={s}>{rotuloSituacao[s]}</option>)}
          </select>
        </label>
        <label>Prioridade
          <select name="prioridade" defaultValue={consulta.prioridade ?? ""}>
            <option value="">Todas</option>
            {PRIORIDADES.map((p) => <option key={p} value={p}>{rotuloPrioridade[p]}</option>)}
          </select>
        </label>
        <label>Busca no título
          <input name="busca" defaultValue={consulta.busca ?? ""} />
        </label>
        <label>Ordenar por
          <select name="ordenarPor" defaultValue={consulta.ordenarPor ?? "id"}>
            {CAMPOS_ORDENACAO.map((c) => <option key={c} value={c}>{c}</option>)}
          </select>
        </label>
        <label>Direção
          <select name="direcao" defaultValue={consulta.direcao ?? "asc"}>
            <option value="asc">asc</option>
            <option value="desc">desc</option>
          </select>
        </label>
        <label>Itens por página
          <select name="tamanho" defaultValue={String(consulta.tamanho ?? 10)}>
            {[5, 10, 20, 50].map((n) => <option key={n} value={n}>{n}</option>)}
          </select>
        </label>
        <button type="submit">Aplicar</button>
      </form>

      {estado.fase === "inicial" && (
        <Inicial texto="Nenhuma consulta feita ainda." rotulo="Carregar tarefas" acao={() => atualizar({ carregar: undefined })} />
      )}
      {estado.fase === "carregando" && <Carregando texto="Carregando tarefas…" />}
      {estado.fase === "vazio" && <Vazio texto="Nenhuma tarefa encontrada para estes filtros." />}
      {estado.fase === "erro" && <MensagemErro erro={estado.erro} tentarNovamente={tentarNovamente} />}
      {estado.fase === "sucesso" && (
        <>
          <table>
            <caption>{estado.dados.totalItens} tarefa(s) encontrada(s)</caption>
            <thead>
              <tr><th>Id</th><th>Título</th><th>Situação</th><th>Prioridade</th><th>Prazo</th></tr>
            </thead>
            <tbody>
              {estado.dados.itens.map((t) => (
                <tr key={t.id} className={t.vencida ? "vencida" : undefined}>
                  <td>{t.id}</td>
                  <td><Link to={`/tarefas/${t.id}`}>{t.titulo}</Link></td>
                  <td>{rotuloSituacao[t.situacao]}</td>
                  <td>{rotuloPrioridade[t.prioridade]}</td>
                  <td>{t.prazo ?? "—"}{t.vencida && <span className="selo">vencida</span>}</td>
                </tr>
              ))}
            </tbody>
          </table>
          <nav className="paginacao" aria-label="Paginação">
            <button type="button" disabled={estado.dados.pagina <= 1}
              onClick={() => atualizar({ pagina: String(estado.dados.pagina - 1) })}>Anterior</button>
            <span>Página {estado.dados.pagina} de {estado.dados.totalPaginas}</span>
            <button type="button" disabled={estado.dados.pagina >= estado.dados.totalPaginas}
              onClick={() => atualizar({ pagina: String(estado.dados.pagina + 1) })}>Próxima</button>
          </nav>
        </>
      )}
    </section>
  );
}
