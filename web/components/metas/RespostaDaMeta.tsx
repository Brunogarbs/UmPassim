"use client";

import { useId, useState } from "react";
import { Campo } from "@/components/Campo";
import { Titulo } from "@/components/Titulo";
import { Label } from "@/components/ui/label";
import { data, mascararDecimal, mascararInteiro, nomeDaUnidade, plural, reais } from "@/lib/formato";
import { AREAS, chegadasDe, maximoPorSemana, MEDIDAS, MEDIDAS_DO_CORPO, OBJETIVOS, TIPOS, tiposDa, TODAS_AS_AREAS, unidadeDe } from "@/lib/metas/catalogo";
import { trocarArea, trocarTipo, type MetaEmMontagem, type Pergunta } from "@/lib/metas/rascunho";
import { contaDaSemana, contaDasMedidas, contaDoDinheiro } from "@/lib/metas/textos";
import type { Ciclo, Medida, ObjetivoNoEsporte, Previa } from "@/lib/tipos";
import { CampoDeNumero, Combinado, Conta, Falta, MaisOuMenos, Opcao } from "./Pecas";

interface Props {
  meta: MetaEmMontagem;
  pergunta: Pergunta;
  ciclo: Ciclo;
  previa: Previa | undefined;
  atrasada: boolean;
  /** Mensagem da Api para um campo desta pergunta, depois de a pessoa tentar seguir. */
  faltaEm: (campo: string) => string | undefined;
  aoMudar: (meta: MetaEmMontagem) => void;
  /** Segue sozinho depois de uma escolha única. */
  aoEscolher: (meta: MetaEmMontagem) => void;
}

/** Uma pergunta sobre a meta e o jeito de responder a ela. */
export function RespostaDaMeta(props: Props) {
  const { meta, pergunta, faltaEm, aoMudar } = props;
  const mudar = (dados: Partial<MetaEmMontagem>) => aoMudar({ ...meta, ...dados });

  switch (pergunta) {
    case "tipo":
      return <Tipo {...props} />;
    case "valor":
      return (
        <>
          <Titulo titulo={meta.sub === "QuitarDivida" ? "Quanto você deve hoje?" : meta.sub === "Investir" ? "Quanto você quer ter investido?" : "Quanto você quer juntar?"} />
          <CampoDeNumero
            rotulo="Valor em reais"
            rotuloEscondido
            antes="R$"
            inputMode="numeric"
            value={meta.desejado}
            onChange={(e) => mudar({ desejado: mascararInteiro(e.target.value) })}
            erro={faltaEm("valorDesejado")}
          />
        </>
      );
    case "jaTem":
      return (
        <>
          <Titulo titulo={meta.sub === "Investir" ? "Quanto já tem investido?" : "Quanto já tem guardado?"}>Se está começando agora, siga sem preencher.</Titulo>
          <CampoDeNumero
            rotulo="Valor em reais"
            rotuloEscondido
            antes="R$"
            inputMode="numeric"
            value={meta.inicial}
            onChange={(e) => mudar({ inicial: mascararInteiro(e.target.value) })}
            erro={faltaEm("valorInicial")}
          />
        </>
      );
    case "juros":
      return (
        <>
          <Titulo titulo="Ela tem juros por mês?">Se não tem, ou você não sabe, siga sem preencher.</Titulo>
          <CampoDeNumero
            rotulo="Juros por mês, em por cento"
            rotuloEscondido
            depois="% ao mês"
            value={meta.juros}
            onChange={(e) => mudar({ juros: mascararDecimal(e.target.value) })}
            erro={faltaEm("jurosAoMes")}
          />
        </>
      );
    case "quais":
      return <QuaisMedidas meta={meta} mudar={mudar} falta={faltaEm("medidas")} />;
    case "medidas":
      return <HojeEDesejado meta={meta} mudar={mudar} faltaEm={faltaEm} />;
    case "esporte":
      return (
        <>
          <Titulo titulo="Qual esporte?" />
          <Campo nome="esporte" rotulo="Esporte" rotuloEscondido placeholder="Ex.: futebol, corrida, natação" maxLength={40} value={meta.esporte} onChange={(e) => mudar({ esporte: e.target.value })} erro={faltaEm("esporte")} />
        </>
      );
    case "objetivo":
      return <Objetivo meta={meta} mudar={mudar} falta={faltaEm("ondeQuerChegar")} />;
    case "total":
      return (
        <>
          <Titulo titulo={meta.sub === "Leitura" ? "Quantos livros você quer ler?" : "Quantas aulas tem o curso?"} />
          <CampoDeNumero
            rotulo={meta.sub === "Leitura" ? "Livros" : "Aulas"}
            rotuloEscondido
            depois={meta.sub === "Leitura" ? "livros" : "aulas"}
            inputMode="numeric"
            value={meta.total}
            onChange={(e) => mudar({ total: mascararInteiro(e.target.value, 4) })}
            erro={faltaEm("total")}
          />
        </>
      );
    case "chegada":
      return <Chegada meta={meta} mudar={mudar} falta={faltaEm("ondeQuerChegar")} />;
    case "prazo":
      return <Prazo {...props} mudar={mudar} />;
    case "ritmo":
      return <Ritmo {...props} mudar={mudar} />;
    case "parcela":
      return <Parcela {...props} mudar={mudar} />;
    case "porque":
      return <Porque meta={meta} mudar={mudar} falta={faltaEm("porque")} />;
  }
}

type ComMudar = { meta: MetaEmMontagem; mudar: (dados: Partial<MetaEmMontagem>) => void };

function Tipo({ meta, faltaEm, aoEscolher }: Props) {
  const falta = faltaEm("subcategoria");
  return (
    <>
      <Titulo titulo="Que tipo de meta é esta?" />
      <div className="flex flex-wrap gap-2.5">
        {tiposDa(meta.area).map((sub) => (
          <Opcao key={sub} escolhida={meta.sub === sub} onClick={() => aoEscolher(trocarTipo(meta, sub))}>
            {TIPOS[sub].nome}
          </Opcao>
        ))}
      </div>
      {falta && <Falta>{falta}</Falta>}
    </>
  );
}

/** Aparece na primeira pergunta: a pessoa pode ter escrito a meta na área errada. */
export function TrocarArea({ meta, aoMudar }: { meta: MetaEmMontagem; aoMudar: (meta: MetaEmMontagem) => void }) {
  const [aberta, setAberta] = useState(false);
  return (
    <div className="flex flex-col gap-2">
      <p className="flex flex-wrap items-center gap-x-2 text-muted-foreground">
        <span>
          Área: <strong className="font-semibold text-foreground">{AREAS[meta.area].nome}</strong>
        </span>
        <button type="button" aria-expanded={aberta} onClick={() => setAberta(!aberta)} className="min-h-11 px-1 font-semibold text-foreground underline underline-offset-4">
          {aberta ? "Fechar" : "Trocar área"}
        </button>
      </p>
      {aberta && (
        <div className="chegar flex flex-wrap gap-2">
          {TODAS_AS_AREAS.map((area) => (
            <Opcao
              key={area}
              escolhida={area === meta.area}
              className="min-h-11 px-4 py-1 text-base"
              onClick={() => {
                aoMudar(trocarArea(meta, area));
                setAberta(false);
              }}
            >
              {AREAS[area].nome}
            </Opcao>
          ))}
        </div>
      )}
    </div>
  );
}

function QuaisMedidas({ meta, mudar, falta }: ComMudar & { falta?: string }) {
  function alternar(medida: Medida) {
    const medidas = { ...meta.medidas };
    if (medidas[medida]) delete medidas[medida];
    else medidas[medida] = { hoje: "", desejado: "" };
    mudar({ medidas });
  }
  return (
    <>
      <Titulo titulo="Quais medidas você quer acompanhar?">Pode escolher mais de uma.</Titulo>
      <div className="flex flex-wrap gap-2.5">
        {MEDIDAS_DO_CORPO.map((medida) => (
          <Opcao key={medida} escolhida={!!meta.medidas[medida]} onClick={() => alternar(medida)}>
            {MEDIDAS[medida]}
          </Opcao>
        ))}
      </div>
      {falta && <Falta>{falta}</Falta>}
    </>
  );
}

function HojeEDesejado({ meta, mudar, faltaEm }: ComMudar & Pick<Props, "faltaEm">) {
  const peso = meta.sub === "Peso";
  const medidas = peso ? (["Peso"] as const) : MEDIDAS_DO_CORPO.filter((m) => meta.medidas[m]);
  return (
    <>
      <Titulo titulo={peso ? "Quanto você pesa hoje e aonde quer chegar?" : "Quanto é hoje e aonde quer chegar?"}>Só você vê estes números.</Titulo>
      {medidas.map((medida) => {
        const valores = meta.medidas[medida] ?? { hoje: "", desejado: "" };
        const campo = (nome: "hoje" | "desejado", rotulo: string) => (
          <CampoDeNumero
            rotulo={rotulo}
            aria-label={`${MEDIDAS[medida]}, ${rotulo.toLowerCase()}`}
            depois={peso ? "kg" : "cm"}
            value={valores[nome]}
            onChange={(e) => mudar({ medidas: { ...meta.medidas, [medida]: { ...valores, [nome]: mascararDecimal(e.target.value) } } })}
            erro={faltaEm(`medidas.${medida}.${nome}`)}
          />
        );
        return (
          <fieldset key={medida} className="min-w-0">
            <legend className={peso ? "sr-only" : "text-[1.1875rem] font-bold"}>{MEDIDAS[medida]}</legend>
            <div className="grid grid-cols-2 gap-5">
              {campo("hoje", "Hoje")}
              {campo("desejado", "Quero chegar em")}
            </div>
          </fieldset>
        );
      })}
    </>
  );
}

function Objetivo({ meta, mudar, falta }: ComMudar & { falta?: string }) {
  const { pergunta, exemplo } = OBJETIVOS[meta.objetivo];
  return (
    <>
      <Titulo titulo={meta.esporte.trim() ? `O que você quer com ${meta.esporte.trim()}?` : "O que você quer com ele?"} />
      <div className="flex flex-col items-start gap-2.5">
        {(Object.keys(OBJETIVOS) as ObjetivoNoEsporte[]).map((objetivo) => (
          <Opcao key={objetivo} escolhida={meta.objetivo === objetivo} onClick={() => objetivo !== meta.objetivo && mudar({ objetivo, chegada: "" })}>
            {OBJETIVOS[objetivo].nome}
          </Opcao>
        ))}
      </div>
      {pergunta ? (
        <Campo key={meta.objetivo} nome="chegada" rotulo={pergunta} placeholder={`Ex.: ${exemplo}`} maxLength={100} value={meta.chegada} onChange={(e) => mudar({ chegada: e.target.value })} erro={falta} className="chegar" />
      ) : (
        <p>Praticar já é a meta. Não precisa definir mais nada.</p>
      )}
    </>
  );
}

function Chegada({ meta, mudar, falta }: ComMudar & { falta?: string }) {
  const prontas = chegadasDe(meta.sub);
  const pronta = prontas.includes(meta.chegada);
  return (
    <>
      <Titulo titulo="Como você vai saber que chegou lá?" />
      <div className="flex flex-col items-start gap-2.5">
        {prontas.map((opcao) => (
          <Opcao key={opcao} escolhida={meta.chegada === opcao} onClick={() => mudar({ chegada: meta.chegada === opcao ? "" : opcao })}>
            {opcao}
          </Opcao>
        ))}
      </div>
      <Campo
        nome="chegada"
        rotulo="Ou escreva do seu jeito"
        placeholder="Quando…"
        maxLength={100}
        value={pronta ? "" : meta.chegada}
        onChange={(e) => mudar({ chegada: e.target.value })}
        erro={falta}
      />
    </>
  );
}

function Prazo({ meta, mudar, ciclo, previa, atrasada, faltaEm }: Props & ComMudar) {
  const noFimDoCiclo = meta.prazo === ciclo.fim;
  const [outra, setOutra] = useState(!noFimDoCiclo);
  const medicao = meta.sub === "Peso" || meta.sub === "Medidas";
  const mensal = medicao || TIPOS[meta.sub ?? "Treino"].area === "Financas";
  const duracao = mensal ? previa?.meses && plural(previa.meses, "mês", "meses") : previa?.semanas && plural(previa.semanas, "semana", "semanas");
  const medidas = previa ? contaDasMedidas(previa) : [];
  return (
    <>
      <Titulo titulo="Até quando?" />
      <div className="flex flex-wrap gap-2.5">
        <Opcao escolhida={!outra} onClick={() => (setOutra(false), mudar({ prazo: ciclo.fim }))}>
          Até o fim de {ciclo.titulo}
        </Opcao>
        <Opcao escolhida={outra} onClick={() => setOutra(true)}>
          Escolher a data
        </Opcao>
      </div>
      {outra && (
        <Campo
          nome="prazo"
          rotulo="Data"
          rotuloEscondido
          type="date"
          className="chegar"
          min={previa?.prazoMinimo ?? undefined}
          value={meta.prazo}
          onChange={(e) => mudar({ prazo: e.target.value })}
          erro={faltaEm("prazo")}
        />
      )}
      {!outra && faltaEm("prazo") && <Falta>{faltaEm("prazo")}</Falta>}
      {duracao && (
        <Conta atrasada={atrasada}>
          <p>
            São <strong className="font-bold">{duracao}</strong> até {data(meta.prazo)}.
          </p>
          {medidas.map(({ texto, cuidado }) => (
            <div key={texto} className="mt-2">
              <p>{texto}</p>
              {cuidado && <p className="mt-1 font-semibold">{cuidado}</p>}
            </div>
          ))}
          {medicao && <p className="mt-2">Você registra uma vez por mês. Nada entra na sua semana.</p>}
        </Conta>
      )}
    </>
  );
}

function Ritmo({ meta, mudar, previa, atrasada, faltaEm }: Props & ComMudar) {
  const unidade = unidadeDe(meta.sub);
  const maximo = maximoPorSemana(meta.sub);
  // O pulo cresce rápido no começo, onde cada unidade pesa mais.
  const altura = (valor: number) => Math.sqrt(valor / Math.max(7, meta.normal));
  const conta = previa && contaDaSemana(meta, previa);
  const falta = faltaEm("ritmoNormal") ?? faltaEm("ritmoMinimo");
  const valor = (quantos: number) => (
    <>
      <span key={quantos} className="quicar">
        {quantos}
      </span>{" "}
      {nomeDaUnidade(quantos, unidade)}
    </>
  );
  return (
    <>
      <Titulo titulo={meta.sub === "Leitura" ? "Quantos dias de leitura por semana?" : "Quanto cabe na sua semana?"} />
      <div className="divide-y-2 border-y-2">
        <Combinado
          nome="Semana normal"
          altura={altura(meta.normal)}
          controles={<MaisOuMenos rotulo="a semana normal" valor={meta.normal} minimo={1} maximo={maximo} aoMudar={(normal) => mudar({ normal, minimo: Math.min(meta.minimo, normal) })} />}
        >
          {valor(meta.normal)}
        </Combinado>
        <Combinado
          nome="Semana difícil"
          altura={altura(meta.minimo)}
          controles={<MaisOuMenos rotulo="a semana difícil" valor={meta.minimo} minimo={1} maximo={meta.normal} aoMudar={(minimo) => mudar({ minimo })} />}
        >
          {valor(meta.minimo)}
        </Combinado>
      </div>
      {falta && <Falta>{falta}</Falta>}
      {conta && (
        <Conta atrasada={atrasada}>
          <p>{conta}</p>
        </Conta>
      )}
    </>
  );
}

function Parcela({ meta, mudar, previa, atrasada, faltaEm }: Props & ComMudar) {
  const titulo = meta.sub === "QuitarDivida" ? "Quanto pagar por mês" : meta.sub === "Investir" ? "Quanto investir por mês" : "Quanto guardar por mês";
  const dinheiro = previa?.dinheiro;
  const falta = faltaEm("percentualApertado");
  return (
    <>
      <Titulo titulo={titulo}>Nem todo mês é igual. Por isso, são dois combinados.</Titulo>
      <div className="divide-y-2 border-y-2">
        <Combinado nome="Mês normal" altura={1}>
          {dinheiro ? reais(dinheiro.normal) : "…"}
        </Combinado>
        <Combinado
          nome="Mês apertado"
          altura={meta.percentual / 100}
          controles={
            <div role="group" aria-label="Quanto do mês normal" className="flex gap-2">
              {([60, 70] as const).map((percentual) => (
                <Opcao key={percentual} escolhida={meta.percentual === percentual} className="min-h-11 px-3.5 py-1 text-base" aria-label={`Mês apertado com ${percentual}% do normal`} onClick={() => mudar({ percentual })}>
                  {percentual}%
                </Opcao>
              ))}
            </div>
          }
        >
          {dinheiro ? (
            <span key={dinheiro.apertado} className="quicar">
              {reais(dinheiro.apertado)}
            </span>
          ) : (
            "…"
          )}
        </Combinado>
      </div>
      {falta && <Falta>{falta}</Falta>}
      {dinheiro && (
        <Conta atrasada={atrasada}>
          <p>{contaDoDinheiro(meta.sub, previa)}</p>
        </Conta>
      )}
    </>
  );
}

function Porque({ meta, mudar, falta }: ComMudar & { falta?: string }) {
  const id = useId();
  return (
    <>
      <Titulo titulo="Por que isso importa para você?">A gente te lembra disso na semana difícil.</Titulo>
      <div className="flex flex-col gap-1">
        <Label htmlFor={id} className="sr-only">
          Por que isso importa
        </Label>
        <textarea
          id={id}
          rows={3}
          maxLength={500}
          placeholder="Porque…"
          value={meta.porque}
          onChange={(e) => mudar({ porque: e.target.value })}
          className="field-sizing-content min-h-24 w-full resize-none border-b-[3px] border-input bg-transparent py-2 text-[1.3125rem] font-semibold caret-pessego outline-none placeholder:font-normal placeholder:text-muted-foreground focus:border-pessego"
        />
        {falta && <Falta>{falta}</Falta>}
      </div>
    </>
  );
}
