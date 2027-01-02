import { lerNumero } from "@/lib/formato";
import type { Area, Medida, Meta, ObjetivoNoEsporte, Subcategoria } from "@/lib/tipos";
import { novoId } from "@/lib/uuid";
import { TIPOS } from "./catalogo";

/** Uma meta em montagem. Números ficam como foram digitados. */
export interface MetaEmMontagem {
  id: string;
  area: Area;
  titulo: string;
  porque: string;
  sub: Subcategoria | null;
  prazo: string;
  chegada: string;
  esporte: string;
  objetivo: ObjetivoNoEsporte;
  normal: number;
  minimo: number;
  desejado: string;
  inicial: string;
  juros: string;
  percentual: 60 | 70;
  medidas: Partial<Record<Medida, { hoje: string; desejado: string }>>;
  total: string;
  /** A meta já correu antes: o tipo dela não muda, para o histórico continuar valendo. */
  tipoFixo?: boolean;
}

export interface MetaDoRadar {
  id: string;
  area: Area;
  titulo: string;
}

export type Pergunta = "tipo" | "valor" | "jaTem" | "juros" | "quais" | "medidas" | "esporte" | "objetivo" | "total" | "chegada" | "prazo" | "ritmo" | "parcela" | "porque";

export type Passo = { tela: "areas" | "lista" | "resumo" } | { tela: "meta"; indice: number; pergunta: Pergunta; editando: boolean };

export interface Rascunho {
  areas: Area[];
  metas: MetaEmMontagem[];
  radar: MetaDoRadar[];
  passo: Passo;
}

export const RASCUNHO_VAZIO: Rascunho = { areas: [], metas: [], radar: [], passo: { tela: "areas" } };

const RESPOSTAS_DO_TIPO = {
  chegada: "",
  esporte: "",
  objetivo: "Praticar" as const,
  normal: 3,
  minimo: 1,
  desejado: "",
  inicial: "",
  juros: "",
  percentual: 70 as const,
  medidas: {},
  total: "",
};

export function novaMeta(area: Area, titulo: string, prazo: string, id = novoId()): MetaEmMontagem {
  return { id, area, titulo, porque: "", sub: null, prazo, ...RESPOSTAS_DO_TIPO };
}

/** Uma meta que volta do Radar depois de já ter corrido: começa com as respostas que tinha. */
export function metaQueVolta(meta: Meta, prazo: string): MetaEmMontagem {
  const total = meta.indicadores.find((i) => i.medida === "Livros" || i.medida === "Aulas")?.valorDesejado;
  return {
    ...novaMeta(meta.area, meta.titulo, prazo, meta.id),
    porque: meta.porque ?? "",
    ...(meta.plano && {
      tipoFixo: true,
      sub: meta.subcategoria,
      chegada: meta.ondeQuerChegar ?? "",
      esporte: meta.esporte ?? "",
      objetivo: meta.objetivoNoEsporte ?? "Praticar",
      normal: meta.plano.ritmoNormal ?? 3,
      minimo: meta.plano.ritmoMinimo ?? 1,
      total: total ? String(total) : "",
    }),
  };
}

/** Outro tipo tem outras perguntas: as respostas antigas não servem. */
export function trocarTipo(meta: MetaEmMontagem, sub: Subcategoria): MetaEmMontagem {
  if (meta.sub === sub) return meta;
  return { ...meta, ...RESPOSTAS_DO_TIPO, sub, medidas: sub === "Peso" ? { Peso: { hoje: "", desejado: "" } } : {} };
}

export function trocarArea(meta: MetaEmMontagem, area: Area): MetaEmMontagem {
  return meta.area === area ? meta : { ...meta, ...RESPOSTAS_DO_TIPO, area, sub: null };
}

/** As perguntas de uma meta, na ordem da tela aprovada. */
export function perguntasDe({ area, sub, tipoFixo }: MetaEmMontagem): Pergunta[] {
  const temTipos = Object.values(TIPOS).some((t) => t.area === area);
  if (temTipos && !sub) return ["tipo"];
  return [...(temTipos && !tipoFixo ? (["tipo"] as const) : []), ...doTipo(sub), "porque"];
}

function doTipo(sub: Subcategoria | null): Pergunta[] {
  switch (sub) {
    case "JuntarDinheiro":
    case "Investir":
      return ["valor", "jaTem", "prazo", "parcela"];
    case "QuitarDivida":
      return ["valor", "juros", "prazo", "parcela"];
    case "Peso":
      return ["medidas", "prazo"];
    case "Medidas":
      return ["quais", "medidas", "prazo"];
    case "Treino":
      return ["prazo", "ritmo"];
    case "Esporte":
      return ["esporte", "objetivo", "prazo", "ritmo"];
    case "Leitura":
    case "Curso":
      return ["total", "prazo", "ritmo"];
    default:
      return ["chegada", "prazo", "ritmo"];
  }
}

/** A pergunta que resolve uma pendência apontada pela Api. */
export function perguntaDoCampo(campo: string): Pergunta {
  if (campo === "medidas") return "quais";
  if (campo.startsWith("medidas.")) return "medidas";
  const por: Record<string, Pergunta> = {
    subcategoria: "tipo",
    area: "tipo",
    valorDesejado: "valor",
    valorInicial: "jaTem",
    jurosAoMes: "juros",
    percentualApertado: "parcela",
    total: "total",
    prazo: "prazo",
    ritmoNormal: "ritmo",
    ritmoMinimo: "ritmo",
    ondeQuerChegar: "chegada",
    esporte: "esporte",
    porque: "porque",
  };
  return por[campo] ?? "tipo";
}

/** Por onde entrar quando a pessoa toca na meta do resumo: o que falta ou, se nada falta, o que pesa na semana. */
export function perguntaParaAjustar(meta: MetaEmMontagem, campoPendente: string | undefined, faltaChegada: boolean): Pergunta {
  const perguntas = perguntasDe(meta);
  const candidatas: Pergunta[] = [];
  if (campoPendente) candidatas.push(perguntaDoCampo(campoPendente));
  if (faltaChegada) candidatas.push(...(meta.sub === "Esporte" ? [meta.esporte.trim() ? ("objetivo" as const) : ("esporte" as const)] : ["chegada" as const]));
  candidatas.push("ritmo", "parcela", "medidas");
  return candidatas.find((p) => perguntas.includes(p)) ?? perguntas[0];
}

/** O plano no formato da Api. */
export function planoDe(meta: MetaEmMontagem) {
  const texto = (valor: string) => valor.trim() || null;
  return {
    area: meta.area,
    subcategoria: meta.sub,
    prazo: meta.prazo || null,
    ondeQuerChegar: texto(meta.chegada),
    esporte: texto(meta.esporte),
    objetivoNoEsporte: meta.sub === "Esporte" ? meta.objetivo : null,
    ritmoNormal: meta.normal,
    ritmoMinimo: meta.minimo,
    valorDesejado: lerNumero(meta.desejado),
    valorInicial: lerNumero(meta.inicial),
    jurosAoMes: lerNumero(meta.juros),
    percentualApertado: meta.percentual,
    medidas: Object.entries(meta.medidas).map(([medida, v]) => ({ medida, hoje: lerNumero(v.hoje), desejado: lerNumero(v.desejado) })),
    total: lerNumero(meta.total),
  };
}

/** Tudo o que será criado: as metas com plano e as do Radar, sem. */
export const pedidoDe = ({ metas, radar }: Rascunho) => ({
  metas: [
    ...metas.map((m) => ({ id: m.id, area: m.area, titulo: m.titulo, porque: m.porque.trim() || null, plano: planoDe(m) })),
    ...radar.map((m) => ({ id: m.id, area: m.area, titulo: m.titulo, porque: null, plano: null })),
  ],
});

/**
 * Onde a bolinha está na trilha: um pulo para as áreas, um para a lista, um por meta e um para conferir. As perguntas de
 * uma meta dividem o pulo dela.
 */
export function posicaoNaTrilha({ metas, passo }: Rascunho): number {
  switch (passo.tela) {
    case "areas":
      return 0;
    case "lista":
      return 1;
    case "resumo":
      return 2 + metas.length;
    case "meta": {
      const perguntas = perguntasDe(metas[passo.indice]);
      return 2 + passo.indice + Math.max(0, perguntas.indexOf(passo.pergunta)) / Math.max(perguntas.length, 5);
    }
  }
}
