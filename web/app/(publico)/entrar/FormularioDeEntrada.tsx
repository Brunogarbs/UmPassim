"use client";

import { useSearchParams } from "next/navigation";
import { useState } from "react";
import { Aviso } from "@/components/Aviso";
import { Botao, LinkDeTexto } from "@/components/Botao";
import { Campo } from "@/components/Campo";
import { CampoDeSenha } from "@/components/CampoDeSenha";
import { Formulario } from "@/components/Formulario";
import { Titulo } from "@/components/Titulo";
import { api, entrar } from "@/lib/api";
import { destinoSeguro } from "@/lib/destino";
import { useEnvio } from "@/lib/useEnvio";

export function FormularioDeEntrada() {
  const parametros = useSearchParams();
  const [email, setEmail] = useState("");
  const [senha, setSenha] = useState("");
  const { carregando, erro, mensagem, setMensagem, enviar } = useEnvio();

  async function aoEnviar(e: React.FormEvent) {
    e.preventDefault();
    const ok = await enviar(async () => {
      await entrar(email, senha);
      return true;
    });
    // Navegação completa: o proxy passa a ver o cookie da sessão.
    if (ok) window.location.assign(destinoSeguro(parametros.get("voltar")));
  }

  async function reenviarConfirmacao() {
    const ok = await enviar(async () => {
      await api("auth/resend-confirmation", "POST", { email });
      return true;
    });
    if (ok) setMensagem("Se o e-mail estiver cadastrado, enviamos um novo link de confirmação.");
  }

  return (
    <Formulario erro={erro} onSubmit={aoEnviar} className="flex flex-col gap-5">
      <Titulo titulo="Que bom te ver de novo">Entre para continuar de onde parou.</Titulo>
      {!erro && parametros.get("confirmado") && <Aviso>E-mail confirmado! Agora é só entrar.</Aviso>}
      {!erro && parametros.get("redefinida") && <Aviso>Senha alterada. Entre com a nova senha.</Aviso>}
      {erro && Object.keys(erro.campos).length === 0 && (
        <Aviso tom="atencao">
          {erro.message}
          {erro.codigo === "email_nao_confirmado" && (
            <button type="button" onClick={reenviarConfirmacao} className="block min-h-11 text-left font-semibold underline underline-offset-4">
              Reenviar e-mail de confirmação
            </button>
          )}
        </Aviso>
      )}
      {mensagem && <Aviso>{mensagem}</Aviso>}
      <Campo nome="email" rotulo="E-mail" type="email" autoComplete="username" enterKeyHint="next" required value={email} onChange={(e) => setEmail(e.target.value)} erro={erro?.campo("email")} />
      <CampoDeSenha nome="senha" rotulo="Senha" autoComplete="current-password" enterKeyHint="go" required value={senha} onChange={(e) => setSenha(e.target.value)} erro={erro?.campo("senha")} />
      <Botao type="submit" carregando={carregando}>
        Entrar
      </Botao>
      <div className="-my-2 flex justify-between">
        <LinkDeTexto href="/esqueci-senha">Esqueci a senha</LinkDeTexto>
        <LinkDeTexto href="/cadastro">Criar conta</LinkDeTexto>
      </div>
    </Formulario>
  );
}
