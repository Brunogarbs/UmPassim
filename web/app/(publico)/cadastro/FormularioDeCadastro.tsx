"use client";

import Link from "next/link";
import { useRef, useState, type CSSProperties, type ReactNode } from "react";
import { flushSync } from "react-dom";
import { Aviso } from "@/components/Aviso";
import { Botao, LinkDeTexto } from "@/components/Botao";
import { Campo } from "@/components/Campo";
import { CamposDeSenha, SENHA_VAZIA, senhasConferem } from "@/components/CamposDeSenha";
import { Formulario } from "@/components/Formulario";
import { Email, Titulo } from "@/components/Titulo";
import { Trilha } from "@/components/Trilha";
import { api } from "@/lib/api";
import { caixaDeEmail } from "@/lib/caixaDeEmail";
import { ErroDaApi } from "@/lib/erros";
import { pareceEmail } from "@/lib/formato";
import { useEnvio } from "@/lib/useEnvio";
import { ReenviarConfirmacao } from "./ReenviarConfirmacao";

const NOME = 0;
const EMAIL = 1;
const SENHA = 2;
const FEITO = 3;

/** O cadastro em três perguntas, uma por vez. */
export function FormularioDeCadastro() {
  const [passo, setPasso] = useState(NOME);
  const [voltando, setVoltando] = useState(false);
  const [nome, setNome] = useState("");
  const [email, setEmail] = useState("");
  const [senha, setSenha] = useState(SENHA_VAZIA);
  const [falta, setFalta] = useState<string>();
  const [tentouEnviar, setTentouEnviar] = useState(false);
  const { carregando, erro, enviar, limparErro } = useEnvio();
  const pergunta = useRef<HTMLDivElement>(null);

  function irPara(novo: number) {
    // Síncrono para o foco cair ainda dentro do toque: no iPhone, só assim o teclado continua aberto.
    flushSync(() => {
      setVoltando(novo < passo);
      setPasso(novo);
      setFalta(undefined);
      limparErro();
    });
    pergunta.current?.querySelector<HTMLInputElement>("input:not([readonly])")?.focus({ preventScroll: true });
    window.scrollTo({ top: 0 });
  }

  async function criar() {
    setTentouEnviar(true);
    if (!senhasConferem(senha)) return;
    const ok = await enviar(async () => {
      // O fuso do aparelho define que dia é hoje para a pessoa; a Api confere se ele existe.
      const fuso = Intl.DateTimeFormat().resolvedOptions().timeZone;
      try {
        await api("auth/register", "POST", { nome, email, senha: senha.senha, fuso });
      } catch (e) {
        // Volta para a pergunta que precisa de ajuste; a mensagem aparece nela.
        if (e instanceof ErroDaApi && (e.campo("nome") || e.campo("email"))) {
          setVoltando(true);
          setPasso(e.campo("nome") ? NOME : EMAIL);
        }
        throw e;
      }
      return true;
    });
    if (!ok) return;
    setVoltando(false);
    setPasso(FEITO);
    setSenha(SENHA_VAZIA);
    setTentouEnviar(false);
  }

  function aoEnviar(e: React.FormEvent<HTMLFormElement>) {
    e.preventDefault();
    if (passo === NOME) {
      if (nome.trim()) irPara(EMAIL);
      else setFalta("Escreva seu nome ou apelido.");
    } else if (passo === EMAIL) {
      const campo = e.currentTarget.elements.namedItem("email") as HTMLInputElement;
      if (pareceEmail(email) && campo.validity.valid) irPara(SENHA);
      else setFalta("Confira o e-mail. Ele tem este jeito: ana@exemplo.com");
    } else void criar();
  }

  const primeiroNome = nome.trim().split(/\s+/)[0];
  const erroDoEmail = falta ?? erro?.campo("email");
  const erroGeral = erro && (Object.keys(erro.campos).length === 0 || erro.campo("geral")) ? (erro.campo("geral") ?? erro.message) : undefined;
  return (
    <div className="flex flex-col gap-6">
      {/* Fora do formulário para continuar a mesma até o último pulo. */}
      <Trilha posicao={passo} rotulo={passo === FEITO ? "Cadastro feito" : `Passo ${passo + 1} de ${FEITO}`} />
      {passo === FEITO ? (
        <EmailEnviado email={email} corrigir={() => irPara(EMAIL)} />
      ) : (
        <Formulario erro={erro} onSubmit={aoEnviar} className="flex flex-col gap-6">
          <Pergunta key={passo} ref={pergunta} voltando={voltando}>
            {passo === NOME && (
              <>
                <Titulo titulo="Como podemos te chamar?" />
                <Campo
                  nome="nome"
                  rotulo="Seu nome"
                  rotuloEscondido
                  placeholder="Seu nome"
                  autoComplete="name"
                  maxLength={100}
                  value={nome}
                  onChange={(e) => (setNome(e.target.value), setFalta(undefined), limparErro())}
                  enterKeyHint="next"
                  certo={nome.trim().length > 1}
                  erro={falta ?? erro?.campo("nome")}
                />
              </>
            )}
            {passo === EMAIL && (
              <>
                <Titulo titulo={<>Oi, {primeiroNome}! Qual é o seu <Email />?</>}>Vamos mandar uma mensagem para confirmar que é você.</Titulo>
                <Campo
                  nome="email"
                  rotulo="Seu e-mail"
                  rotuloEscondido
                  type="email"
                  placeholder="voce@exemplo.com"
                  autoComplete="email"
                  maxLength={256}
                  required
                  value={email}
                  onChange={(e) => (setEmail(e.target.value), setFalta(undefined), limparErro())}
                  enterKeyHint="next"
                  certo={pareceEmail(email)}
                  erro={erroDoEmail}
                />
                {erro?.campo("email") && <LinkDeTexto href="/entrar" className="-my-3 self-start">Já é meu, quero entrar</LinkDeTexto>}
              </>
            )}
            {passo === SENHA && (
              <>
                <Titulo titulo="Agora, crie uma senha" />
                {erroGeral && <Aviso tom="atencao">{erroGeral}</Aviso>}
                {/* Para o gerenciador de senhas guardar a senha junto do e-mail. */}
                <input type="email" name="email" autoComplete="username" value={email} readOnly tabIndex={-1} aria-hidden className="sr-only" />
                <CamposDeSenha rotulo="Senha" valor={senha} aoMudar={(nova) => (setSenha(nova), limparErro())} erro={erro?.campo("senha")} tentouEnviar={tentouEnviar} />
              </>
            )}
          </Pergunta>
          <div className="flex flex-col gap-3">
            <Botao type="submit" carregando={carregando}>
              {passo === SENHA ? "Criar conta" : "Continuar"}
            </Botao>
            {passo === NOME ? (
              <p className="text-center">
                Já tem conta?{" "}
                <LinkDeTexto href="/entrar" className="px-1">
                  Entrar
                </LinkDeTexto>
              </p>
            ) : (
              <Botao variant="link" size="sm" className="self-center" disabled={carregando} onClick={() => irPara(passo - 1)}>
                Voltar
              </Botao>
            )}
            {passo === SENHA && (
              <p className="text-center text-base text-muted-foreground">
                Ao criar a conta, você concorda com a nossa{" "}
                <Link href="/privacidade" className="font-semibold text-destaque underline underline-offset-4">
                  Privacidade
                </Link>
                .
              </p>
            )}
          </div>
        </Formulario>
      )}
    </div>
  );
}

function Pergunta({ voltando, ref, children }: { voltando: boolean; ref: React.Ref<HTMLDivElement>; children: ReactNode }) {
  return (
    <div ref={ref} className="pergunta flex flex-col gap-6" style={{ "--de": voltando ? "-40px" : "40px" } as CSSProperties}>
      {children}
    </div>
  );
}

function EmailEnviado({ email, corrigir }: { email: string; corrigir: () => void }) {
  const caixa = caixaDeEmail(email);
  return (
    <>
      <div role="status">
        <Titulo titulo={<>Falta só confirmar seu <Email /></>}>
          Enviamos uma mensagem para <strong className="font-semibold break-words">{email}</strong>. Toque no botão que está nela para entrar.
        </Titulo>
      </div>
      {caixa && (
        <Botao asChild>
          <a href={caixa.url} target="_blank" rel="noreferrer">
            Abrir o {caixa.nome}
          </a>
        </Botao>
      )}
      <ReenviarConfirmacao email={email} />
      <Botao variant="link" size="sm" className="self-center" onClick={corrigir}>
        Escrevi o e-mail errado
      </Botao>
    </>
  );
}
