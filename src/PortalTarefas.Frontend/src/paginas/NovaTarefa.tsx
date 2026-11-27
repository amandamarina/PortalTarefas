import { useState, type FormEvent } from "react";
import { Link, useNavigate } from "react-router";
import { api, errosDoCampo, executar, type ErroApi } from "../api/http";
import { PRIORIDADES, rotuloPrioridade, type NovaTarefa as DadosNovaTarefa, type PrioridadeTarefa } from "../api/tipos";
import { Carregando, MensagemErro } from "../componentes/Avisos";

/**
 * Cadastro. A validação é a da API: os erros do Problem Details (400) aparecem ao lado de cada campo
 * e os valores digitados são mantidos. Em caso de sucesso (201), abre os detalhes da tarefa criada.
 */
export default function NovaTarefa() {
  const navegar = useNavigate();
  const [enviando, setEnviando] = useState(false);
  const [erro, setErro] = useState<ErroApi | null>(null);

  const enviar = async (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    const f = new FormData(e.currentTarget);
    const dados: DadosNovaTarefa = {
      titulo: String(f.get("titulo") ?? ""),
      descricao: (f.get("descricao") as string) || undefined,
      prioridade: f.get("prioridade") as PrioridadeTarefa,
      prazo: (f.get("prazo") as string) || undefined,
    };
    setEnviando(true);
    setErro(null);
    const r = await executar((s) => api.criarTarefa(dados, s), new AbortController().signal);
    setEnviando(false);
    if (r.ok) navegar(`/tarefas/${r.dados.id}`);
    else setErro(r.erro);
  };

  const campo = (nome: string) => {
    const msgs = errosDoCampo(erro, nome);
    return msgs.length > 0 ? <span className="erro-campo" id={`erro-${nome}`}>{msgs.join(" ")}</span> : null;
  };
  const invalido = (nome: string) => errosDoCampo(erro, nome).length > 0 || undefined;

  return (
    <section>
      <p><Link to="/">← Voltar à lista</Link></p>
      <h1>Nova tarefa</h1>
      {erro && <MensagemErro erro={erro} />}
      {/* noValidate: as regras ficam na API, que é a fonte da verdade do contrato. */}
      <form className="formulario" onSubmit={enviar} noValidate>
        <label>Título
          <input name="titulo" aria-invalid={invalido("titulo")} aria-describedby="erro-titulo" />
        </label>
        {campo("titulo")}
        <label>Descrição
          <textarea name="descricao" rows={3} aria-invalid={invalido("descricao")} aria-describedby="erro-descricao" />
        </label>
        {campo("descricao")}
        <label>Prioridade
          <select name="prioridade" defaultValue="Media">
            {PRIORIDADES.map((p) => <option key={p} value={p}>{rotuloPrioridade[p]}</option>)}
          </select>
        </label>
        <label>Prazo
          <input type="date" name="prazo" aria-invalid={invalido("prazo")} aria-describedby="erro-prazo" />
        </label>
        {campo("prazo")}
        <button type="submit" disabled={enviando}>Cadastrar</button>
        {enviando && <Carregando texto="Enviando…" />}
      </form>
    </section>
  );
}
