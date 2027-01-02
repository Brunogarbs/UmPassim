"use client";

import { useState } from "react";
import { Visto } from "./Campo";
import { CampoDeSenha } from "./CampoDeSenha";

/** Senha nova e a repetição. Quem envia só segue se `senhasConferem`, para ninguém se trancar por erro de digitação. */
interface SenhaNova {
  senha: string;
  repetida: string;
}

export const SENHA_VAZIA: SenhaNova = { senha: "", repetida: "" };

export const senhasConferem = ({ senha, repetida }: SenhaNova) => senha === repetida;

/** Só orienta enquanto a pessoa digita; quem decide é a Api (Password em UmPassim.Infra/DependencyInjection.cs). */
const REQUISITOS = [
  { texto: "8 caracteres", cumpre: (senha: string) => senha.length >= 8 },
  { texto: "letra minúscula", cumpre: (senha: string) => /[a-z]/.test(senha) },
  { texto: "número", cumpre: (senha: string) => /[0-9]/.test(senha) },
];

function Requisito({ texto, cumprido }: { texto: string; cumprido: boolean }) {
  return (
    <li className="flex items-center gap-1.5 text-base font-semibold">
      <span aria-hidden className={`flex size-5 items-center justify-center rounded-full border-2 transition-colors ${cumprido ? "assentar border-salvia bg-salvia text-sombra" : "border-input"}`}>
        {cumprido && <Visto className="size-3.5" />}
      </span>
      {texto}
      <span className="sr-only">{cumprido ? ": ok" : ": falta"}</span>
    </li>
  );
}

export function CamposDeSenha({
  rotulo,
  valor,
  aoMudar,
  erro,
  tentouEnviar,
}: {
  rotulo: string;
  valor: SenhaNova;
  aoMudar: (valor: SenhaNova) => void;
  erro?: string;
  tentouEnviar: boolean;
}) {
  // Só acusa depois de sair do campo ou tentar enviar, não a cada tecla.
  const [saiu, setSaiu] = useState(false);
  const diferentes = !senhasConferem(valor) && (tentouEnviar || (saiu && valor.repetida !== ""));

  return (
    <>
      <CampoDeSenha
        nome="senha"
        rotulo={rotulo}
        autoComplete="new-password"
        required
        value={valor.senha}
        onChange={(e) => aoMudar({ ...valor, senha: e.target.value })}
        erro={erro}
      />
      <ul aria-label="A senha precisa ter" className="-mt-3 flex flex-wrap gap-x-4 gap-y-1.5">
        {REQUISITOS.map(({ texto, cumpre }) => (
          <Requisito key={texto} texto={texto} cumprido={cumpre(valor.senha)} />
        ))}
      </ul>
      <CampoDeSenha
        nome="senhaRepetida"
        rotulo="Repita a senha"
        autoComplete="new-password"
        required
        value={valor.repetida}
        onChange={(e) => aoMudar({ ...valor, repetida: e.target.value })}
        onBlur={() => setSaiu(true)}
        erro={diferentes ? "As senhas ainda não estão iguais." : undefined}
      />
      {valor.repetida !== "" && senhasConferem(valor) && (
        <ul className="-mt-3 flex">
          <Requisito texto="senhas iguais" cumprido />
        </ul>
      )}
    </>
  );
}
