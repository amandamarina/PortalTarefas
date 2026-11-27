import { useEffect, useRef } from "react";
import type { ErroApi } from "../api/http";

// Extensão de acessibilidade: o carregamento é anunciado por uma região "status" (aria-live polite)
// e o erro por uma região "alert", que também recebe o foco para leitores de tela e teclado.

export function Carregando({ texto = "Carregando…" }: { texto?: string }) {
  return (
    <p className="aviso carregando" role="status" aria-live="polite">
      <span className="spinner" aria-hidden="true" /> {texto}
    </p>
  );
}

export function Vazio({ texto }: { texto: string }) {
  return <p className="aviso vazio" role="status">{texto}</p>;
}

export function Inicial({ texto, acao, rotulo }: { texto: string; acao: () => void; rotulo: string }) {
  return (
    <div className="aviso inicial">
      <p>{texto}</p>
      <button type="button" onClick={acao}>{rotulo}</button>
    </div>
  );
}

export function MensagemErro({ erro, tentarNovamente }: { erro: ErroApi; tentarNovamente?: () => void }) {
  const titulo = useRef<HTMLHeadingElement>(null);
  useEffect(() => titulo.current?.focus(), [erro]);

  const rotuloTipo =
    erro.tipo === "rede" ? "Falha de rede" :
    erro.tipo === "problema" ? `Problem Details · HTTP ${erro.status}` :
    erro.tipo === "status" ? `HTTP ${erro.status}` : "Cancelada";

  return (
    <div className="aviso erro" role="alert">
      <p className="etiqueta">{rotuloTipo}</p>
      <h2 ref={titulo} tabIndex={-1}>{erro.titulo}</h2>
      {"detalhe" in erro && erro.detalhe && <p>{erro.detalhe}</p>}
      {erro.tipo === "problema" && erro.erros && (
        <ul>
          {Object.entries(erro.erros).map(([campo, msgs]) => (
            <li key={campo}><strong>{campo}</strong>: {msgs.join(" ")}</li>
          ))}
        </ul>
      )}
      {tentarNovamente && <button type="button" onClick={tentarNovamente}>Tentar novamente</button>}
    </div>
  );
}
