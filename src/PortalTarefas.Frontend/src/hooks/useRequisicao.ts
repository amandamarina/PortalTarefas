import { useEffect, useState } from "react";
import type { ErroApi, Resultado } from "../api/http";

/** Estados explícitos de uma requisição de leitura. */
export type EstadoRequisicao<T> =
  | { fase: "inicial" }
  | { fase: "carregando" }
  | { fase: "vazio" }
  | { fase: "sucesso"; dados: T }
  | { fase: "erro"; erro: ErroApi };

/**
 * Executa a leitura sempre que as dependências mudam. A requisição anterior é cancelada
 * (AbortController) e, se a resposta dela chegar mesmo assim, é ignorada: a tela nunca mostra dados obsoletos.
 * Com carregar = null a requisição não é feita e o estado fica "inicial".
 */
export function useRequisicao<T>(
  carregar: ((signal: AbortSignal) => Promise<Resultado<T>>) | null,
  dependencias: unknown[],
  estaVazio: (dados: T) => boolean = () => false,
) {
  const [estado, setEstado] = useState<EstadoRequisicao<T>>({ fase: "inicial" });
  const [tentativa, setTentativa] = useState(0);

  useEffect(() => {
    if (!carregar) {
      setEstado({ fase: "inicial" });
      return;
    }
    const controle = new AbortController();
    setEstado({ fase: "carregando" });
    carregar(controle.signal).then((r) => {
      if (controle.signal.aborted) return; // resposta obsoleta
      if (r.ok) setEstado(estaVazio(r.dados) ? { fase: "vazio" } : { fase: "sucesso", dados: r.dados });
      else if (r.erro.tipo !== "cancelado") setEstado({ fase: "erro", erro: r.erro });
    });
    return () => controle.abort();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [...dependencias, tentativa]);

  return { estado, tentarNovamente: () => setTentativa((n) => n + 1) };
}
