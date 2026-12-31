"use client";

import Link from "next/link";
import { useState } from "react";
import { Aviso } from "@/components/Aviso";
import { Botao, LinkDeTexto } from "@/components/Botao";
import { Campo } from "@/components/Campo";
import { CamposDeSenha, SENHA_VAZIA, senhasConferem } from "@/components/CamposDeSenha";
import { Formulario } from "@/components/Formulario";
import { Titulo } from "@/components/Titulo";
import { api } from "@/lib/api";
import { useEnvio } from "@/lib/useEnvio";
import { ReenviarConfirmacao } from "./ReenviarConfirmacao";

export function FormularioDeCadastro() {
  const [dados, setDados] = useState({ nome: "", email: "" });
  const [senha, setSenha] = useState(SENHA_VAZIA);
  const [tentouEnviar, setTentouEnviar] = useState(false);
  const [cadastrado, setCadastrado] = useState(false);
  const { carregando, erro, enviar } = useEnvio();
  const mudar = (campo: keyof typeof dados) => (e: React.ChangeEvent<HTMLInputElement>) => setDados({ ...dados, [campo]: e.target.value });

  async function aoEnviar(e: React.FormEvent) {
    e.preventDefault();
    setTentouEnviar(true);
    if (!senhasConferem(senha)) return;
    const ok = await enviar(async () => {
      // O fuso do aparelho define que dia é hoje para a pessoa; a Api confere se ele existe.
      const fuso = Intl.DateTimeFormat().resolvedOptions().timeZone;
      await api("auth/register", "POST", { ...dados, senha: senha.senha, fuso });
      return true;
    });
    if (ok) setCadastrado(true);
  }

  if (cadastrado)
    return (
      <div className="flex flex-col gap-5">
        <Titulo titulo="Confira seu e-mail">
          Enviamos um link para <strong className="font-semibold break-words">{dados.email}</strong>. Abra o link e digite sua senha para entrar.
        </Titulo>
        <ReenviarConfirmacao email={dados.email} />
        <LinkDeTexto href="/entrar" className="self-center">
          Ir para o login
        </LinkDeTexto>
      </div>
    );

  return (
    <Formulario erro={erro} onSubmit={aoEnviar} className="flex flex-col gap-5">
      <Titulo titulo="Criar conta">É de graça e leva um minuto.</Titulo>
      {erro && (Object.keys(erro.campos).length === 0 || erro.campo("geral")) && <Aviso tom="atencao">{erro.campo("geral") ?? erro.message}</Aviso>}
      <Campo nome="nome" rotulo="Nome" autoComplete="name" required value={dados.nome} onChange={mudar("nome")} erro={erro?.campo("nome")} />
      <Campo nome="email" rotulo="E-mail" type="email" autoComplete="email" required value={dados.email} onChange={mudar("email")} erro={erro?.campo("email")} />
      <CamposDeSenha rotulo="Senha" valor={senha} aoMudar={setSenha} erro={erro?.campo("senha")} tentouEnviar={tentouEnviar} />
      <Botao type="submit" carregando={carregando}>
        Criar conta
      </Botao>
      <p className="text-base text-muted-foreground">
        Ao criar a conta, você concorda com o uso dos seus dados descrito em{" "}
        <Link href="/privacidade" className="font-semibold text-mata underline underline-offset-4">
          Privacidade
        </Link>
        .
      </p>
      <p className="-my-2 text-center">
        Já tem conta? <LinkDeTexto href="/entrar" className="px-1">Entrar</LinkDeTexto>
      </p>
    </Formulario>
  );
}
