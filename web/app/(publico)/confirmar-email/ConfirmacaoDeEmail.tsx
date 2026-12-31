"use client";

import { useSearchParams } from "next/navigation";
import { useState } from "react";
import { Aviso } from "@/components/Aviso";
import { Botao, LinkBotao, LinkDeTexto } from "@/components/Botao";
import { CampoDeSenha } from "@/components/CampoDeSenha";
import { Formulario } from "@/components/Formulario";
import { Titulo } from "@/components/Titulo";
import { api, entrar } from "@/lib/api";
import { useEnvio } from "@/lib/useEnvio";

/** Pede a senha para só quem criou a conta poder ativá-la; com ela, já entra. */
export function ConfirmacaoDeEmail() {
  const parametros = useSearchParams();
  const usuarioId = parametros.get("usuarioId");
  const token = parametros.get("token");
  const [senha, setSenha] = useState("");
  const { carregando, erro, enviar } = useEnvio();

  if (!usuarioId || !token || erro?.codigo === "token_invalido")
    return (
      <div className="flex flex-col gap-5">
        <Titulo titulo="Este link não vale mais">
          {erro?.message ?? "O link de confirmação está incompleto."} Entre com seu e-mail e senha: se faltar confirmar, dá para pedir outro link lá.
        </Titulo>
        <LinkBotao href="/entrar">Ir para o login</LinkBotao>
      </div>
    );

  async function aoEnviar(e: React.FormEvent) {
    e.preventDefault();
    const seguir = await enviar(async () => {
      const { email } = await api<{ email: string }>("auth/confirm-email", "POST", { usuarioId, token, senha });
      // Confirmado: se a entrada falhar, é só entrar pelo login.
      return entrar(email, senha).then(
        () => "/",
        () => "/entrar?confirmado=1",
      );
    });
    // Navegação completa: o proxy passa a ver o cookie da sessão.
    if (seguir) window.location.assign(seguir);
  }

  const erroDaSenha = erro?.campo("senha");
  return (
    <Formulario erro={erro} onSubmit={aoEnviar} className="flex flex-col gap-5">
      <Titulo titulo="Confirmar e-mail">Para ativar a conta, digite a senha que você criou no cadastro.</Titulo>
      {erro && !erroDaSenha && <Aviso tom="atencao">{erro.message}</Aviso>}
      <CampoDeSenha nome="senha" rotulo="Senha" autoComplete="current-password" required value={senha} onChange={(e) => setSenha(e.target.value)} erro={erroDaSenha} />
      <Botao type="submit" carregando={carregando}>
        Confirmar e entrar
      </Botao>
      <LinkDeTexto href="/esqueci-senha" className="-my-2 self-center">
        Esqueci a senha
      </LinkDeTexto>
      <p className="text-base text-muted-foreground">Não foi você quem criou esta conta? Feche esta página: sem a senha, ela não é ativada.</p>
    </Formulario>
  );
}
