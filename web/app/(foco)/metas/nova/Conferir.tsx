"use client";

import type { CSSProperties } from "react";
import { Aviso } from "@/components/Aviso";
import { Botao } from "@/components/Botao";
import { ErroAoCarregar } from "@/components/ErroAoCarregar";
import { PuloDeAltura } from "@/components/metas/Pecas";
import { Titulo } from "@/components/Titulo";
import type { ErroDaApi } from "@/lib/erros";
import { tempo } from "@/lib/formato";
import { nomeDoTipo } from "@/lib/metas/catalogo";
import { perguntaParaAjustar, type Pergunta, type Rascunho } from "@/lib/metas/rascunho";
import { premissasDoTempo, resumoDaMontagem } from "@/lib/metas/textos";
import { usePrevia } from "@/lib/metas/usePrevia";

interface Props {
  rascunho: Rascunho;
  primeiras: boolean;
  vagas: number;
  enviando: boolean;
  erro: ErroDaApi | null;
  aoAjustar: (indice: number, pergunta: Pergunta) => void;
  aoVoltar: () => void;
  aoConcluir: () => void;
}

export function Conferir({ rascunho: { metas, radar }, primeiras, vagas, enviando, erro, aoAjustar, aoVoltar, aoConcluir }: Props) {
  const { previas, erro: erroDaPrevia, tentarDeNovo } = usePrevia(metas);
  const incompleta = previas?.metas.findIndex((p) => p.pendencias.length > 0) ?? -1;
  // O rascunho pode ser de antes de a pessoa criar metas em outro aparelho.
  const demais = metas.length - vagas;

  function concluir() {
    if (previas && incompleta >= 0) aoAjustar(incompleta, perguntaParaAjustar(metas[incompleta], previas.metas[incompleta].pendencias[0].campo, false));
    else aoConcluir();
  }

  return (
    <div className="pergunta flex flex-1 flex-col gap-6" style={{ "--de": "40px" } as CSSProperties}>
      <Titulo titulo={metas.length === 0 ? "Guardar no Radar?" : previas && previas.minutosNormal === 0 ? "Seu plano está assim" : "Seu plano cabe na sua semana?"} />
      {erroDaPrevia && !previas && <ErroAoCarregar erro={erroDaPrevia} tentarDeNovo={() => void tentarDeNovo()} />}
      {previas && previas.minutosNormal > 0 && (
        <div className="flex flex-col gap-3">
          <div className="grid grid-cols-2 gap-4">
            <Semana nome="Semana cheia" minutos={previas.minutosNormal} altura={1} />
            <Semana nome="Semana mínima" minutos={previas.minutosMinimo} altura={Math.max(0.25, previas.minutosMinimo / previas.minutosNormal)} />
          </div>
          <p>{premissasDoTempo(previas.metas)} Se parecer muito, toque na meta e diminua. Começar menor também vale.</p>
        </div>
      )}
      <ul className="divide-y-2 border-y-2 empty:hidden">
        {metas.map((meta, i) => {
          const previa = previas?.metas[i];
          const pendencia = previa?.pendencias[0];
          return (
            <li key={meta.id}>
              <button
                type="button"
                onClick={() => aoAjustar(i, perguntaParaAjustar(meta, pendencia?.campo, previa?.faltaDizerAondeChegar ?? false))}
                className="flex w-full flex-col gap-0.5 py-4 text-left hover:bg-white/5"
              >
                <span className="text-base text-muted-foreground">{nomeDoTipo(meta.area, meta.sub)}</span>
                <span className="text-[1.3125rem] leading-tight font-bold break-words">{meta.titulo}</span>
                {previa && !pendencia && <span className="break-words">{resumoDaMontagem(meta, previa)}</span>}
                {previa && (pendencia || previa.faltaDizerAondeChegar) && (
                  <span className="mt-1.5 self-start rounded-full bg-pessego px-3 py-1 text-base font-semibold text-sombra">{pendencia ? "Falta uma resposta" : "Falta dizer aonde quer chegar"}</span>
                )}
              </button>
            </li>
          );
        })}
      </ul>
      {radar.length > 0 && (
        <p>
          <strong className="font-bold">No Radar:</strong> {radar.map((m) => m.titulo).join(", ")}.
        </p>
      )}
      <div className="mt-auto flex flex-col gap-3 pt-2">
        {demais > 0 ? (
          <Aviso tom="atencao">
            {vagas === 0 ? "Você já tem 5 metas em andamento." : `Só há lugar para mais ${vagas}.`} Volte à lista e tire {demais === 1 ? "uma" : demais}.
          </Aviso>
        ) : (
          erro && <Aviso tom="atencao">{erro.message}</Aviso>
        )}
        <Botao onClick={concluir} carregando={enviando} disabled={demais > 0 || (metas.length > 0 && !previas)}>
          {metas.length === 0 ? "Guardar no Radar" : primeiras ? "Começar meu ano" : "Criar metas"}
        </Botao>
        <Botao variant="link" size="sm" className="self-center" disabled={enviando} onClick={aoVoltar}>
          Voltar
        </Botao>
      </div>
    </div>
  );
}

function Semana({ nome, minutos, altura }: { nome: string; minutos: number; altura: number }) {
  return (
    <div>
      <PuloDeAltura altura={altura} className="text-salvia" />
      <p className="mt-2 text-[2rem] leading-none font-extrabold">{tempo(minutos)}</p>
      <p className="text-muted-foreground">{nome}</p>
    </div>
  );
}
