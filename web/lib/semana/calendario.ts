import type { Calendario, MetaDaSemana, Semana } from "@/lib/tipos";
import { mesDe, somarDias } from "./datas";

/** Marcações que já estão na tela e ainda vão chegar à Api: "meta|dia" e a quantidade. */
export type Marcas = Record<string, number>;

export const chaveDaMarca = (metaId: string, dia: string) => `${metaId}|${dia}`;

/** Quanto a pessoa fez de cada meta num dia, contando o que ainda está a caminho. */
export function quantidadeEm({ registros }: Calendario, marcas: Marcas, metaId: string, dia: string): number {
  return marcas[chaveDaMarca(metaId, dia)] ?? registros.find((r) => r.metaId === metaId && r.data === dia)?.quantidade ?? 0;
}

/** O total da semana veio da Api; aqui só entra a diferença do que a pessoa acabou de tocar. */
export function feitoNaSemana(calendario: Calendario, marcas: Marcas, semana: Semana, meta: MetaDaSemana): number {
  let feito = meta.feito;
  for (const [chave, quantidade] of Object.entries(marcas)) {
    const [metaId, dia] = chave.split("|");
    if (metaId === meta.id && dia >= semana.inicio && dia <= semana.fim) feito += quantidade - quantidadeEm(calendario, {}, metaId, dia);
  }
  return feito;
}

export interface Dia {
  iso: string;
  numero: number;
  foraDoMes: boolean;
  /** Dá para tocar: já chegou, e alguma meta corria nele. */
  livre: boolean;
  /** Quantas metas têm algo neste dia. */
  metas: number;
}

export function diasDaSemana(calendario: Calendario, marcas: Marcas, semana: Semana, mes: string): Dia[] {
  return Array.from({ length: 7 }, (_, i) => {
    const iso = somarDias(semana.inicio, i);
    const foraDoMes = mesDe(iso) !== mes;
    return {
      iso,
      numero: Number(iso.slice(8)),
      foraDoMes,
      livre: !foraDoMes && iso <= calendario.hoje && semana.metas.length > 0,
      metas: semana.metas.filter((m) => quantidadeEm(calendario, marcas, m.id, iso) > 0).length,
    };
  });
}

/** O dia que abre escolhido: hoje ou, em outro mês, o último em que dá para marcar. */
export function diaInicial(calendario: Calendario, mes: string): string | undefined {
  return calendario.semanas
    .flatMap((s) => diasDaSemana(calendario, {}, s, mes))
    .filter((d) => d.livre)
    .at(-1)?.iso;
}

/** Encaixa a resposta da Api no mês que está na tela. */
export function comSemana(calendario: Calendario, semana: Semana, metaId: string, data: string, quantidade: number): Calendario {
  const registros = calendario.registros.filter((r) => r.metaId !== metaId || r.data !== data);
  if (quantidade > 0) registros.push({ metaId, data, quantidade });
  return { ...calendario, registros, semanas: calendario.semanas.map((s) => (s.inicio === semana.inicio ? semana : s)) };
}
