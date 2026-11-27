import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { BrowserRouter, Link, Route, Routes } from "react-router";
import { PAPEL_ADMINISTRADOR, PAPEL_USUARIO } from "./api/tipos";
import { ProvedorAutenticacao, useAutenticacao } from "./autenticacao/ContextoAutenticacao";
import { RotaProtegida } from "./autenticacao/RotaProtegida";
import ListaTarefas from "./paginas/ListaTarefas";
import DetalhesTarefa from "./paginas/DetalhesTarefa";
import NovaTarefa from "./paginas/NovaTarefa";
import Entrar from "./paginas/Entrar";
import "./estilos.css";

function PaginaNaoEncontrada() {
  return <section><h1>Página não encontrada</h1><p><Link to="/">Voltar à lista</Link></p></section>;
}

/** Cabeçalho com o estado da sessão (R6). */
function Topo() {
  const { estado, sair } = useAutenticacao();
  return (
    <header className="topo">
      <Link to="/" className="marca">Portal de Tarefas</Link>
      <span className="sub">SPA React · API {import.meta.env.VITE_API_URL || "mesma origem"}</span>
      <span className="sessao">
        {estado.fase === "autenticado" ? (
          <>
            {estado.sessao.email} · {estado.sessao.equipe} · {estado.sessao.papeis.join(", ")}
            <button type="button" className="secundario" onClick={() => void sair()}>Sair</button>
          </>
        ) : estado.fase === "anonimo" ? (
          <Link to="/entrar">Entrar</Link>
        ) : null}
      </span>
    </header>
  );
}

// basename "/app": a SPA é servida pela API em https://localhost:5001/app (mesma origem do cookie).
createRoot(document.getElementById("raiz")!).render(
  <StrictMode>
    <BrowserRouter basename="/app">
      <ProvedorAutenticacao>
        <Topo />
        <main className="conteudo">
          <Routes>
            <Route path="/" element={<ListaTarefas />} />
            <Route path="/entrar" element={<Entrar />} />
            <Route path="/tarefas/nova" element={
              <RotaProtegida papeis={[PAPEL_USUARIO, PAPEL_ADMINISTRADOR]}><NovaTarefa /></RotaProtegida>
            } />
            <Route path="/tarefas/:id" element={<DetalhesTarefa />} />
            <Route path="*" element={<PaginaNaoEncontrada />} />
          </Routes>
        </main>
      </ProvedorAutenticacao>
    </BrowserRouter>
  </StrictMode>,
);
