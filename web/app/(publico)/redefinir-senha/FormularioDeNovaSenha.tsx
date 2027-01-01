"use client";

import Link from "next/link";
import { useRouter, useSearchParams } from "next/navigation";
import { useState } from "react";
import { Aviso } from "@/components/Aviso";
import { Botao, LinkBotao } from "@/components/Botao";
import { CamposDeSenha, SENHA_VAZIA, senhasConferem } from "@/components/CamposDeSenha";
import { Formulario } from "@/components/Formulario";
import { Titulo } from "@/components/Titulo";
import { api } from "@/lib/api";
import { useEnvio } from "@/lib/useEnvio";

export function FormularioDeNovaSenha() {
  const router = useRouter();
  const parametros = useSearchParams();
  const usuarioId = parametros.get("usuarioId");
  const token = parametros.get("token");
  const [senha, setSenha] = useState(SENHA_VAZIA);
  const [tentouEnviar, setTentouEnviar] = useState(false);
  const { carregando, erro, enviar, limparErro } = useEnvio();

  if (!usuarioId || !token)
    return (
      <div className="flex flex-col gap-6">
        <Titulo titulo="Link incompleto">Peça um novo para criar sua senha.</Titulo>
        <LinkBotao href="/esqueci-senha">Pedir novo link</LinkBotao>
      </div>
    );

  async function aoEnviar(e: React.FormEvent) {
    e.preventDefault();
    setTentouEnviar(true);
    if (!senhasConferem(senha)) return;
    const ok = await enviar(async () => {
      await api("auth/reset-password", "POST", { usuarioId, token, novaSenha: senha.senha });
      return true;
    });
    if (ok) router.replace("/entrar?redefinida=1");
  }

  const erroDoCampo = erro?.campo("novaSenha") ?? erro?.campo("senha");
  return (
    <Formulario erro={erro} onSubmit={aoEnviar} className="flex flex-col gap-6">
      <Titulo titulo="Criar nova senha" />
      {erro && !erroDoCampo && (
        <Aviso tom="atencao">
          {erro.message}{" "}
          {erro.codigo === "token_invalido" && (
            <Link href="/esqueci-senha" className="inline-flex min-h-11 items-center font-semibold underline underline-offset-4">
              Pedir novo link
            </Link>
          )}
        </Aviso>
      )}
      <CamposDeSenha rotulo="Nova senha" valor={senha} aoMudar={(nova) => (setSenha(nova), limparErro())} erro={erroDoCampo} tentouEnviar={tentouEnviar} />
      <Botao type="submit" carregando={carregando}>
        Salvar nova senha
      </Botao>
    </Formulario>
  );
}
