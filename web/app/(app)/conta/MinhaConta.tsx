"use client";

import { useState } from "react";
import { Aviso } from "@/components/Aviso";
import { Botao, LinkDeTexto } from "@/components/Botao";
import { CampoDeSenha } from "@/components/CampoDeSenha";
import { Carregando } from "@/components/Carregando";
import { ErroAoCarregar } from "@/components/ErroAoCarregar";
import { Formulario } from "@/components/Formulario";
import { Titulo } from "@/components/Titulo";
import { api, sair, useApi } from "@/lib/api";
import { erroQueImpede } from "@/lib/erros";
import type { Usuario } from "@/lib/tipos";
import { useEnvio } from "@/lib/useEnvio";

export function MinhaConta() {
  const { data: eu, error, mutate } = useApi<Usuario>("me");
  const erro = erroQueImpede(error, eu);
  if (erro) return <ErroAoCarregar erro={erro} tentarDeNovo={() => mutate()} />;
  if (!eu) return <Carregando />;
  return (
    <div className="flex flex-col gap-7">
      <Titulo titulo="Minha conta" />
      <dl className="divide-y-2 border-y-2">
        <Linha rotulo="Nome">{eu.nome}</Linha>
        <Linha rotulo="E-mail">{eu.email}</Linha>
      </dl>
      <div className="flex flex-col gap-2">
        <Botao variant="outline" onClick={sair}>
          Sair
        </Botao>
        <LinkDeTexto href="/privacidade" className="self-center">
          Como cuidamos dos seus dados
        </LinkDeTexto>
      </div>
      <ExcluirConta />
    </div>
  );
}

function Linha({ rotulo, children }: { rotulo: string; children: React.ReactNode }) {
  return (
    <div className="flex items-baseline justify-between gap-4 py-3.5">
      <dt className="text-muted-foreground">{rotulo}</dt>
      <dd className="min-w-0 text-right font-semibold break-words">{children}</dd>
    </div>
  );
}

function ExcluirConta() {
  const [confirmando, setConfirmando] = useState(false);
  const [senha, setSenha] = useState("");
  const { carregando, erro, enviar, limparErro } = useEnvio();

  async function excluir(e: React.FormEvent) {
    e.preventDefault();
    const ok = await enviar(async () => {
      await api("me/delete", "POST", { senha });
      return true;
    });
    if (ok) await sair();
  }

  function desistir() {
    setConfirmando(false);
    setSenha("");
    limparErro();
  }

  return (
    <section className="flex flex-col gap-2 border-t-2 pt-5">
      <h2 className="text-[1.1875rem] leading-tight font-bold">Excluir conta</h2>
      <p>Apaga sua conta e tudo o que você registrou. Não dá para desfazer.</p>
      {confirmando ? (
        <Formulario erro={erro} onSubmit={excluir} className="mt-3 flex flex-col gap-4">
          {erro && !erro.campo("senha") && <Aviso tom="atencao">{erro.message}</Aviso>}
          <CampoDeSenha
            nome="senha"
            rotulo="Digite sua senha para confirmar"
            autoComplete="current-password"
            autoFocus
            value={senha}
            onChange={(e) => setSenha(e.target.value)}
            erro={erro?.campo("senha")}
          />
          <div className="flex flex-col gap-2.5 sm:flex-row-reverse sm:*:flex-1">
            <Botao type="submit" variant="destructive" carregando={carregando} disabled={senha.length === 0}>
              Excluir conta
            </Botao>
            <Botao variant="outline" disabled={carregando} onClick={desistir}>
              Manter conta
            </Botao>
          </div>
        </Formulario>
      ) : (
        <Botao variant="link" className="self-start px-0" onClick={() => setConfirmando(true)}>
          Quero excluir minha conta
        </Botao>
      )}
    </section>
  );
}
