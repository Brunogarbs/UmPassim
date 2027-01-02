import { MESES } from "@/lib/formato";

// Datas como texto ("2027-01-04"). O Date aparece só em UTC, para o dia não mudar conforme o fuso do aparelho.

const emUtc = (iso: string) => new Date(`${iso}T00:00:00Z`);

export function somarDias(iso: string, dias: number): string {
  const dia = emUtc(iso);
  dia.setUTCDate(dia.getUTCDate() + dias);
  return dia.toISOString().slice(0, 10);
}

const DIAS = ["Domingo", "Segunda", "Terça", "Quarta", "Quinta", "Sexta", "Sábado"];

export const diaDaSemana = (iso: string) => DIAS[emUtc(iso).getUTCDay()];

/** "2027-01" e quantos meses andar. */
export function outroMes(mes: string, passos: number): string {
  const [ano, numero] = mes.split("-").map(Number);
  return new Date(Date.UTC(ano, numero - 1 + passos, 1)).toISOString().slice(0, 7);
}

export const mesDe = (iso: string) => iso.slice(0, 7);

export const nomeDoMes = (iso: string) => MESES[Number(iso.slice(5, 7)) - 1];
