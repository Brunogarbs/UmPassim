import { MEDIDAS } from "@/lib/metas/catalogo";
import { data, diaEMes, nomeDaUnidade, numero, plural, quantidade, reais } from "@/lib/formato";
import { nomeDoMes } from "@/lib/semana/datas";
import type { MetaNoRitmo, Proposta, Ritmo, Saida, SituacaoDoRitmo } from "@/lib/tipos";

export const SITUACOES: Record<SituacaoDoRitmo, string> = { Comecando: "Começando", NoRitmo: "No ritmo", Atencao: "Atenção", Rever: "Vamos rever" };

const mesEAno = (iso: string) => `${nomeDoMes(iso)} de ${iso.slice(0, 4)}`;

/** O número grande da tela e a frase que o acompanha. */
export function sequencia({ sequencia: semanas, pulos }: Pick<Ritmo, "sequencia" | "pulos">): { titulo: string; texto: string } {
  if (!pulos.length) return { titulo: "Sua trilha começa aqui", texto: "Cada semana fechada vira um pulo." };
  if (!semanas) return { titulo: "Toda segunda começa outra", texto: "O que você já fez continua na trilha." };
  return { titulo: semanas === 1 ? "1 semana" : `${semanas} semanas seguidas`, texto: semanas === 1 ? "O primeiro passim foi dado." : "Cheia ou mínima, toda semana conta." };
}

/** Quantas metas pedem um plano novo. Vazio quando nenhuma pede. */
export function convite(quantas: number): string {
  if (!quantas) return "";
  const nomes = ["", "Uma meta pede", "Duas metas pedem", "Três metas pedem", "Quatro metas pedem", "Cinco metas pedem"];
  return `${nomes[quantas]} um plano que caiba melhor. Mudar o plano não é desistir.`;
}

/** Como vai uma meta, em uma ou mais frases curtas. */
export function andamento(meta: MetaNoRitmo, hoje: string): string[] {
  if (meta.situacao === null)
    return meta.medidas.map(({ medida, unidade, valorDesejado, distancia }) =>
      distancia ? `${MEDIDAS[medida]}: ${distancia === 1 ? "falta" : "faltam"} ${numero(distancia)} ${unidade} para ${numero(valorDesejado)}` : `${MEDIDAS[medida]}: você chegou a ${numero(valorDesejado)} ${unidade}`,
    );
  if (meta.alcancada) return [meta.divida ? "Dívida quitada. Que conquista!" : "Você chegou ao valor. Que conquista!"];

  const linhas: string[] = [];
  if (meta.periodos) linhas.push(meta.unidade ? `${numero(meta.realizado)} de ${quantidade(meta.esperado, meta.unidade)} até aqui` : `${reais(meta.realizado)} de ${reais(meta.esperado)} até aqui`);
  else if (meta.inicio > hoje) linhas.push(`O plano começa em ${diaEMes(meta.inicio)}`);
  else if (!meta.mesSemValor && !meta.prazoVencido) linhas.push(meta.unidade ? "A primeira semana ainda está aberta" : "O primeiro mês ainda está aberto");
  if (meta.prazoVencido) linhas.push(`O prazo era ${data(meta.prazo)}. Que tal escolher outro?`);
  return linhas;
}

/** O que a pessoa fez e o que o plano pedia, antes de perguntar quanto cabe. */
export function ateAqui({ unidade, divida, periodos, realizado, media, combinado, falta }: Proposta): string {
  const resta = falta === null ? "" : divida ? ` Hoje a dívida está em ${reais(falta)}.` : ` Faltam ${reais(falta)}.`;
  const pedia = unidade ? quantidade(combinado, unidade) : reais(combinado);
  if (!periodos) return `O plano de hoje pede ${pedia} por ${unidade ? "semana" : "mês"}.${resta}`;
  const feito = unidade
    ? `Você fez ${quantidade(realizado, unidade)} em ${plural(periodos, "semana", "semanas")}, cerca de ${numero(media)} por semana.`
    : `Você ${divida ? "pagou" : "guardou"} ${reais(realizado)} em ${plural(periodos, "mês", "meses")}, cerca de ${reais(media)} por mês.`;
  return `${feito} O plano pedia ${pedia}.${resta}`;
}

/** Nome, resultado em destaque e detalhe de cada saída. */
export function textoDaSaida(saida: Saida, { unidade, divida }: Pick<Proposta, "unidade" | "divida">): { nome: string; resultado: string; detalhe: string } {
  const porMes = saida.porMes === null ? "" : `${reais(saida.porMes)} por mês`;
  switch (saida.tipo) {
    case "ChegarMaisTarde":
      return {
        nome: "Chegar mais tarde",
        resultado: divida ? `Quitada em ${mesEAno(saida.prazo!)}` : `${reais(saida.valorDesejado!)} em ${mesEAno(saida.prazo!)}`,
        detalhe: `${porMes}, durante ${plural(saida.meses!, "mês", "meses")}.`,
      };
    case "DiminuirValor":
      return { nome: "Diminuir o valor", resultado: `${reais(saida.valorDesejado!)} em ${mesEAno(saida.prazo!)}`, detalhe: `${porMes}, na mesma data.` };
    case "ManterValorEData":
      return {
        nome: divida ? "Manter a data" : "Manter valor e data",
        resultado: porMes,
        detalhe: saida.acimaDoQueCabe ? `São ${reais(saida.acimaDoQueCabe)} acima do que cabe hoje.` : `Cabe no que você disse. Dá para chegar em ${mesEAno(saida.prazo!)}.`,
      };
    case "SemanaMaisLeve":
      return {
        nome: "Semana mais leve",
        resultado: `${quantidade(saida.normal!, unidade!)} por semana`,
        detalhe: `Na semana difícil, ${quantidade(saida.minimo!, unidade!)} já ${saida.minimo === 1 ? "conta" : "contam"}.`,
      };
    case "ManterPlano":
      return { nome: "Manter o plano", resultado: `${quantidade(saida.normal!, unidade!)} por semana`, detalhe: `A conta recomeça, sem ${nomeDaUnidade(2, unidade!)} para compensar.` };
    case "GuardarNoRadar":
      return { nome: "Guardar no Radar", resultado: "Pausar por enquanto", detalhe: "Abre uma vaga para outra meta. Volte quando quiser." };
  }
}

/** Quando a escolha passa a valer. */
export const quandoComeca = ({ unidade, inicio }: Pick<Proposta, "unidade" | "inicio">) => (unidade ? `segunda, ${diaEMes(inicio)}` : nomeDoMes(inicio));
