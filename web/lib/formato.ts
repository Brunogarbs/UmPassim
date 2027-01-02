import type { Unidade } from "./tipos";

/** Inteiro com ponto de milhar enquanto a pessoa digita: "40000" vira "40.000". */
export function mascararInteiro(texto: string, digitos = 9): string {
  const so = texto.replace(/\D/g, "").replace(/^0+(?=\d)/, "").slice(0, digitos);
  return so.replace(/\B(?=(\d{3})+$)/g, ".");
}

/** Número com até duas casas: aceita ponto ou vírgula do teclado. */
export function mascararDecimal(texto: string): string {
  const [inteiro, ...resto] = texto.replace(/\./g, ",").replace(/[^\d,]/g, "").split(",");
  return inteiro.slice(0, 4) + (resto.length ? "," + resto.join("").slice(0, 2) : "");
}

/** Lê o que foi digitado em português. Vazio vira null. */
export function lerNumero(texto: string): number | null {
  const limpo = texto.replace(/\./g, "").replace(",", ".");
  if (!/\d/.test(limpo)) return null;
  const numero = Number(limpo);
  return Number.isFinite(numero) ? numero : null;
}

export const numero = (valor: number) => valor.toLocaleString("pt-BR", { maximumFractionDigits: 2 });

export const reais = (valor: number) => "R$ " + valor.toLocaleString("pt-BR", { minimumFractionDigits: Number.isInteger(valor) ? 0 : 2, maximumFractionDigits: 2 });

/** "2027-12-31" vira "31/12/2027". Sem Date, que mudaria o dia conforme o fuso. */
export const data = (iso: string) => iso.split("-").reverse().join("/");

export const MESES = ["janeiro", "fevereiro", "março", "abril", "maio", "junho", "julho", "agosto", "setembro", "outubro", "novembro", "dezembro"];

/** "2027-01-04" vira "4 de janeiro". */
export function diaEMes(iso: string): string {
  const [, mes, dia] = iso.split("-").map(Number);
  return `${dia === 1 ? "1º" : dia} de ${MESES[mes - 1]}`;
}

export function tempo(minutos: number): string {
  const horas = Math.floor(minutos / 60);
  const resto = Math.round(minutos % 60);
  if (!horas) return `${resto} min`;
  return resto ? `${horas}h${String(resto).padStart(2, "0")}` : `${horas}h`;
}

const UNIDADES: Record<Unidade, [string, string]> = {
  Treino: ["treino", "treinos"],
  Dia: ["dia", "dias"],
  Aula: ["aula", "aulas"],
  Hora: ["hora", "horas"],
  Candidatura: ["candidatura", "candidaturas"],
  Vez: ["vez", "vezes"],
};

export const plural = (quantos: number, um: string, varios: string) => `${numero(quantos)} ${quantos === 1 ? um : varios}`;

export const nomeDaUnidade = (quantos: number, unidade: Unidade) => UNIDADES[unidade][quantos === 1 ? 0 : 1];

export const quantidade = (quantos: number, unidade: Unidade) => plural(quantos, ...UNIDADES[unidade]);

/** Tem jeito de e-mail completo. Só orienta: quem decide é a Api. */
export const pareceEmail = (texto: string) => /^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/.test(texto.trim());
