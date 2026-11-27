import type { ReactNode } from "react";
import { Link, Navigate, useLocation } from "react-router";
import { Carregando } from "../componentes/Avisos";
import { useAutenticacao } from "./ContextoAutenticacao";

/**
 * R6: protege uma rota da SPA. Sem sessão, redireciona para /entrar guardando a URL pretendida
 * (caminho + query) em location.state, para voltar a ela depois do login.
 * Isto melhora a experiência; a proteção real continua na API, que responde 401/403.
 */
export function RotaProtegida({ children, papeis }: { children: ReactNode; papeis?: string[] }) {
  const { estado, temPapel } = useAutenticacao();
  const local = useLocation();

  if (estado.fase === "verificando") return <Carregando texto="Verificando sessão…" />;

  if (estado.fase === "anonimo")
    return <Navigate to="/entrar" replace state={{ de: local.pathname + local.search }} />;

  if (papeis && !temPapel(...papeis))
    return (
      <section className="aviso erro" role="alert">
        <p className="etiqueta">Sem permissão</p>
        <h2>Seu perfil não permite acessar esta página.</h2>
        <p><Link to="/">Voltar à lista</Link></p>
      </section>
    );

  return <>{children}</>;
}
