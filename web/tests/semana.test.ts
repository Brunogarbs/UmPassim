import { describe, expect, it } from "vitest";
import { pulosDasSemanas } from "@/components/Trilha";
import { chaveDaMarca, comSemana, diaInicial, diasDaSemana, feitoNaSemana, quantidadeEm } from "@/lib/semana/calendario";
import { diaDaSemana, nomeDoMes, outroMes, somarDias } from "@/lib/semana/datas";
import { balanco, contaDoMes, resultado } from "@/lib/semana/textos";
import type { Calendario, CheckIn, MetaDaSemana, Semana } from "@/lib/tipos";

const semEspacoFixo = (texto: string) => texto.replace(/\u00a0/g, " ");
const ACADEMIA: MetaDaSemana = { id: "a", titulo: "Academia", unidade: "Treino", maximoPorDia: 1, feito: 1, normal: 4, minimo: 3 };
const INGLES: MetaDaSemana = { id: "i", titulo: "Inglês", unidade: "Hora", maximoPorDia: 24, feito: 2, normal: 3, minimo: 1 };
const semana = (inicio: string, metas: MetaDaSemana[]): Semana => ({ inicio, fim: somarDias(inicio, 6), pulo: metas.length ? "Nenhum" : null, plano: "Normal", metas });
const JANEIRO: Calendario = {
  hoje: "2027-01-06",
  semanas: [semana("2026-12-28", []), semana("2027-01-04", [ACADEMIA, INGLES]), semana("2027-01-11", [ACADEMIA, INGLES])],
  registros: [
    { metaId: "a", data: "2027-01-04", quantidade: 1 },
    { metaId: "i", data: "2027-01-04", quantidade: 2 },
  ],
  paraFechar: [],
  mesesSemValor: [],
};

describe("datas", () => {
  it("Anda_dias_e_meses_sem_depender_do_fuso", () => {
    expect(somarDias("2027-02-28", 1)).toBe("2027-03-01");
    expect(outroMes("2027-01", -1)).toBe("2026-12");
    expect(outroMes("2027-01", 1)).toBe("2027-02");
    expect(diaDaSemana("2027-01-31")).toBe("Domingo");
    expect(nomeDoMes("2027-03-28")).toBe("março");
  });
});

describe("calendário", () => {
  it("So_da_para_tocar_no_dia_que_chegou_e_tinha_meta", () => {
    const dias = JANEIRO.semanas.flatMap((s) => diasDaSemana(JANEIRO, {}, s, "2027-01"));
    expect(dias.filter((d) => d.livre).map((d) => d.numero)).toEqual([4, 5, 6]);
    expect(dias.filter((d) => d.foraDoMes)).toHaveLength(4);
    expect(dias.find((d) => d.iso === "2027-01-04")?.metas).toBe(2);
    expect(diaInicial(JANEIRO, "2027-01")).toBe("2027-01-06");
  });
  it("Marca_a_caminho_aparece_na_hora_e_nao_conta_duas_vezes", () => {
    const marcas = { [chaveDaMarca("i", "2027-01-04")]: 3, [chaveDaMarca("i", "2027-01-05")]: 1, [chaveDaMarca("i", "2027-01-12")]: 5 };
    expect(quantidadeEm(JANEIRO, marcas, "i", "2027-01-04")).toBe(3);
    expect(feitoNaSemana(JANEIRO, marcas, JANEIRO.semanas[1], INGLES)).toBe(4);
    const nova = { ...JANEIRO.semanas[1], metas: [ACADEMIA, { ...INGLES, feito: 3 }] };
    const depois = comSemana(JANEIRO, nova, "i", "2027-01-04", 3);
    expect(feitoNaSemana(depois, { [chaveDaMarca("i", "2027-01-04")]: 3 }, nova, nova.metas[1])).toBe(3);
  });
  it("Zero_tira_o_registro", () => {
    expect(comSemana(JANEIRO, JANEIRO.semanas[1], "a", "2027-01-04", 0).registros).toHaveLength(1);
  });
  it("Pulo_alto_e_semana_cheia", () => {
    const [cheia, minima, parada] = pulosDasSemanas(["Alto", "Baixo", "Nenhum"]).map((p) => p.altura);
    expect(cheia).toBeGreaterThan(minima);
    expect(parada).toBe(0);
  });
});

describe("check-in", () => {
  const BASE: CheckIn = {
    inicio: "2027-01-25",
    fim: "2027-01-31",
    mes: "2027-01-31",
    pulo: "Baixo",
    pulosDoMes: ["Alto", "Baixo"],
    metas: [
      { ...ACADEMIA, feito: 3, porque: null, abaixoDoMinimo: false, noMes: { feito: 13, normal: 16 } },
      { ...INGLES, feito: 0, porque: null, abaixoDoMinimo: true, noMes: { feito: 6, normal: 12 } },
    ],
    dinheiro: [{ id: "r", titulo: "Reserva", divida: false, normal: 3334, apertado: 2334, valor: 2334, conta: { falta: 37666, mesesRestantes: 11, parcela: 3425, aMaisQueOPlano: 91 } }],
    medidas: [
      { metaId: "m", titulo: "Medidas", medida: "Cintura", unidade: "cm", valorInicial: 90, valorDesejado: 82, valor: 88.5, diferenca: -1.5, ritmoRapido: false },
      { metaId: "m", titulo: "Medidas", medida: "Braco", unidade: "cm", valorInicial: 35, valorDesejado: 38, valor: null, diferenca: null, ritmoRapido: false },
    ],
    proximaSemana: { metas: [], minutosNormal: 420, minutosMinimo: 240 },
    fechamento: { motivos: [], proximaSemana: "Minima" },
  };
  it("Conta_do_mes", () => {
    expect(semEspacoFixo(contaDoMes(BASE.dinheiro[0].conta!))).toBe("Faltam R$ 37.666 em 11 meses: R$ 3.425 por mês. São R$ 91 a mais que o plano.");
    expect(contaDoMes({ falta: 0, mesesRestantes: 3, parcela: 0, aMaisQueOPlano: 0 }, true)).toBe("Dívida quitada. Que conquista!");
    expect(semEspacoFixo(contaDoMes({ falta: 100, mesesRestantes: 0, parcela: null, aMaisQueOPlano: 0 }))).toContain("termina neste mês");
  });
  it("Resultado_acolhe_sem_cobrar", () => {
    expect(resultado(BASE)).toEqual({ titulo: "Mais um passim.", texto: "Você chegou ao mínimo em 1 de 2 metas. Conta, e muito. Próxima semana: plano mínimo." });
    expect(resultado({ ...BASE, pulo: "Nenhum" }).titulo).toBe("Semana parada. Acontece.");
    expect(resultado({ ...BASE, pulo: null }).titulo).toBe("Mês fechado.");
  });
  it("Balanco_da_semana_e_do_mes", () => {
    expect(balanco(BASE).map((l) => semEspacoFixo(l.texto))).toEqual([
      "3 treinos, mínimo garantido. Em janeiro: 13 de 16 treinos.",
      "Não deu nesta semana. Em janeiro: 6 de 12 horas.",
      "R$ 2.334 em janeiro. Faltam R$ 37.666 em 11 meses: R$ 3.425 por mês. São R$ 91 a mais que o plano.",
      "Cintura: 88,5 cm (1,5 cm a menos).",
    ]);
    expect(balanco({ ...BASE, medidas: BASE.medidas.slice(1) }).at(-1)?.texto).toBe("Sem registro neste mês. A gente pergunta de novo em fevereiro.");
  });
});
