import { useState, type FormEvent } from "react";
import { Navigate, useLocation, useNavigate } from "react-router";
import type { ErroApi } from "../api/http";
import { useAutenticacao } from "../autenticacao/ContextoAutenticacao";
import { Carregando, MensagemErro } from "../componentes/Avisos";

/**
 * R6: login. A senha fica só no campo do formulário e no corpo do POST (HTTPS); não é guardada em estado
 * global, localStorage ou log. Depois do login, volta para a URL que o usuário tentou abrir.
 */
export default function Entrar() {
  const { estado, entrar } = useAutenticacao();
  const navegar = useNavigate();
  const local = useLocation();
  const destino = (local.state as { de?: string } | null)?.de ?? "/";
  const [enviando, setEnviando] = useState(false);
  const [erro, setErro] = useState<ErroApi | null>(null);

  if (estado.fase === "autenticado") return <Navigate to={destino} replace />;

  const enviar = async (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    const formulario = e.currentTarget;
    const f = new FormData(formulario);
    setEnviando(true);
    setErro(null);
    const falha = await entrar(String(f.get("email") ?? ""), String(f.get("senha") ?? ""));
    setEnviando(false);
    if (falha) {
      (formulario.elements.namedItem("senha") as HTMLInputElement).value = ""; // não mantém a senha na tela
      setErro(falha);
    } else {
      navegar(destino, { replace: true });
    }
  };

  return (
    <section>
      <h1>Entrar</h1>
      {destino !== "/" && <p className="aviso">Entre para continuar em <code>{destino}</code>.</p>}
      {erro && <MensagemErro erro={erro} />}
      <form className="formulario" onSubmit={enviar} noValidate>
        <label>E-mail
          <input name="email" type="email" autoComplete="username" required />
        </label>
        <label>Senha
          <input name="senha" type="password" autoComplete="current-password" required />
        </label>
        <button type="submit" disabled={enviando}>Entrar</button>
        {enviando && <Carregando texto="Verificando…" />}
      </form>
    </section>
  );
}
