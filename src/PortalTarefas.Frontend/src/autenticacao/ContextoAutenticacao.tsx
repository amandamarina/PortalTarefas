import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from "react";
import { api, executar, type ErroApi } from "../api/http";
import { PERMISSAO_EDITAR_OUTRAS_EQUIPES, type Sessao } from "../api/tipos";

/**
 * R6: estado da sessão na SPA. O cookie é HttpOnly: o JavaScript não lê nem guarda credencial ou token.
 * A SPA só conhece o que a API devolve em GET /api/auth/sessao (e-mail, equipe, papéis e permissões).
 */
export type EstadoSessao =
  | { fase: "verificando" }
  | { fase: "anonimo" }
  | { fase: "autenticado"; sessao: Sessao };

interface ValorAutenticacao {
  estado: EstadoSessao;
  entrar: (email: string, senha: string) => Promise<ErroApi | null>;
  sair: () => Promise<void>;
  /** Chamado quando a API responde 401 em uma operação (sessão expirada ou invalidada). */
  sessaoEncerrada: () => void;
  temPapel: (...papeis: string[]) => boolean;
  /** Espelho da política do servidor, usado só para exibir ou esconder ações. */
  podeEditar: (equipeDaTarefa: string) => boolean;
}

const Contexto = createContext<ValorAutenticacao | null>(null);

export function ProvedorAutenticacao({ children }: { children: ReactNode }) {
  const [estado, setEstado] = useState<EstadoSessao>({ fase: "verificando" });

  const carregarSessao = useCallback(async (signal: AbortSignal) => {
    const r = await executar((s) => api.obterSessao(s), signal);
    if (signal.aborted) return;
    // 401 (sem cookie ou cookie inválido) e falha de rede deixam a SPA no estado anônimo.
    setEstado(r.ok ? { fase: "autenticado", sessao: r.dados } : { fase: "anonimo" });
  }, []);

  // Restauração de sessão: ao abrir ou recarregar a página, pergunta à API se o cookie ainda vale.
  useEffect(() => {
    const controle = new AbortController();
    void carregarSessao(controle.signal);
    return () => controle.abort();
  }, [carregarSessao]);

  const entrar = useCallback(async (email: string, senha: string) => {
    const sinal = new AbortController().signal;
    const r = await executar((s) => api.entrar({ email, senha }, s), sinal);
    if (!r.ok) return r.erro;
    await carregarSessao(sinal);
    return null;
  }, [carregarSessao]);

  const sair = useCallback(async () => {
    await executar((s) => api.sair(s), new AbortController().signal);
    setEstado({ fase: "anonimo" });
  }, []);

  const valor = useMemo<ValorAutenticacao>(() => {
    const sessao = estado.fase === "autenticado" ? estado.sessao : null;
    const temPapel = (...papeis: string[]) => !!sessao && papeis.some((p) => sessao.papeis.includes(p));
    return {
      estado,
      entrar,
      sair,
      sessaoEncerrada: () => setEstado({ fase: "anonimo" }),
      temPapel,
      podeEditar: (equipe) =>
        !!sessao && (sessao.equipe === equipe || sessao.permissoes.includes(PERMISSAO_EDITAR_OUTRAS_EQUIPES)),
    };
  }, [estado, entrar, sair]);

  return <Contexto.Provider value={valor}>{children}</Contexto.Provider>;
}

export function useAutenticacao(): ValorAutenticacao {
  const valor = useContext(Contexto);
  if (!valor) throw new Error("useAutenticacao deve ser usado dentro de ProvedorAutenticacao.");
  return valor;
}
