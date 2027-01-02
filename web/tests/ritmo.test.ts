import { describe, expect, it } from "vitest";
import { metaQueVolta, perguntasDe } from "@/lib/metas/rascunho";
import { resumoDoPlano } from "@/lib/metas/textos";
import { andamento, ateAqui, convite, quandoComeca, sequencia, textoDaSaida } from "@/lib/ritmo/textos";
import type { Meta, MetaNoRitmo, Plano, Proposta, Saida } from "@/lib/tipos";

const limpo = (texto: string) => texto.replace(/\u00a0/g, " ");
const HOJE = "2027-03-28";
const INGLES: MetaNoRitmo = { id: "i", titulo: "Inglês", unidade: "Hora", divida: false, situacao: "Rever", indice: 0.39, realizado: 14, esperado: 36, periodos: 12, inicio: "2027-01-04", prazo: "2027-12-31", prazoVencido: false, alcancada: false, pedeRevisao: true, mesSemValor: null, medidas: [] };
const SAIDA: Saida = { tipo: "ManterPlano", normal: null, minimo: null, valorDesejado: null, porMes: null, acimaDoQueCabe: null, meses: null, prazo: null };
const DINHEIRO: Proposta = { versao: 1, inicio: "2027-04-01", unidade: null, divida: false, periodos: 3, realizado: 6000, media: 2000, combinado: 3334, guardado: 6000, falta: 34000, cabe: 2000, saidas: [] };
const SEMANAL: Proposta = { ...DINHEIRO, inicio: "2027-03-29", unidade: "Hora", periodos: 12, realizado: 14, media: 1.2, combinado: 3, guardado: null, falta: null, cabe: 1 };

describe("seu ritmo", () => {
  it("Andamento_de_cada_tipo_de_meta", () => {
    expect(andamento(INGLES, HOJE)).toEqual(["14 de 36 horas até aqui"]);
    expect(andamento({ ...INGLES, unidade: null, realizado: 6000, esperado: 10002 }, HOJE).map(limpo)).toEqual(["R$ 6.000 de R$ 10.002 até aqui"]);
    expect(andamento({ ...INGLES, periodos: 0, inicio: "2027-03-29" }, HOJE)).toEqual(["O plano começa em 29 de março"]);
    expect(andamento({ ...INGLES, prazoVencido: true, prazo: "2027-03-14" }, HOJE)).toContain("O prazo era 14/03/2027. Que tal escolher outro?");
    expect(andamento({ ...INGLES, alcancada: true, divida: true }, HOJE)).toEqual(["Dívida quitada. Que conquista!"]);
    const peso = { medida: "Peso" as const, unidade: "kg", valorInicial: 82.5, valorDesejado: 76, atual: 80, distancia: 4 };
    expect(andamento({ ...INGLES, situacao: null, medidas: [peso, { ...peso, distancia: 0 }] }, HOJE)).toEqual(["Peso: faltam 4 kg para 76", "Peso: você chegou a 76 kg"]);
  });
  it("Sequencia_acolhe_quem_parou", () => {
    expect(sequencia({ sequencia: 12, pulos: ["Alto"] }).titulo).toBe("12 semanas seguidas");
    expect(sequencia({ sequencia: 0, pulos: ["Nenhum"] }).titulo).toBe("Toda segunda começa outra");
    expect(sequencia({ sequencia: 0, pulos: [] }).titulo).toBe("Sua trilha começa aqui");
    expect([convite(0), convite(2)]).toEqual(["", "Duas metas pedem um plano que caiba melhor. Mudar o plano não é desistir."]);
  });
});

describe("replanejar", () => {
  it("Diz_o_que_foi_feito_e_o_que_o_plano_pedia", () => {
    expect(limpo(ateAqui(DINHEIRO))).toBe("Você guardou R$ 6.000 em 3 meses, cerca de R$ 2.000 por mês. O plano pedia R$ 3.334. Faltam R$ 34.000.");
    expect(ateAqui(SEMANAL)).toBe("Você fez 14 horas em 12 semanas, cerca de 1,2 por semana. O plano pedia 3 horas.");
    expect(ateAqui({ ...SEMANAL, periodos: 0 })).toBe("O plano de hoje pede 3 horas por semana.");
    expect([quandoComeca(DINHEIRO), quandoComeca(SEMANAL)]).toEqual(["abril", "segunda, 29 de março"]);
  });
  it("Saidas_do_dinheiro_como_na_tela_aprovada", () => {
    const texto = (saida: Partial<Saida>) => Object.values(textoDaSaida({ ...SAIDA, ...saida }, DINHEIRO)).map(limpo);
    expect(texto({ tipo: "ChegarMaisTarde", valorDesejado: 40000, porMes: 2000, meses: 17, prazo: "2028-08-31" })).toEqual(["Chegar mais tarde", "R$ 40.000 em agosto de 2028", "R$ 2.000 por mês, durante 17 meses."]);
    expect(texto({ tipo: "DiminuirValor", valorDesejado: 24000, porMes: 2000, prazo: "2027-12-31" })).toEqual(["Diminuir o valor", "R$ 24.000 em dezembro de 2027", "R$ 2.000 por mês, na mesma data."]);
    expect(texto({ tipo: "ManterValorEData", porMes: 3778, acimaDoQueCabe: 1778 })[2]).toBe("São R$ 1.778 acima do que cabe hoje.");
    expect(texto({ tipo: "ManterValorEData", porMes: 3778, acimaDoQueCabe: 0, prazo: "2027-12-31" })[2]).toBe("Cabe no que você disse. Dá para chegar em dezembro de 2027.");
  });
  it("Semana_mais_leve_diz_a_unidade_certa", () => {
    expect(textoDaSaida({ ...SAIDA, tipo: "SemanaMaisLeve", normal: 1, minimo: 1 }, SEMANAL).detalhe).toBe("Na semana difícil, 1 hora já conta.");
    expect(textoDaSaida({ ...SAIDA, normal: 3, minimo: 2 }, SEMANAL).detalhe).toBe("A conta recomeça, sem horas para compensar.");
  });
});

describe("histórico", () => {
  const plano: Plano = { versao: 1, motivo: null, vigenteDesde: "2027-01-04", prazo: "2027-12-31", unidade: "Hora", ritmoNormal: 3, ritmoMinimo: 1, valorDesejado: null, valorInicial: null, jurosAoMes: null, parcela: null, parcelaApertada: null };
  it("Plano_antigo_em_uma_linha", () => {
    expect(resumoDoPlano(plano)).toEqual({ nome: "Primeiro plano", texto: "Desde 04/01/2027. 3 horas por semana, no mínimo 1. Até 31/12/2027." });
    expect(resumoDoPlano({ ...plano, versao: 2, motivo: "SemanaMaisLeve" }).nome).toBe("Semana mais leve");
  });
  it("Quem_volta_do_Radar_traz_as_respostas_e_nao_troca_o_tipo", () => {
    const meta: Meta = { id: "i", area: "EstudoECrescimento", subcategoria: "Leitura", titulo: "Ler", porque: null, ondeQuerChegar: null, esporte: null, objetivoNoEsporte: null, situacao: "Radar", faltaDizerAondeChegar: false, plano, comecouEm: "2027-01-04", planosAnteriores: [], indicadores: [{ medida: "Livros", unidade: "livros", valorInicial: 0, valorDesejado: 12 }] };
    const volta = metaQueVolta(meta, "2027-12-31");
    expect([volta.sub, volta.normal, volta.total]).toEqual(["Leitura", 3, "12"]);
    expect(perguntasDe(volta)).toEqual(["total", "prazo", "ritmo", "porque"]);
    expect(perguntasDe(metaQueVolta({ ...meta, plano: null, subcategoria: null }, "2027-12-31"))).toEqual(["tipo"]);
  });
});
