// Camada única de acesso à API. Os componentes nunca chamam fetch diretamente: usam o cliente
// gerado pelo NSwag (cliente.ts) por meio de executar(), que devolve dados tipados ou um erro normalizado.
import { PortalTarefasClient } from "./cliente";

/** Cliente gerado, apontado para a URL definida em .env.development (VITE_API_URL). */
export const api = new PortalTarefasClient(import.meta.env.VITE_API_URL, {
  fetch: (url, init) => window.fetch(url, init),
});

/**
 * Três tipos de falha tratados separadamente:
 * - rede: a requisição não chegou à API (servidor parado, certificado não aceito, CORS bloqueado);
 * - problema: resposta de erro no formato Problem Details (RFC 9457), com título e erros por campo;
 * - status: resposta de erro sem Problem Details reconhecível (só o código HTTP).
 * "cancelado" indica resposta obsoleta, que a tela ignora.
 */
export type ErroApi =
  | { tipo: "rede"; titulo: string; detalhe?: string }
  | { tipo: "problema"; status: number; titulo: string; detalhe?: string; erros?: Record<string, string[]> }
  | { tipo: "status"; status: number; titulo: string }
  | { tipo: "cancelado"; titulo: string };

export type Resultado<T> = { ok: true; dados: T } | { ok: false; erro: ErroApi };

interface ProblemDetails {
  status: number;
  title?: string;
  detail?: string;
  errors?: Record<string, string[]>;
}

const ehProblemDetails = (v: unknown): v is ProblemDetails =>
  typeof v === "object" && v !== null && typeof (v as ProblemDetails).status === "number" &&
  ("title" in v || "type" in v);

/** Executa uma chamada do cliente gerado e converte qualquer falha em ErroApi. */
export async function executar<T>(chamada: (signal: AbortSignal) => Promise<T>, signal: AbortSignal): Promise<Resultado<T>> {
  try {
    await atrasoSimulado(signal);
    return { ok: true, dados: await chamada(signal) };
  } catch (e) {
    const erro = normalizar(e, signal);
    if (erro.tipo === "cancelado") console.info("[api] resposta obsoleta ignorada (requisição cancelada)");
    return { ok: false, erro };
  }
}

function normalizar(e: unknown, signal: AbortSignal): ErroApi {
  if (signal.aborted || (e instanceof DOMException && e.name === "AbortError"))
    return { tipo: "cancelado", titulo: "Requisição cancelada." };

  // fetch lança TypeError quando não há resposta HTTP (rede, TLS ou CORS).
  if (e instanceof TypeError)
    return {
      tipo: "rede",
      titulo: "Não foi possível conectar à API.",
      detalhe: "Verifique se o servidor está em execução e se o certificado de desenvolvimento foi aceito no navegador.",
    };

  // Resposta documentada no contrato: o cliente gerado lança o próprio Problem Details.
  if (ehProblemDetails(e))
    return { tipo: "problema", status: e.status, titulo: e.title ?? `Erro ${e.status}`, detalhe: e.detail, erros: e.errors };

  // Resposta não documentada: o cliente lança ApiException com o texto bruto; tenta ler Problem Details dele.
  const ex = e as { isApiException?: boolean; status?: number; response?: string };
  if (ex?.isApiException && typeof ex.status === "number") {
    try {
      const corpo: unknown = JSON.parse(ex.response ?? "");
      if (ehProblemDetails(corpo))
        return { tipo: "problema", status: ex.status, titulo: corpo.title ?? `Erro ${ex.status}`, detalhe: corpo.detail, erros: corpo.errors };
    } catch {
      /* corpo não é JSON */
    }
    return { tipo: "status", status: ex.status, titulo: `A API respondeu com o status ${ex.status}.` };
  }

  return { tipo: "rede", titulo: "Erro inesperado na comunicação com a API.", detalhe: String(e) };
}

/** Mensagens de um campo, sem diferenciar maiúsculas (a API usa "Titulo" e a tela usa "titulo"). */
export function errosDoCampo(erro: ErroApi | null, campo: string): string[] {
  if (erro?.tipo !== "problema" || !erro.erros) return [];
  const chave = Object.keys(erro.erros).find((k) => k.toLowerCase() === campo.toLowerCase());
  return chave ? erro.erros[chave] : [];
}

/**
 * Atraso artificial apenas em desenvolvimento, para observar o estado "carregando" e o cancelamento.
 * Valor em ms vindo de ?atraso= na URL da página ou de VITE_ATRASO_MS.
 */
function atrasoSimulado(signal: AbortSignal): Promise<void> {
  if (!import.meta.env.DEV) return Promise.resolve();
  const ms = Number(new URLSearchParams(window.location.search).get("atraso") ?? import.meta.env.VITE_ATRASO_MS ?? 0);
  if (!ms) return Promise.resolve();
  return new Promise((resolve, reject) => {
    const t = window.setTimeout(resolve, ms);
    signal.addEventListener("abort", () => {
      window.clearTimeout(t);
      reject(new DOMException("Cancelada", "AbortError"));
    }, { once: true });
  });
}
