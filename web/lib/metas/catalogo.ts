import type { Area, Medida, ObjetivoNoEsporte, Subcategoria, Unidade } from "@/lib/tipos";

// Nomes, exemplos e sugestões de resposta da tela. O que cada tipo exige e calcula é regra da Api.

export const AREAS: Record<Area, { nome: string; exemplo: string }> = {
  Financas: { nome: "Finanças", exemplo: "quitar o cartão" },
  Corpo: { nome: "Corpo", exemplo: "correr 5 km" },
  EstudoECrescimento: { nome: "Estudo e crescimento", exemplo: "terminar um curso" },
  Carreira: { nome: "Carreira", exemplo: "mudar de cargo" },
  Mente: { nome: "Mente", exemplo: "dormir melhor" },
  Relacionamentos: { nome: "Relacionamentos", exemplo: "ver mais a família" },
  Casa: { nome: "Casa", exemplo: "arrumar o quarto" },
  Lazer: { nome: "Lazer", exemplo: "viajar nas férias" },
};

export const TODAS_AS_AREAS = Object.keys(AREAS) as Area[];

interface Tipo {
  area: Area;
  nome: string;
  unidade?: Unidade;
  /** Respostas prontas para "como você vai saber que chegou lá?". */
  chegadas?: string[];
}

const CONSTANCIA = "Só quero manter a constância";

export const TIPOS: Record<Subcategoria, Tipo> = {
  JuntarDinheiro: { area: "Financas", nome: "Juntar dinheiro" },
  QuitarDivida: { area: "Financas", nome: "Quitar dívida" },
  Investir: { area: "Financas", nome: "Investir" },
  Treino: { area: "Corpo", nome: "Treino", unidade: "Treino" },
  Esporte: { area: "Corpo", nome: "Esporte", unidade: "Treino" },
  Peso: { area: "Corpo", nome: "Peso" },
  Medidas: { area: "Corpo", nome: "Medidas" },
  Leitura: { area: "EstudoECrescimento", nome: "Leitura", unidade: "Dia" },
  Idioma: {
    area: "EstudoECrescimento",
    nome: "Idioma",
    unidade: "Hora",
    chegadas: ["Conversar 15 minutos sem travar", "Subir de nível em uma prova", "Terminar um curso", CONSTANCIA],
  },
  Curso: { area: "EstudoECrescimento", nome: "Curso", unidade: "Aula" },
  Faculdade: { area: "EstudoECrescimento", nome: "Faculdade", unidade: "Hora", chegadas: ["Passar em todas as matérias", "Entregar o TCC", "Melhorar minha média"] },
  ProvaOuConcurso: {
    area: "EstudoECrescimento",
    nome: "Prova ou concurso",
    unidade: "Hora",
    chegadas: ["Ser aprovado", "Tirar a nota de que preciso", "Estudar todo o conteúdo"],
  },
  AprenderHabilidade: {
    area: "Carreira",
    nome: "Aprender uma habilidade",
    unidade: "Hora",
    chegadas: ["Usar no meu trabalho", "Concluir um curso", "Terminar um projeto", CONSTANCIA],
  },
  CrescerOndeEstou: { area: "Carreira", nome: "Crescer onde estou", unidade: "Hora", chegadas: ["Ser promovido", "Ter um aumento", "Assumir mais responsabilidade"] },
  NovoEmprego: { area: "Carreira", nome: "Novo emprego", unidade: "Candidatura", chegadas: ["Receber uma proposta", "Mudar de emprego", "Mudar de profissão"] },
  NegocioProprio: { area: "Carreira", nome: "Negócio próprio", unidade: "Hora", chegadas: ["Abrir o negócio", "Conseguir os primeiros clientes", "Viver dessa renda"] },
  CertificadoOuRegistro: {
    area: "Carreira",
    nome: "Certificado ou registro",
    unidade: "Hora",
    chegadas: ["Ser aprovado na prova", "Concluir a formação", "Tirar meu registro profissional"],
  },
};

const CHEGADAS_LIVRES = ["Quando eu terminar algo concreto", "Quando eu bater um número", CONSTANCIA];

export const tiposDa = (area: Area) => (Object.keys(TIPOS) as Subcategoria[]).filter((s) => TIPOS[s].area === area);

export const unidadeDe = (sub: Subcategoria | null): Unidade => (sub && TIPOS[sub].unidade) || "Vez";

export const chegadasDe = (sub: Subcategoria | null) => (sub ? (TIPOS[sub].chegadas ?? []) : CHEGADAS_LIVRES);

/** Até onde vai o botão de mais. Quem recusa de verdade é a Api. */
export const maximoPorSemana = (sub: Subcategoria | null) => (sub && ["Treino", "Dia"].includes(TIPOS[sub].unidade ?? "") ? 7 : 40);

export const MEDIDAS: Record<Medida, string> = {
  Peso: "Peso",
  Cintura: "Cintura",
  Quadril: "Quadril",
  Braco: "Braço",
  Coxa: "Coxa",
  Peito: "Peito",
  Livros: "Livros",
  Aulas: "Aulas",
};

export const MEDIDAS_DO_CORPO: Medida[] = ["Cintura", "Quadril", "Braco", "Coxa", "Peito"];

export const OBJETIVOS: Record<ObjetivoNoEsporte, { nome: string; pergunta?: string; exemplo?: string }> = {
  Praticar: { nome: "Praticar toda semana" },
  AlcancarMarca: { nome: "Alcançar uma marca", pergunta: "Qual marca?", exemplo: "5 km sem parar" },
  ParticiparDeEvento: { nome: "Participar de um evento", pergunta: "Qual evento?", exemplo: "torneio do bairro" },
};

export function nomeDoTipo(area: Area, sub: Subcategoria | null) {
  return sub ? `${AREAS[area].nome}: ${TIPOS[sub].nome.toLowerCase()}` : AREAS[area].nome;
}
