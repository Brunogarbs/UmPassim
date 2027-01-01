import { describe, expect, it } from "vitest";
import { data, diaEMes, lerNumero, mascararDecimal, mascararInteiro, quantidade, reais, tempo } from "@/lib/formato";
import { TIPOS } from "@/lib/metas/catalogo";
import { novaMeta, pedidoDe, perguntaDoCampo, perguntaParaAjustar, perguntasDe, planoDe, posicaoNaTrilha, RASCUNHO_VAZIO, trocarArea, trocarTipo } from "@/lib/metas/rascunho";
import { contaDaSemana, contaDasMedidas, contaDoDinheiro, premissasDoTempo, resumoDaMontagem } from "@/lib/metas/textos";
import type { Previa, Subcategoria, Unidade } from "@/lib/tipos";
import { novoId } from "@/lib/uuid";

const FIM = "2027-12-31";
const PREVIA: Previa = { prazoMinimo: "2027-01-04", meses: 12, semanas: 52, dinheiro: null, semanal: null, medidas: [], faltaDizerAondeChegar: false, pendencias: [] };
const SEMANAL = { unidade: "Treino" as const, minutosPorUnidade: 60, minutosNormal: 240, minutosMinimo: 180, totalNormal: 208, totalMinimo: 156, livrosPorMes: null, minutosPorLivro: null, semanasParaTerminar: null, aulasPorSemanaNecessarias: null };
const semEspacoFixo = (texto: string) => texto.replace(/\u00a0/g, " ");

describe("números digitados", () => {
  it.each([["40000", "40.000"], ["0040", "40"], ["R$ 1.234", "1.234"], ["", ""], ["1234567890", "123.456.789"]])("Inteiro_%s", (texto, esperado) => expect(mascararInteiro(texto)).toBe(esperado));
  it.each([["80.5", "80,5"], ["80,555", "80,55"], ["a7,", "7,"], ["1,2,3", "1,23"]])("Decimal_%s", (texto, esperado) => expect(mascararDecimal(texto)).toBe(esperado));
  it.each([["40.000", 40000], ["80,5", 80.5], ["", null], [",", null], ["7,", 7]])("Le_%s", (texto, esperado) => expect(lerNumero(texto)).toBe(esperado));
});

describe("textos", () => {
  it("Datas_sem_depender_do_fuso", () => {
    expect(data("2027-01-04")).toBe("04/01/2027");
    expect(diaEMes("2027-01-04")).toBe("4 de janeiro");
    expect(diaEMes("2027-03-01")).toBe("1º de março");
  });
  it("Tempo_e_quantidade", () => {
    expect([tempo(40), tempo(60), tempo(425)]).toEqual(["40 min", "1h", "7h05"]);
    expect([quantidade(1, "Vez"), quantidade(3, "Treino")]).toEqual(["1 vez", "3 treinos"]);
    expect([reais(3334), reais(10.5)]).toEqual(["R$ 3.334", "R$ 10,50"]);
  });
  it("Mes_apertado_diz_quanto_pesa_nos_outros", () => {
    const previa = { ...PREVIA, dinheiro: { falta: 40000, normal: 3334, apertado: 2334, extraPorMesApertado: 91, totalPago: null, totalDeJuros: null } };
    expect(contaDoDinheiro("JuntarDinheiro", previa)).toBe("Faltam R$ 40.000 em 12 meses. Cada mês apertado soma cerca de R$ 91 aos outros meses. Não coube? Volte e mude a data ou o valor.");
  });
  it("Divida_mostra_os_juros", () => {
    const previa = { ...PREVIA, dinheiro: { falta: 6000, normal: 677, apertado: 474, extraPorMesApertado: null, totalPago: 8124, totalDeJuros: 2124 } };
    expect(contaDoDinheiro("QuitarDivida", previa)).toContain("você paga cerca de R$ 8.124, sendo R$ 2.124 de juros.");
  });
  it("Ritmo_soma_o_ano", () => expect(contaDaSemana({ sub: "Treino", prazo: FIM }, { ...PREVIA, semanal: SEMANAL })).toBe("Em 52 semanas, dá 208 treinos no ritmo normal e 156 no mínimo."));
  it("Peso_rapido_pede_cuidado", () => {
    const [conta] = contaDasMedidas({ ...PREVIA, medidas: [{ medida: "Peso", diferenca: -50, porMes: 4.2, ritmoRapido: true }] });
    expect(conta.texto).toBe("Peso: 50 kg a menos, cerca de 4,2 kg por mês.");
    expect(conta.cuidado).toContain("profissional de saúde");
  });
  it("Estimativa_de_tempo_diz_de_onde_veio", () => {
    const de = (unidade: Unidade, minutosPorUnidade: number) => ({ ...PREVIA, semanal: { ...SEMANAL, unidade, minutosPorUnidade } });
    expect(premissasDoTempo([de("Treino", 60), de("Dia", 20), de("Treino", 60), de("Hora", 60), PREVIA])).toBe("Contamos 1h por treino e 20 min por dia de leitura.");
    expect(premissasDoTempo([de("Hora", 60)])).toBe("É a soma das suas horas de estudo.");
  });
  it("Resumo_em_uma_linha", () => {
    const meta = { ...trocarTipo(novaMeta("Corpo", "Academia", FIM), "Treino"), normal: 4, minimo: 3 };
    expect(semEspacoFixo(resumoDaMontagem(meta, { ...PREVIA, semanal: SEMANAL }))).toBe("4 treinos por semana, no mínimo 3. Até 31/12/2027.");
  });
});

describe("perguntas", () => {
  it("Todo_tipo_termina_no_porque_e_passa_pelo_prazo", () => {
    for (const sub of Object.keys(TIPOS) as Subcategoria[]) {
      const perguntas = perguntasDe(trocarTipo(novaMeta(TIPOS[sub].area, "x", FIM), sub));
      expect(perguntas[0]).toBe("tipo");
      expect(perguntas.at(-1)).toBe("porque");
      expect(perguntas).toContain("prazo");
    }
  });
  it("Area_sem_tipos_comeca_pela_chegada", () => expect(perguntasDe(novaMeta("Mente", "x", FIM))).toEqual(["chegada", "prazo", "ritmo", "porque"]));
  it("Trocar_de_tipo_ou_area_limpa_as_respostas_antigas", () => {
    const meta = { ...trocarTipo(novaMeta("Financas", "x", FIM), "QuitarDivida"), juros: "5", porque: "paz" };
    expect(trocarTipo(meta, "Investir")).toMatchObject({ juros: "", porque: "paz" });
    expect(trocarArea(meta, "Casa")).toMatchObject({ sub: null, juros: "" });
    expect(trocarTipo(meta, "QuitarDivida")).toBe(meta);
  });
  it("Ajustar_leva_ao_que_falta_ou_ao_que_pesa", () => {
    const meta = trocarTipo(novaMeta("EstudoECrescimento", "x", FIM), "Idioma");
    expect(perguntaParaAjustar(meta, "prazo", true)).toBe("prazo");
    expect(perguntaParaAjustar(meta, undefined, true)).toBe("chegada");
    expect(perguntaParaAjustar(meta, undefined, false)).toBe("ritmo");
    expect(perguntaParaAjustar(trocarTipo(novaMeta("Corpo", "x", FIM), "Peso"), undefined, false)).toBe("medidas");
  });
  it("Campo_da_Api_encontra_a_pergunta", () => expect([perguntaDoCampo("medidas"), perguntaDoCampo("medidas.Braco.hoje"), perguntaDoCampo("ritmoMinimo")]).toEqual(["quais", "medidas", "ritmo"]));
});

describe("pedido", () => {
  it("Numeros_vao_como_numeros_e_vazio_vai_nulo", () => {
    const meta = { ...trocarTipo(novaMeta("Financas", "x", FIM), "JuntarDinheiro"), desejado: "40.000" };
    expect(planoDe(meta)).toMatchObject({ subcategoria: "JuntarDinheiro", valorDesejado: 40000, valorInicial: null, medidas: [] });
  });
  it("Radar_vai_sem_plano", () => {
    const { metas } = pedidoDe({ ...RASCUNHO_VAZIO, metas: [novaMeta("Casa", "a", FIM)], radar: [{ id: novoId(), area: "Lazer", titulo: "b" }] });
    expect(metas.map((m) => m.plano === null)).toEqual([false, true]);
  });
  it("Bolinha_so_anda_para_a_frente", () => {
    const metas = [trocarTipo(novaMeta("Corpo", "a", FIM), "Treino"), novaMeta("Casa", "b", FIM)];
    const em = (passo: Parameters<typeof posicaoNaTrilha>[0]["passo"]) => posicaoNaTrilha({ ...RASCUNHO_VAZIO, metas, passo });
    const posicoes = [
      em({ tela: "areas" }),
      em({ tela: "lista" }),
      ...metas.flatMap((m, indice) => perguntasDe(m).map((pergunta) => em({ tela: "meta", indice, pergunta, editando: false }))),
      em({ tela: "resumo" }),
    ];
    expect(posicoes).toEqual([...posicoes].sort((a, b) => a - b));
    expect(posicoes.at(-1)).toBe(4);
  });
});

describe("novoId", () => {
  it("E_um_uuid_v7_em_ordem_de_criacao", () => {
    const [antes, depois] = [novoId(1_798_761_600_000), novoId(1_798_761_600_001)];
    expect(antes).toMatch(/^[0-9a-f]{8}-[0-9a-f]{4}-7[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/);
    expect(antes < depois).toBe(true);
  });
});
