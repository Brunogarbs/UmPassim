"use client";

import { useEffect, useState } from "react";
import { Aviso } from "@/components/Aviso";
import { Botao, LinkBotao, LinkDeTexto } from "@/components/Botao";
import { Carregando } from "@/components/Carregando";
import { BotaoRedondo, MaisOuMenos } from "@/components/metas/Pecas";
import { useApi } from "@/lib/api";
import { mensagemDe } from "@/lib/erros";
import { diaEMes, nomeDaUnidade, quantidade } from "@/lib/formato";
import { diaInicial, diasDaSemana, feitoNaSemana, quantidadeEm, type Dia, type Marcas } from "@/lib/semana/calendario";
import { diaDaSemana, mesDe, nomeDoMes, outroMes } from "@/lib/semana/datas";
import { PULOS } from "@/lib/semana/textos";
import { useMarcacoes } from "@/lib/semana/useMarcacoes";
import type { Calendario as DadosDoMes, MetaDaSemana, Semana } from "@/lib/tipos";
import { cn } from "@/lib/utils";
import { MiniPulo } from "./MiniPulo";

const rotaDo = (mes: string) => `calendar/${Number(mes.slice(0, 4))}/${Number(mes.slice(5))}`;

/** O mês da pessoa: cada dia escurece com o que ela fez, e cada semana mostra seu pulo. */
export function Calendario({ hoje, primeiroDia }: { hoje: string; primeiroDia: string }) {
  const [mes, setMes] = useState(mesDe(hoje));
  const [escolhido, setEscolhido] = useState<string>();
  const rota = rotaDo(mes);
  const { data, error, mutate } = useApi<DadosDoMes>(rota);
  const { marcas, falha, marcar, esquecerFalha } = useMarcacoes(rota);

  // O Next guarda a tela escondida ao sair dela: quem volta encontra o dia de hoje.
  useEffect(
    () => () => {
      setMes(mesDe(hoje));
      setEscolhido(undefined);
      esquecerFalha();
    },
    [hoje, esquecerFalha],
  );

  const dia = data && (escolhido && mesDe(escolhido) === mes ? escolhido : diaInicial(data, mes));
  const semana = dia ? data.semanas.find((s) => s.inicio <= dia && dia <= s.fim) : undefined;
  return (
    <section aria-label="Calendário" className="flex flex-col gap-5">
      <div className="flex items-center justify-between gap-3">
        <h2 className="text-[1.625rem] leading-tight font-extrabold first-letter:uppercase" aria-live="polite">
          {nomeDoMes(mes)}
          {mes.slice(0, 4) !== hoje.slice(0, 4) && ` de ${mes.slice(0, 4)}`}
        </h2>
        <div className="flex gap-2">
          <BotaoRedondo rotulo="Mês anterior" desligado={mes <= mesDe(primeiroDia)} onClick={() => setMes(outroMes(mes, -1))} d="M12 4L6 10L12 16" className="size-11" />
          <BotaoRedondo rotulo="Próximo mês" desligado={mes >= mesDe(primeiroDia > hoje ? primeiroDia : hoje)} onClick={() => setMes(outroMes(mes, 1))} d="M8 4L14 10L8 16" className="size-11" />
        </div>
      </div>

      {data ? (
        <>
          <Dias dados={data} marcas={marcas} mes={mes} escolhido={dia} aoEscolher={setEscolhido} />
          {dia && semana && (
            <DiaAberto
              key={dia}
              dia={dia}
              ehHoje={dia === data.hoje}
              semana={semana}
              feitoNoDia={(m) => quantidadeEm(data, marcas, m.id, dia)}
              feitoNaSemana={(m) => feitoNaSemana(data, marcas, semana, m)}
              aoMarcar={(m, q) => marcar(m.id, dia, q)}
            />
          )}
          {falha && <Aviso tom="atencao">{falha} A última marca não foi guardada.</Aviso>}
          <ChamadaDoCheckIn dados={data} />
        </>
      ) : error ? (
        <Aviso tom="atencao">
          {mensagemDe(error)}{" "}
          <Botao variant="link" size="sm" onClick={() => void mutate()}>
            Tentar de novo
          </Botao>
        </Aviso>
      ) : (
        <Carregando linhas={4} />
      )}
    </section>
  );
}

const CORES = ["bg-white", "bg-salvia", "bg-[#8fb3a3]", "bg-mata text-white"];

function Dias({ dados, marcas, mes, escolhido, aoEscolher }: { dados: DadosDoMes; marcas: Marcas; mes: string; escolhido?: string; aoEscolher: (dia: string) => void }) {
  return (
    <div className="-mx-5 sm:mx-0">
      <div aria-hidden className="grid grid-cols-[repeat(7,1fr)_0.85fr] text-center text-[0.9375rem] text-muted-foreground">
        {["Seg", "Ter", "Qua", "Qui", "Sex", "Sáb", "Dom"].map((d) => (
          <span key={d}>{d}</span>
        ))}
      </div>
      {dados.semanas.map((semana) => (
        <div key={semana.inicio} className="grid grid-cols-[repeat(7,1fr)_0.85fr] items-center">
          {diasDaSemana(dados, marcas, semana, mes).map((d) => (d.foraDoMes ? <span key={d.iso} /> : <BotaoDoDia key={d.iso} dia={d} escolhido={d.iso === escolhido} aoEscolher={aoEscolher} />))}
          <span className="flex justify-center text-mata">
            <MiniPulo pulo={semana.pulo} />
            {semana.pulo && <span className="sr-only">{PULOS[semana.pulo]}</span>}
          </span>
        </div>
      ))}
      <p aria-hidden className="mt-2 flex items-center justify-end gap-1.5 px-5 text-[0.9375rem] text-muted-foreground sm:px-0">
        Menos
        {CORES.slice(1).map((cor) => (
          <span key={cor} className={cn("size-4 rounded-md", cor)} />
        ))}
        Mais metas
      </p>
    </div>
  );
}

function BotaoDoDia({ dia, escolhido, aoEscolher }: { dia: Dia; escolhido: boolean; aoEscolher: (dia: string) => void }) {
  const metas = `${dia.metas} ${dia.metas === 1 ? "meta" : "metas"}`;
  return (
    <button
      type="button"
      disabled={!dia.livre}
      aria-pressed={escolhido}
      aria-label={`${diaDaSemana(dia.iso)}, ${diaEMes(dia.iso)}${dia.livre ? `, ${metas}` : ""}`}
      onClick={() => aoEscolher(dia.iso)}
      className="group flex h-12 items-center justify-center p-[3px]"
    >
      {/* A chave refaz a animação quando o número de metas do dia muda. */}
      <span
        key={dia.metas}
        className={cn(
          "flex size-full max-w-13 items-center justify-center rounded-[0.8rem] border-[3px] font-semibold transition-[border-color,translate] duration-150 motion-reduce:transition-none",
          dia.livre ? cn(CORES[Math.min(3, dia.metas)], "group-active:translate-y-0.5") : "font-normal text-muted-foreground",
          dia.metas > 0 && "encher",
          escolhido ? "border-pessego" : "border-transparent",
        )}
      >
        {dia.numero}
      </span>
    </button>
  );
}

interface PropsDoDia {
  dia: string;
  ehHoje: boolean;
  semana: Semana;
  feitoNoDia: (meta: MetaDaSemana) => number;
  feitoNaSemana: (meta: MetaDaSemana) => number;
  aoMarcar: (meta: MetaDaSemana, quantidade: number) => void;
}

function DiaAberto({ dia, ehHoje, semana, feitoNoDia, feitoNaSemana, aoMarcar }: PropsDoDia) {
  const minima = semana.plano === "Minima";
  return (
    <div className="chegar">
      <h3 className="text-[1.3125rem] font-bold">
        {ehHoje && "Hoje, "}
        {ehHoje ? diaDaSemana(dia).toLowerCase() : diaDaSemana(dia)}, {diaEMes(dia)}
      </h3>
      {minima && <p>Semana mínima, como você combinou.</p>}
      <ul className="mt-1 divide-y-2 border-b-2">
        {semana.metas.map((meta) => {
          const hoje = feitoNoDia(meta);
          const total = feitoNaSemana(meta);
          return (
            <li key={meta.id} className="flex items-center justify-between gap-3 py-3.5">
              <div className="min-w-0">
                <p className="text-[1.1875rem] leading-tight font-bold break-words">{meta.titulo}</p>
                <p className="text-muted-foreground">
                  <span key={total} className="quicar">
                    {total}
                  </span>{" "}
                  de {quantidade(minima ? meta.minimo : meta.normal, meta.unidade)} na semana
                </p>
              </div>
              {meta.maximoPorDia === 1 ? (
                <Feito titulo={meta.titulo} feito={hoje > 0} aoMudar={(feito) => aoMarcar(meta, feito ? 1 : 0)} />
              ) : (
                <div className="flex shrink-0 items-center gap-1">
                  <MaisOuMenos
                    rotulo={meta.titulo}
                    valor={hoje}
                    minimo={0}
                    maximo={meta.maximoPorDia}
                    aoMudar={(q) => aoMarcar(meta, q)}
                    meio={
                      <p className="min-w-12 text-center leading-none" aria-live="polite">
                        <span key={hoje} className="quicar text-[1.375rem] font-extrabold">
                          {hoje}
                          {meta.unidade === "Hora" && "h"}
                        </span>
                        <span className="sr-only"> {nomeDaUnidade(hoje, meta.unidade)}</span>
                      </p>
                    }
                  />
                </div>
              )}
            </li>
          );
        })}
      </ul>
    </div>
  );
}

function Feito({ titulo, feito, aoMudar }: { titulo: string; feito: boolean; aoMudar: (feito: boolean) => void }) {
  return (
    <button
      type="button"
      aria-pressed={feito}
      aria-label={`${titulo}, ${feito ? "feito" : "marcar"}`}
      onClick={() => aoMudar(!feito)}
      className={cn(
        "flex min-h-12 min-w-28 shrink-0 items-center justify-center gap-2 rounded-full border-2 px-5 font-semibold transition-[background-color,border-color,color,scale] duration-150 active:scale-95 motion-reduce:transition-none",
        feito ? "border-mata bg-mata text-white" : "border-input bg-white",
      )}
    >
      {feito && <span aria-hidden className="assentar size-2.5 rounded-full bg-pessego" />}
      {feito ? "Feito" : "Marcar"}
    </button>
  );
}

function ChamadaDoCheckIn({ dados: { paraFechar, hoje, semanas } }: { dados: DadosDoMes }) {
  const ultima = paraFechar.at(-1);
  if (!ultima) return semanas.some((s) => s.metas.length && s.inicio <= hoje && hoje <= s.fim) ? <p className="text-muted-foreground">O check-in da semana abre no domingo.</p> : null;

  // No domingo dá para fechar duas; a anterior só aparece se ficou aberta.
  const anterior = paraFechar.length > 1 && !paraFechar[0].feito ? paraFechar[0] : undefined;
  const ehDaSemanaPassada = diaDaSemana(hoje) !== "Domingo";
  const nome = ehDaSemanaPassada ? "a semana passada" : "a semana";
  return (
    <div className="flex flex-col items-center gap-1">
      {ultima.feito ? (
        <LinkDeTexto href={`/check-in/${ultima.inicio}`}>Rever o check-in d{nome}{ultima.mes && " e do mês"}</LinkDeTexto>
      ) : (
        <LinkBotao href={`/check-in/${ultima.inicio}`} className="self-stretch">
          Fechar {nome}
          {ultima.mes && " e o mês"}
        </LinkBotao>
      )}
      {anterior && <LinkDeTexto href={`/check-in/${anterior.inicio}`}>Fechar a semana passada</LinkDeTexto>}
    </div>
  );
}
