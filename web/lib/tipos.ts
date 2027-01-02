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

export type TipoDeSaida = "ChegarMaisTarde" | "DiminuirValor" | "ManterValorEData" | "SemanaMaisLeve" | "ManterPlano" | "GuardarNoRadar";

export interface Plano {
  versao: number;
  /** A saída escolhida ao replanejar. */
  motivo: TipoDeSaida | null;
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
  /** O mais novo, que pode ainda não ter começado. No Radar, o último que a meta teve. */
  plano: Plano | null;
  /** Quando a meta correu pela primeira vez. */
  comecouEm: string | null;
  /** Do mais novo para o mais antigo. */
  planosAnteriores: Plano[];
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

/** O pulo da semana: alto na cheia, baixo na mínima, nenhum na parada. */
export type TipoDePulo = "Nenhum" | "Baixo" | "Alto";
export type PlanoEscolhido = "Normal" | "Minima";
export type Motivo = "FaltouTempo" | "Cansaco" | "Imprevisto" | "Viagem" | "Esqueci" | "PerdiAVontade";

export interface MetaDaSemana {
  id: string;
  titulo: string;
  unidade: Unidade;
  /** Com 1, o dia é só feito ou não feito. */
  maximoPorDia: number;
  feito: number;
  normal: number;
  minimo: number;
}

export interface Semana {
  inicio: string;
  fim: string;
  /** Nulo antes de a semana começar ou sem meta semanal nela. */
  pulo: TipoDePulo | null;
  plano: PlanoEscolhido;
  metas: MetaDaSemana[];
}

export interface Registro {
  metaId: string;
  data: string;
  quantidade: number;
}

export interface Calendario {
  hoje: string;
  semanas: Semana[];
  registros: Registro[];
  /** Da mais antiga para a mais nova. `mes` é o dia do fechamento, quando o mês fecha junto. */
  paraFechar: { inicio: string; mes: string | null; feito: boolean }[];
  mesesSemValor: { metaId: string; titulo: string; fechamento: string }[];
}

export interface ContaDoMes {
  falta: number;
  mesesRestantes: number;
  parcela: number | null;
  aMaisQueOPlano: number;
}

export interface DinheiroNoCheckIn {
  id: string;
  titulo: string;
  divida: boolean;
  normal: number;
  apertado: number;
  valor: number | null;
  conta: ContaDoMes | null;
}

export interface MedidaNoCheckIn {
  metaId: string;
  titulo: string;
  medida: Medida;
  unidade: string;
  valorInicial: number;
  valorDesejado: number;
  valor: number | null;
  diferenca: number | null;
  ritmoRapido: boolean;
}

export interface CheckIn {
  inicio: string;
  fim: string;
  mes: string | null;
  pulo: TipoDePulo | null;
  pulosDoMes: TipoDePulo[];
  metas: (Omit<MetaDaSemana, "maximoPorDia"> & { porque: string | null; abaixoDoMinimo: boolean; noMes: { feito: number; normal: number } | null })[];
  dinheiro: DinheiroNoCheckIn[];
  medidas: MedidaNoCheckIn[];
  proximaSemana: { metas: Pick<MetaDaSemana, "titulo" | "unidade" | "normal" | "minimo">[]; minutosNormal: number; minutosMinimo: number } | null;
  /** Nulo até o check-in ser feito. */
  fechamento: { motivos: Motivo[]; proximaSemana: PlanoEscolhido } | null;
}

export type SituacaoDoRitmo = "Comecando" | "NoRitmo" | "Atencao" | "Rever";

export interface MetaNoRitmo {
  id: string;
  titulo: string;
  unidade: Unidade | null;
  divida: boolean;
  /** Nula em peso e medidas, que mostram só a distância. */
  situacao: SituacaoDoRitmo | null;
  /** Realizado ÷ esperado. Nulo antes do primeiro período fechado. */
  indice: number | null;
  realizado: number;
  esperado: number;
  periodos: number;
  /** Quando o plano vigente começa: pode ser no futuro, logo depois de replanejar. */
  inicio: string;
  prazo: string;
  prazoVencido: boolean;
  alcancada: boolean;
  pedeRevisao: boolean;
  mesSemValor: string | null;
  medidas: { medida: Medida; unidade: string; valorInicial: number; valorDesejado: number; atual: number; distancia: number }[];
}

export interface Ritmo {
  hoje: string;
  sequencia: number;
  /** As últimas semanas fechadas, da mais antiga para a mais nova. */
  pulos: TipoDePulo[];
  metas: MetaNoRitmo[];
}

export interface Saida {
  tipo: TipoDeSaida;
  normal: number | null;
  minimo: number | null;
  valorDesejado: number | null;
  porMes: number | null;
  acimaDoQueCabe: number | null;
  meses: number | null;
  prazo: string | null;
}

/** As saídas para quanto cabe por mês ou por semana. */
export interface Proposta {
  versao: number;
  /** Quando o plano novo começa. */
  inicio: string;
  unidade: Unidade | null;
  divida: boolean;
  periodos: number;
  realizado: number;
  media: number;
  combinado: number;
  guardado: number | null;
  /** No dinheiro, o que falta guardar ou o saldo da dívida. */
  falta: number | null;
  cabe: number;
  saidas: Saida[];
}
