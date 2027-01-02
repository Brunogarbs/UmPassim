import { MEDIDAS } from "@/lib/metas/catalogo";
import { numero, quantidade, reais } from "@/lib/formato";
import type { CheckIn, ContaDoMes, MedidaNoCheckIn, Motivo, PlanoEscolhido, TipoDePulo } from "@/lib/tipos";
import { nomeDoMes, outroMes } from "./datas";

export const MOTIVOS: Record<Motivo, string> = {
  FaltouTempo: "Faltou tempo",
  Cansaco: "Cansaço",
  Imprevisto: "Imprevisto",
  Viagem: "Viagem",
  Esqueci: "Esqueci",
  PerdiAVontade: "Perdi a vontade",
};

export const PULOS: Record<TipoDePulo, string> = { Nenhum: "Semana parada", Baixo: "Semana mínima", Alto: "Semana cheia" };

/** A frase depois de dizer quanto guardou no mês. */
export function contaDoMes({ falta, mesesRestantes, parcela, aMaisQueOPlano }: ContaDoMes, divida = false): string {
  if (falta === 0) return divida ? "Dívida quitada. Que conquista!" : "Você chegou ao valor. Que conquista!";
  if (parcela === null) return `Faltam ${reais(falta)}, e o prazo da meta termina neste mês.`;
  const meses = mesesRestantes === 1 ? "1 mês" : `${mesesRestantes} meses`;
  return `Faltam ${reais(falta)} em ${meses}: ${reais(parcela)} por mês.${aMaisQueOPlano > 0 ? ` São ${reais(aMaisQueOPlano)} a mais que o plano.` : ""}`;
}

export function resultado(checkIn: CheckIn): { titulo: string; texto: string } {
  const { pulo, metas, proximaSemana, fechamento } = checkIn;
  const proxima = proximaSemana ? ` Próxima semana: plano ${fechamento?.proximaSemana === "Minima" ? "mínimo" : "normal"}.` : "";
  const noMinimo = metas.filter((m) => !m.abaixoDoMinimo).length;
  switch (pulo) {
    case "Alto":
      return { titulo: "Semana cheia!", texto: `Você cumpriu o plano inteiro.${proxima}` };
    case "Baixo":
      return { titulo: "Mais um passim.", texto: `Você chegou ao mínimo em ${noMinimo} de ${metas.length} ${metas.length === 1 ? "meta" : "metas"}. Conta, e muito.${proxima}` };
    case "Nenhum":
      return { titulo: "Semana parada. Acontece.", texto: `O que você já fez continua valendo. Toda segunda começa outra.${proxima}` };
    default:
      return { titulo: "Mês fechado.", texto: `Está tudo anotado.${proxima}` };
  }
}

/** Uma linha por meta, com o que aconteceu na semana e no mês. */
export function balanco(checkIn: CheckIn): { nome: string; texto: string }[] {
  const mes = checkIn.mes && nomeDoMes(checkIn.mes);
  const linhas = checkIn.metas.map((m) => {
    const semana = m.feito === 0 ? "Não deu nesta semana." : `${quantidade(m.feito, m.unidade)}, ${m.feito >= m.normal ? "plano cheio" : m.abaixoDoMinimo ? "abaixo do mínimo" : "mínimo garantido"}.`;
    return { nome: m.titulo, texto: m.noMes ? `${semana} Em ${mes}: ${numero(m.noMes.feito)} de ${quantidade(m.noMes.normal, m.unidade)}.` : semana };
  });
  for (const d of checkIn.dinheiro)
    linhas.push({ nome: d.titulo, texto: [d.valor === null ? "" : `${reais(d.valor)} em ${mes}.`, d.conta ? contaDoMes(d.conta, d.divida) : ""].filter(Boolean).join(" ") });

  for (const metaId of new Set(checkIn.medidas.map((m) => m.metaId))) {
    const medidas = checkIn.medidas.filter((m) => m.metaId === metaId);
    const feitas = medidas.filter((m) => m.valor !== null);
    linhas.push({
      nome: medidas[0].titulo,
      texto: feitas.length ? feitas.map(mudancaDaMedida).join(" ") : `Sem registro neste mês. A gente pergunta de novo em ${nomeDoMes(outroMes(checkIn.mes!, 1))}.`,
    });
  }
  return linhas;
}

function mudancaDaMedida({ medida, unidade, valor, diferenca }: MedidaNoCheckIn): string {
  const mudanca = diferenca ? ` (${numero(Math.abs(diferenca))} ${unidade} a ${diferenca < 0 ? "menos" : "mais"})` : "";
  return `${MEDIDAS[medida]}: ${numero(valor!)} ${unidade}${mudanca}.`;
}

export function planoDaProxima({ metas }: NonNullable<CheckIn["proximaSemana"]>, plano: PlanoEscolhido): string {
  return metas.map((m) => `${m.titulo}: ${quantidade(plano === "Normal" ? m.normal : m.minimo, m.unidade).replace(" ", "\u00a0")}.`).join(" ");
}
