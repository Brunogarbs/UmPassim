"use client";

import { useState } from "react";
import { Aviso } from "@/components/Aviso";
import { Botao, LinkDeTexto } from "@/components/Botao";
import { Campo } from "@/components/Campo";
import { Formulario } from "@/components/Formulario";
import { Titulo } from "@/components/Titulo";
import { api } from "@/lib/api";
import { useEnvio } from "@/lib/useEnvio";

export function FormularioDeEsqueciSenha() {
  const [email, setEmail] = useState("");
  const [enviado, setEnviado] = useState(false);
  const { carregando, erro, enviar } = useEnvio();
  const erroDoEmail = erro?.campo("email");

  async function aoEnviar(e: React.FormEvent) {
    e.preventDefault();
    const ok = await enviar(async () => {
      await api("auth/forgot-password", "POST", { email });
      return true;
    });
    if (ok) setEnviado(true);
  }

  return (
    <Formulario erro={erro} onSubmit={aoEnviar} className="flex flex-col gap-6">
      {enviado ? (
        <Titulo titulo="Confira seu e-mail">Se houver uma conta com esse e-mail, enviamos um link para criar uma nova senha.</Titulo>
      ) : (
        <>
          <Titulo titulo="Esqueci a senha">Acontece. Informe seu e-mail e mandamos um link para criar uma nova.</Titulo>
          {erro && !erroDoEmail && <Aviso tom="atencao">{erro.message}</Aviso>}
          <Campo nome="email" rotulo="E-mail" type="email" autoComplete="email" required value={email} onChange={(e) => setEmail(e.target.value)} erro={erroDoEmail} />
          <Botao type="submit" carregando={carregando}>
            Enviar link
          </Botao>
        </>
      )}
      <LinkDeTexto href="/entrar" className="-my-2 self-center">
        Voltar para o login
      </LinkDeTexto>
    </Formulario>
  );
}
