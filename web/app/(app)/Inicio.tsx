"use client";

import { Carregando } from "@/components/Carregando";
import { ErroAoCarregar } from "@/components/ErroAoCarregar";
import { Pulo } from "@/components/Marca";
import { Titulo } from "@/components/Titulo";
import { useApi } from "@/lib/api";
import { erroQueImpede } from "@/lib/erros";
import type { Usuario } from "@/lib/tipos";

export function Inicio() {
  const { data: eu, error, mutate } = useApi<Usuario>("me", { revalidateOnFocus: false });
  const erro = erroQueImpede(error, eu);
  if (erro) return <ErroAoCarregar erro={erro} tentarDeNovo={() => mutate()} />;
  if (!eu) return <Carregando linhas={1} />;
  return (
    <div className="flex flex-col gap-7">
      <Titulo titulo={`Oi, ${eu.nome.split(" ")[0]}`}>Sua conta está pronta.</Titulo>
      <section className="rounded-xl bg-salvia p-6">
        <Pulo className="h-20 text-mata" />
        <h2 className="mt-5 text-[1.1875rem] leading-tight font-bold">Suas metas vão morar aqui</h2>
        <p className="mt-1.5">Em breve você escolhe até cinco para o ano, e cada uma vira uma ação que cabe na semana.</p>
      </section>
    </div>
  );
}
