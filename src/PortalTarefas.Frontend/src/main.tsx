import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { BrowserRouter, Link, Route, Routes } from "react-router";
import ListaTarefas from "./paginas/ListaTarefas";
import DetalhesTarefa from "./paginas/DetalhesTarefa";
import NovaTarefa from "./paginas/NovaTarefa";
import "./estilos.css";

function PaginaNaoEncontrada() {
  return <section><h1>Página não encontrada</h1><p><Link to="/">Voltar à lista</Link></p></section>;
}

createRoot(document.getElementById("raiz")!).render(
  <StrictMode>
    <BrowserRouter>
      <header className="topo">
        <Link to="/" className="marca">Portal de Tarefas</Link>
        <span className="sub">SPA React · API {import.meta.env.VITE_API_URL}</span>
      </header>
      <main className="conteudo">
        <Routes>
          <Route path="/" element={<ListaTarefas />} />
          <Route path="/tarefas/nova" element={<NovaTarefa />} />
          <Route path="/tarefas/:id" element={<DetalhesTarefa />} />
          <Route path="*" element={<PaginaNaoEncontrada />} />
        </Routes>
      </main>
    </BrowserRouter>
  </StrictMode>,
);
