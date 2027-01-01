export interface Usuario {
  id: string;
  nome: string;
  email: string;
  fuso: string;
  diaDoCheckIn: string;
}

export type Area = "Financas" | "Corpo" | "EstudoECrescimento" | "Carreira" | "Mente" | "Relacionamentos" | "Casa" | "Lazer";

export type Subcategoria =
  | "JuntarDinheiro"
  | "Investir"
  | "QuitarDivida"
  | "Treino"
  | "Esporte"
  | "Peso"
  | "Medidas"
  | "Leitura"
  | "Curso"
  | "Idioma"
  | "Faculdade"
  | "ProvaOuConcurso"
  | "AprenderHabilidade"
  | "CrescerOndeEstou"
  | "NegocioProprio"
  | "CertificadoOuRegistro"
  | "NovoEmprego";

export type Unidade = "Treino" | "Dia" | "Aula" | "Hora" | "Candidatura" | "Vez";
export type Medida = "Peso" | "Cintura" | "Quadril" | "Braco" | "Coxa" | "Peito" | "Livros" | "Aulas";
export type ObjetivoNoEsporte = "Praticar" | "AlcancarMarca" | "ParticiparDeEvento";

export interface Ciclo {
  titulo: string;
  inicio: string;
  fim: string;
  /** Falso quando é só o ciclo que a pessoa começaria hoje. */
  iniciado: boolean;
}

export interface Plano {
  vigenteDesde: string;
  prazo: string;
  unidade: Unidade | null;
  ritmoNormal: number | null;
  ritmoMinimo: number | null;
  valorDesejado: number | null;
  valorInicial: number | null;
  jurosAoMes: number | null;
  parcela: number | null;
  parcelaApertada: number | null;
}

export interface Meta {
  id: string;
  area: Area;
  subcategoria: Subcategoria | null;
  titulo: string;
  porque: string | null;
  ondeQuerChegar: string | null;
  esporte: string | null;
  objetivoNoEsporte: ObjetivoNoEsporte | null;
  situacao: "Radar" | "Ativa" | "Pausada" | "Concluida" | "Abandonada";
  faltaDizerAondeChegar: boolean;
  plano: Plano | null;
  indicadores: { medida: Medida; unidade: string; valorInicial: number; valorDesejado: number }[];
}

export interface Metas {
  hoje: string;
  ciclo: Ciclo;
  primeiraSemana: { inicio: string; fim: string };
  maximoDeAtivas: number;
  vagas: number;
  metas: Meta[];
}

/** As contas de um plano ainda não gravado. Quem calcula é sempre a Api. */
export interface Previa {
  prazoMinimo: string | null;
  meses: number | null;
  semanas: number | null;
  dinheiro: {
    falta: number;
    normal: number;
    apertado: number;
    extraPorMesApertado: number | null;
    totalPago: number | null;
    totalDeJuros: number | null;
  } | null;
  semanal: {
    unidade: Unidade;
    minutosPorUnidade: number;
    minutosNormal: number;
    minutosMinimo: number;
    totalNormal: number | null;
    totalMinimo: number | null;
    livrosPorMes: number | null;
    minutosPorLivro: number | null;
    semanasParaTerminar: number | null;
    aulasPorSemanaNecessarias: number | null;
  } | null;
  medidas: { medida: Medida; diferenca: number; porMes: number; ritmoRapido: boolean }[];
  faltaDizerAondeChegar: boolean;
  pendencias: { campo: string; mensagem: string }[];
}

export interface Previas {
  metas: Previa[];
  minutosNormal: number;
  minutosMinimo: number;
}
