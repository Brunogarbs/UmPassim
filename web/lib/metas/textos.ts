import { data, nomeDaUnidade, numero, plural, quantidade, reais, tempo } from "@/lib/formato";
import type { Meta, Plano, Previa, Subcategoria, TipoDeSaida, Unidade } from "@/lib/tipos";
import { MEDIDAS, unidadeDe } from "./catalogo";
import type { MetaEmMontagem } from "./rascunho";

/** A frase abaixo do mês normal e do apertado. */
export function contaDoDinheiro(sub: Subcategoria | null, { dinheiro, meses }: Previa): string {
  if (!dinheiro || !meses) return "";
  const prazo = plural(meses, "mês", "meses");
  if (sub === "QuitarDivida") {
    const total = dinheiro.totalDeJuros === null
      ? "Conta sem juros. Se a dívida tem, volte e preencha: a parcela muda bastante."
      : `Em ${prazo}, você paga cerca de ${reais(dinheiro.totalPago!)}, sendo ${reais(dinheiro.totalDeJuros)} de juros.`;
    return `${total} No mês apertado, confira se o valor cobre a parcela mínima.`;
  }
  return [
    `Faltam ${reais(dinheiro.falta)} em ${prazo}.`,
    dinheiro.extraPorMesApertado && `Cada mês apertado soma cerca de ${reais(dinheiro.extraPorMesApertado)} aos outros meses.`,
    sub === "Investir" && "Sem contar o rendimento.",
    "Não coube? Volte e mude a data ou o valor.",
  ]
    .filter(Boolean)
    .join(" ");
}

/** A frase abaixo do ritmo da semana. */
export function contaDaSemana(meta: Pick<MetaEmMontagem, "sub" | "prazo">, { semanal, semanas }: Previa): string {
  if (!semanal || !semanas) return "";
  if (semanal.livrosPorMes !== null)
    return `${semanal.livrosPorMes === 1 ? "É" : "São"} ${plural(semanal.livrosPorMes, "livro", "livros")} por mês. Na semana normal, você tem ${tempo(semanal.minutosPorLivro!)} de leitura para cada um.`;
  if (semanal.aulasPorSemanaNecessarias !== null)
    return `Para terminar até ${data(meta.prazo)}, seriam ${quantidade(semanal.aulasPorSemanaNecessarias, "Aula")} por semana.`;
  if (semanal.semanasParaTerminar !== null) return `No ritmo normal, você termina em ${plural(semanal.semanasParaTerminar, "semana", "semanas")}.`;
  return `Em ${plural(semanas, "semana", "semanas")}, dá ${quantidade(semanal.totalNormal!, semanal.unidade)} no ritmo normal e ${numero(semanal.totalMinimo!)} no mínimo.`;
}

/** De onde veio a estimativa de tempo: "Contamos 1h por treino e 20 min por dia de leitura." Hora de estudo não precisa de explicação. */
export function premissasDoTempo(previas: Previa[]): string {
  const premissas = new Set(
    previas.flatMap(({ semanal: s }) =>
      s && s.unidade !== "Hora" ? [`${tempo(s.minutosPorUnidade)} por ${nomeDaUnidade(1, s.unidade)}${s.unidade === "Dia" ? " de leitura" : ""}`] : [],
    ),
  );
  return premissas.size ? `Contamos ${new Intl.ListFormat("pt-BR").format(premissas)}.` : "É a soma das suas horas de estudo.";
}

export const RITMO_RAPIDO = "É um ritmo rápido. Dê mais tempo à meta ou fale antes com um profissional de saúde.";

/** Quanto cada medida muda por mês até o prazo. */
export function contaDasMedidas({ medidas }: Previa): { texto: string; cuidado?: string }[] {
  return medidas.map(({ medida, diferenca, porMes, ritmoRapido }) => {
    const unidade = medida === "Peso" ? "kg" : "cm";
    const mudanca = diferenca
      ? `${numero(Math.abs(diferenca))} ${unidade} a ${diferenca < 0 ? "menos" : "mais"}, cerca de ${numero(porMes)} ${unidade} por mês.`
      : "a meta é manter como está.";
    return { texto: `${MEDIDAS[medida]}: ${mudanca}`, cuidado: ritmoRapido ? RITMO_RAPIDO : undefined };
  });
}

interface PlanoEmResumo {
  prazo: string;
  unidade: Unidade;
  ritmo?: [normal: number, minimo: number];
  parcela?: [normal: number, apertada: number];
  /** Aonde quer chegar, em partes: esporte, marca, livros, medidas. */
  alvos: string[];
}

function emUmaLinha({ prazo, unidade, ritmo, parcela, alvos }: PlanoEmResumo): string {
  const quanto = parcela
    ? `${reais(parcela[0])} por mês, ${reais(parcela[1])} no mês apertado.`
    : ritmo
      ? `${quantidade(ritmo[0], unidade)} por semana, no mínimo ${numero(ritmo[1])}.`
      : "Registro uma vez por mês.";
  return [...alvos.filter(Boolean).map((a) => a[0].toUpperCase() + a.slice(1) + "."), quanto, `Até ${data(prazo)}.`].join(" ");
}

const alvoDaMedida = (medida: keyof typeof MEDIDAS, valor: number) => {
  if (medida === "Livros") return plural(valor, "livro", "livros");
  if (medida === "Aulas") return plural(valor, "aula", "aulas");
  return `${MEDIDAS[medida]}: ${numero(valor)} ${medida === "Peso" ? "kg" : "cm"}`;
};

/** O plano de uma meta já criada. */
export function resumoDaMeta(meta: Meta): string {
  const { plano } = meta;
  if (!plano) return "";
  return emUmaLinha({
    prazo: plano.prazo,
    unidade: plano.unidade ?? "Vez",
    ritmo: plano.ritmoNormal ? [plano.ritmoNormal, plano.ritmoMinimo!] : undefined,
    parcela: plano.parcela ? [plano.parcela, plano.parcelaApertada!] : undefined,
    alvos: [meta.esporte ?? "", meta.ondeQuerChegar ?? "", ...meta.indicadores.map((i) => alvoDaMedida(i.medida, i.valorDesejado))],
  });
}

const MOTIVOS_DO_PLANO: Record<TipoDeSaida, string> = {
  ChegarMaisTarde: "Chegar mais tarde",
  DiminuirValor: "Valor menor",
  ManterValorEData: "Mesmo valor e data",
  SemanaMaisLeve: "Semana mais leve",
  ManterPlano: "Recomeço da conta",
  GuardarNoRadar: "",
};

/** Um plano do histórico da meta. */
export function resumoDoPlano(plano: Plano): { nome: string; texto: string } {
  return {
    nome: plano.motivo ? MOTIVOS_DO_PLANO[plano.motivo] : plano.versao === 1 ? "Primeiro plano" : "Volta do Radar",
    texto: `Desde ${data(plano.vigenteDesde)}. ${emUmaLinha({
      prazo: plano.prazo,
      unidade: plano.unidade ?? "Vez",
      ritmo: plano.ritmoNormal ? [plano.ritmoNormal, plano.ritmoMinimo!] : undefined,
      parcela: plano.parcela ? [plano.parcela, plano.parcelaApertada!] : undefined,
      alvos: [plano.valorDesejado ? reais(plano.valorDesejado) : ""],
    })}`,
  };
}

/** O plano de uma meta em montagem, com as contas que vieram da Api. */
export function resumoDaMontagem(meta: MetaEmMontagem, previa: Previa): string {
  return emUmaLinha({
    prazo: meta.prazo,
    unidade: previa.semanal?.unidade ?? unidadeDe(meta.sub),
    ritmo: previa.semanal ? [meta.normal, meta.minimo] : undefined,
    parcela: previa.dinheiro ? [previa.dinheiro.normal, previa.dinheiro.apertado] : undefined,
    alvos: [
      meta.esporte.trim(),
      meta.sub === "Esporte" && meta.objetivo === "Praticar" ? "" : meta.chegada.trim(),
      meta.sub === "Leitura" && meta.total ? `${meta.total} ${meta.total === "1" ? "livro" : "livros"}` : "",
      meta.sub === "Curso" && meta.total ? `${meta.total} ${meta.total === "1" ? "aula" : "aulas"}` : "",
      ...Object.entries(meta.medidas).map(([medida, v]) => (v.desejado ? `${MEDIDAS[medida as keyof typeof MEDIDAS]}: ${v.desejado} ${medida === "Peso" ? "kg" : "cm"}` : "")),
    ],
  });
}
