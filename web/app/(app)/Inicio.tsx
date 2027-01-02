"use client";

import Link from "next/link";
import { useSyncExternalStore } from "react";
import { LinkBotao, LinkDeTexto } from "@/components/Botao";
import { Carregando } from "@/components/Carregando";
import { ErroAoCarregar } from "@/components/ErroAoCarregar";
import { Pulo } from "@/components/Marca";
import { ResumoDoRitmo } from "@/components/ritmo/ResumoDoRitmo";
import { Calendario } from "@/components/semana/Calendario";
import { Titulo } from "@/components/Titulo";
import { useApi } from "@/lib/api";
import { erroQueImpede } from "@/lib/erros";
import { diaEMes } from "@/lib/formato";
import { nomeDoMes } from "@/lib/semana/datas";
import { nomeDoTipo } from "@/lib/metas/catalogo";
import { lerRascunho } from "@/lib/metas/guardado";
import { RASCUNHO_VAZIO } from "@/lib/metas/rascunho";
import { resumoDaMeta } from "@/lib/metas/textos";
import type { Calendario as DadosDoMes, Meta, Metas, Usuario } from "@/lib/tipos";

/** O rascunho não muda enquanto esta tela está aberta. */
const semAvisos = () => () => {};

export function Inicio() {
  const eu = useApi<Usuario>("me", { revalidateOnFocus: false });
  const metas = useApi<Metas>("goals");
  const erro = erroQueImpede(eu.error, eu.data) ?? erroQueImpede(metas.error, metas.data);
  if (erro) return <ErroAoCarregar erro={erro} tentarDeNovo={() => void Promise.all([eu.mutate(), metas.mutate()])} />;
  if (!eu.data || !metas.data) return <Carregando linhas={2} />;
  return <Conteudo eu={eu.data} situacao={metas.data} />;
}

function Conteudo({ eu, situacao }: { eu: Usuario; situacao: Metas }) {
  // Relido sempre que a tela volta a aparecer, e não só na primeira vez.
  const temRascunho = useSyncExternalStore(semAvisos, () => lerRascunho(eu.id) !== RASCUNHO_VAZIO, () => false);
  const ativas = situacao.metas.filter((m) => m.situacao === "Ativa");
  const radar = situacao.metas.filter((m) => m.situacao === "Radar");
  const oi = `Oi, ${eu.nome.split(" ")[0]}`;

  if (situacao.metas.length === 0)
    return (
      <div className="flex flex-col gap-7">
        <Titulo titulo={oi}>Vamos montar o seu {situacao.ciclo.titulo}?</Titulo>
        <section className="flex flex-col rounded-3xl bg-salvia p-6">
          <Pulo className="h-20 self-start text-mata" />
          <h2 className="mt-5 text-[1.5rem] leading-tight font-extrabold">{temRascunho ? "Seu plano ficou pela metade" : "Até cinco metas, uma semana por vez"}</h2>
          <p className="mt-1.5">{temRascunho ? "Suas respostas estão guardadas neste aparelho." : "Você conta o que quer, e cada meta vira uma ação que cabe na semana."}</p>
          <LinkBotao href="/metas/nova" className="mt-5">
            {temRascunho ? "Continuar de onde parei" : "Montar minhas metas"}
          </LinkBotao>
        </section>
      </div>
    );

  const primeiroDia = situacao.metas.filter((m) => m.plano?.unidade).map((m) => m.comecouEm!).sort()[0];
  const aindaVai = primeiroDia > situacao.hoje;
  return (
    <div className="flex flex-col gap-8">
      <Titulo titulo={oi}>{aindaVai ? `Sua primeira semana começa segunda, ${diaEMes(primeiroDia)}. Nesse dia, o calendário abre para você marcar.` : primeiroDia ? "O que você fez hoje?" : `Suas metas de ${situacao.ciclo.titulo}.`}</Titulo>
      {primeiroDia && <Calendario hoje={situacao.hoje} primeiroDia={primeiroDia} />}
      <DoMes hoje={situacao.hoje} sozinho={!primeiroDia} />
      {ativas.length > 0 && !aindaVai && <ResumoDoRitmo />}
      {ativas.length > 0 && (
        <section>
          <h2 className="text-[1.3125rem] font-bold">Suas metas</h2>
          <ul className="mt-1 divide-y-2 border-b-2">
            {ativas.map((meta) => (
              <ItemAtivo key={meta.id} meta={meta} />
            ))}
          </ul>
        </section>
      )}
      {radar.length > 0 && (
        <section className="rounded-3xl bg-salvia p-5">
          <h2 className="text-[1.3125rem] font-bold">No Radar</h2>
          <p>{situacao.vagas > 0 ? "Há vaga: toque em uma para trazer para agora." : "Guardadas para quando abrir uma vaga."}</p>
          <ul className="mt-2">
            {radar.map((meta) => (
              <li key={meta.id}>
                <Link href={`/metas/${meta.id}`} className="flex min-h-12 items-center gap-3 py-2 font-semibold hover:underline">
                  <span aria-hidden className="size-2.5 shrink-0 rounded-full border-2 border-mata" />
                  <span className="min-w-0 break-words">{meta.titulo}</span>
                </Link>
              </li>
            ))}
          </ul>
        </section>
      )}
      {temRascunho ? (
        <LinkBotao href="/metas/nova">Continuar de onde parei</LinkBotao>
      ) : (
        <LinkDeTexto href="/metas/nova" className="self-center">
          {situacao.vagas > 0 ? "Nova meta" : "Guardar outra no Radar"}
        </LinkDeTexto>
      )}
    </div>
  );
}

/** O que se informa uma vez por mês: o check-in de quem só tem metas mensais e o mês que passou sem valor. */
function DoMes({ hoje, sozinho }: { hoje: string; sozinho: boolean }) {
  const { data } = useApi<DadosDoMes>(`calendar/${Number(hoje.slice(0, 4))}/${Number(hoje.slice(5, 7))}`);
  const fechar = sozinho ? data?.paraFechar.at(-1) : undefined;
  const pendente = data?.mesesSemValor[0];
  if (!fechar && !pendente) return null;
  return (
    <div className="flex flex-col gap-3">
      {fechar && <LinkBotao href={`/check-in/${fechar.inicio}`}>{fechar.feito ? "Rever o check-in do mês" : "Fechar o mês"}</LinkBotao>}
      {pendente && (
        <Link href={`/metas/${pendente.metaId}`} className="flex items-center gap-3.5 rounded-3xl bg-salvia p-5 font-semibold hover:underline">
          <span aria-hidden className="size-3 shrink-0 rounded-full bg-pessego" />
          <span className="min-w-0 break-words">
            Quer contar quanto guardou em {nomeDoMes(pendente.fechamento)} para {pendente.titulo}?
          </span>
        </Link>
      )}
    </div>
  );
}

function ItemAtivo({ meta }: { meta: Meta }) {
  return (
    <li>
      <Link href={`/metas/${meta.id}`} className="group flex gap-3.5 py-4">
        <span aria-hidden className="mt-2 size-3 shrink-0 rounded-full bg-pessego transition-transform group-hover:-translate-y-1.5 motion-reduce:transition-none" />
        <span className="flex min-w-0 flex-col gap-0.5">
          <span className="text-base text-muted-foreground">{nomeDoTipo(meta.area, meta.subcategoria)}</span>
          <span className="text-[1.3125rem] leading-tight font-bold break-words">{meta.titulo}</span>
          <span className="break-words">{resumoDaMeta(meta)}</span>
          {meta.faltaDizerAondeChegar && <span className="mt-1 font-semibold">Falta dizer aonde quer chegar</span>}
        </span>
      </Link>
    </li>
  );
}
