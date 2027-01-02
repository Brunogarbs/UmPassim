"use client";

import { useEffect, useRef, useState, type CSSProperties, type FormEvent } from "react";
import { mutate as atualizar } from "swr";
import { Aviso } from "@/components/Aviso";
import { Botao, LinkBotao, LinkDeTexto } from "@/components/Botao";
import { Carregando } from "@/components/Carregando";
import { ErroAoCarregar } from "@/components/ErroAoCarregar";
import { CampoDeNumero, Conta, Falta, Opcao, PuloDeAltura } from "@/components/metas/Pecas";
import { Topo } from "@/components/metas/Topo";
import { QuantoNoMes, type RespostaDoMes } from "@/components/semana/QuantoNoMes";
import { Titulo } from "@/components/Titulo";
import { pulosDasSemanas, pulosIguais, Trilha } from "@/components/Trilha";
import { api, useApi } from "@/lib/api";
import { erroQueImpede } from "@/lib/erros";
import { lerNumero, mascararDecimal, numero, tempo } from "@/lib/formato";
import { MEDIDAS } from "@/lib/metas/catalogo";
import { RITMO_RAPIDO } from "@/lib/metas/textos";
import { nomeDoMes } from "@/lib/semana/datas";
import { balanco, MOTIVOS, planoDaProxima, PULOS, resultado } from "@/lib/semana/textos";
import type { CheckIn, Motivo, PlanoEscolhido } from "@/lib/tipos";
import { useEnvio } from "@/lib/useEnvio";

export function FazerCheckIn({ semana }: { semana: string }) {
  const rota = `check-ins/${semana}`;
  const { data, error, mutate } = useApi<CheckIn>(rota, { revalidateOnFocus: false });
  const [feito, setFeito] = useState<CheckIn | null>(null);
  const [vez, setVez] = useState(0);

  // O Next guarda a tela escondida ao sair dela: quem volta recomeça, com o que já foi gravado.
  useEffect(
    () => () => {
      setFeito(null);
      setVez((v) => v + 1);
    },
    [],
  );

  if (feito) return <Resultado checkIn={feito} />;
  const erro = erroQueImpede(error, data);
  if (error?.codigo === "fora_do_check_in")
    return (
      <>
        <Topo etapa="Check-in" />
        <Titulo titulo="Esta semana não está aberta">O check-in abre no domingo e espera por você até o domingo seguinte. Depois, a semana se fecha sozinha, com tudo o que você marcou.</Titulo>
        <LinkBotao href="/" className="mt-auto">
          Ver o calendário
        </LinkBotao>
      </>
    );
  if (erro)
    return (
      <>
        <Topo etapa="Check-in" />
        <ErroAoCarregar erro={erro} tentarDeNovo={() => mutate()} />
      </>
    );
  if (!data) return <Carregando linhas={2} />;
  return (
    <Perguntas
      key={vez}
      checkIn={data}
      aoConcluir={(novo) => {
        setFeito(novo);
        void mutate(novo, { revalidate: false });
        void atualizar((chave) => typeof chave === "string" && /^(calendar\/|pace$)/.test(chave));
      }}
    />
  );
}

type Etapa = { tela: "motivo" } | { tela: "dinheiro"; indice: number } | { tela: "medidas" } | { tela: "proxima" };

function Perguntas({ checkIn, aoConcluir }: { checkIn: CheckIn; aoConcluir: (feito: CheckIn) => void }) {
  const { metas, dinheiro, medidas, proximaSemana, fechamento } = checkIn;
  const abaixo = metas.filter((m) => m.abaixoDoMinimo);
  const etapas: Etapa[] = [
    ...(abaixo.length ? [{ tela: "motivo" as const }] : []),
    ...dinheiro.map((_, indice) => ({ tela: "dinheiro" as const, indice })),
    ...(medidas.length ? [{ tela: "medidas" as const }] : []),
    ...(proximaSemana ? [{ tela: "proxima" as const }] : []),
  ];

  const [passo, setPasso] = useState(0);
  const [de, setDe] = useState("40px");
  const [motivos, setMotivos] = useState<Motivo[]>(fechamento?.motivos ?? []);
  const [guardado, setGuardado] = useState<Record<string, RespostaDoMes>>(() =>
    Object.fromEntries(dinheiro.map((d) => [d.id, { valor: d.valor, outro: d.valor !== null && ![0, d.normal, d.apertado].includes(d.valor) }])),
  );
  const [medido, setMedido] = useState<Record<string, string>>(() => Object.fromEntries(medidas.map((m) => [`${m.metaId}|${m.medida}`, m.valor === null ? "" : numero(m.valor).replace(".", "")])));
  const [proxima, setProxima] = useState<PlanoEscolhido>(fechamento?.proximaSemana ?? "Normal");
  const [falta, setFalta] = useState<string>();
  const { carregando, erro, enviar, limparErro } = useEnvio();

  const quadro = useRef<HTMLDivElement>(null);
  const mostrado = useRef(passo);
  useEffect(() => {
    if (mostrado.current === passo) return;
    mostrado.current = passo;
    window.scrollTo({ top: 0 });
    quadro.current?.focus({ preventScroll: true });
  }, [passo]);

  const indice = Math.min(passo, etapas.length - 1);
  const etapa = etapas[indice] as Etapa | undefined;
  const ultima = indice >= etapas.length - 1;

  function ir(novo: number) {
    setDe(novo > indice ? "40px" : "-40px");
    setFalta(undefined);
    limparErro();
    setPasso(novo);
  }

  async function continuar(e: FormEvent) {
    e.preventDefault();
    if (carregando) return;
    if (etapa?.tela === "dinheiro" && guardado[dinheiro[etapa.indice].id].valor === null)
      return setFalta(guardado[dinheiro[etapa.indice].id].outro ? "Preencha o valor." : "Escolha uma das respostas. Se não deu, tudo bem.");
    if (!ultima) return ir(indice + 1);

    const feito = await enviar(() =>
      api<CheckIn>("check-ins", "POST", {
        semana: checkIn.inicio,
        motivos,
        proximaSemana: proxima,
        guardado: dinheiro.map((d) => ({ metaId: d.id, valor: guardado[d.id].valor })),
        medicoes: medidas.map((m) => ({ metaId: m.metaId, medida: m.medida, valor: lerNumero(medido[`${m.metaId}|${m.medida}`]) })),
      }),
    );
    if (feito) aoConcluir(feito);
  }

  const mes = checkIn.mes && nomeDoMes(checkIn.mes);
  return (
    <>
      <Topo etapa={mes ? "Check-in da semana e do mês" : "Check-in da semana"}>
        <Trilha pulos={pulosIguais(Math.max(3, etapas.length + 1))} posicao={indice} rotulo={`Pergunta ${indice + 1} de ${Math.max(1, etapas.length)}`} className="mt-1" />
      </Topo>
      <form noValidate onSubmit={continuar} className="flex flex-1 flex-col gap-7">
        <div key={indice} ref={quadro} tabIndex={-1} className="pergunta flex flex-col gap-6 outline-none" style={{ "--de": de } as CSSProperties}>
          {!etapa && <Titulo titulo="Tudo pronto para fechar">Nenhuma pergunta desta vez.</Titulo>}
          {etapa?.tela === "motivo" && (
            <>
              <Titulo titulo="O que atrapalhou?">
                Ficou abaixo do mínimo: {new Intl.ListFormat("pt-BR").format(abaixo.map((m) => m.titulo))}. Marque o que fizer sentido, ou siga em frente.
              </Titulo>
              <div className="flex flex-wrap gap-2.5">
                {(Object.keys(MOTIVOS) as Motivo[]).map((m) => (
                  <Opcao key={m} escolhida={motivos.includes(m)} onClick={() => setMotivos(motivos.includes(m) ? motivos.filter((x) => x !== m) : [...motivos, m])}>
                    {MOTIVOS[m]}
                  </Opcao>
                ))}
              </div>
              <Porque metas={abaixo} />
              <LinkDeTexto href="/" className="-my-2 self-start">
                Fiz e esqueci de marcar
              </LinkDeTexto>
            </>
          )}
          {etapa?.tela === "dinheiro" && (
            <>
              <p className="text-[1.1875rem] leading-snug font-semibold break-words text-salvia">{dinheiro[etapa.indice].titulo}</p>
              <Titulo titulo={`Quanto ${dinheiro[etapa.indice].divida ? "pagou" : "guardou"} em ${mes}?`} />
              <QuantoNoMes
                meta={dinheiro[etapa.indice]}
                fechamento={checkIn.mes!}
                resposta={guardado[dinheiro[etapa.indice].id]}
                falta={falta}
                aoMudar={(r) => {
                  setFalta(undefined);
                  setGuardado({ ...guardado, [dinheiro[etapa.indice].id]: r });
                }}
              />
              {falta && !guardado[dinheiro[etapa.indice].id].outro && <Falta>{falta}</Falta>}
            </>
          )}
          {etapa?.tela === "medidas" && (
            <>
              <Titulo titulo="Medidas de hoje">Não mediu? Deixe em branco.</Titulo>
              {medidas.map((m) => {
                const chave = `${m.metaId}|${m.medida}`;
                return (
                  <div key={chave} className="flex flex-col gap-1.5">
                    <CampoDeNumero rotulo={MEDIDAS[m.medida]} depois={m.unidade} value={medido[chave]} onChange={(e) => setMedido({ ...medido, [chave]: mascararDecimal(e.target.value) })} />
                    <p className="text-muted-foreground">
                      Começou em {numero(m.valorInicial)}, quer {numero(m.valorDesejado)}
                    </p>
                  </div>
                );
              })}
            </>
          )}
          {etapa?.tela === "proxima" && proximaSemana && (
            <>
              <Titulo titulo="Como vai ser a próxima semana?">Tem viagem, prova ou muito trabalho? Escolha o mínimo desde já.</Titulo>
              <div className="flex flex-col gap-3">
                <Semana nome="Semana normal" altura={1} minutos={proximaSemana.minutosNormal} plano={planoDaProxima(proximaSemana, "Normal")} escolhida={proxima === "Normal"} aoEscolher={() => setProxima("Normal")} />
                <Semana nome="Semana difícil" altura={0.45} minutos={proximaSemana.minutosMinimo} plano={planoDaProxima(proximaSemana, "Minima")} escolhida={proxima === "Minima"} aoEscolher={() => setProxima("Minima")} />
              </div>
            </>
          )}
        </div>
        <div className="mt-auto flex flex-col gap-3 pt-2">
          {erro && <Aviso tom="atencao">{Object.values(erro.campos)[0]?.[0] ?? erro.message}</Aviso>}
          <Botao type="submit" carregando={carregando}>
            {ultima ? "Concluir" : etapa?.tela === "motivo" && !motivos.length ? "Seguir sem marcar" : "Continuar"}
          </Botao>
          {indice > 0 && (
            <Botao variant="link" size="sm" className="self-center" disabled={carregando} onClick={() => ir(indice - 1)}>
              Voltar
            </Botao>
          )}
        </div>
      </form>
    </>
  );
}

function Porque({ metas }: { metas: CheckIn["metas"] }) {
  const meta = metas.find((m) => m.porque);
  if (!meta) return null;
  return (
    <Conta>
      <p>Por que você começou</p>
      <p className="mt-1 text-[1.1875rem] leading-snug font-semibold break-words whitespace-pre-line">{meta.porque}</p>
    </Conta>
  );
}

function Semana({ nome, altura, minutos, plano, escolhida, aoEscolher }: { nome: string; altura: number; minutos: number; plano: string; escolhida: boolean; aoEscolher: () => void }) {
  return (
    <Opcao escolhida={escolhida} onClick={aoEscolher} className="items-start gap-4 rounded-3xl p-5 active:scale-[0.98]">
      <PuloDeAltura altura={altura} className={escolhida ? "text-mata [&_circle]:fill-white" : "text-salvia"} />
      <span className="flex min-w-0 flex-col gap-0.5">
        <span>{nome}</span>
        <span className="text-[1.625rem] leading-tight font-extrabold">{tempo(minutos)}</span>
        <span className="text-base leading-snug font-normal break-words">{plano}</span>
      </span>
    </Opcao>
  );
}

const ANTES_DO_ULTIMO_PULO = 750;

function Resultado({ checkIn }: { checkIn: CheckIn }) {
  const { pulosDoMes, pulo } = checkIn;
  const { titulo, texto } = resultado(checkIn);
  const [posicao, setPosicao] = useState(pulosDoMes.length - 1);
  const quadro = useRef<HTMLDivElement>(null);

  // A bolinha refaz o mês até a semana passada e só então dá o pulo desta.
  useEffect(() => {
    window.scrollTo({ top: 0 });
    quadro.current?.focus({ preventScroll: true });
    const ultimo = setTimeout(() => setPosicao(pulosDoMes.length), ANTES_DO_ULTIMO_PULO);
    return () => clearTimeout(ultimo);
  }, [pulosDoMes.length]);

  return (
    <>
      <Topo etapa="Check-in feito" />
      <div ref={quadro} tabIndex={-1} className="pergunta flex flex-1 flex-col gap-7 outline-none" style={{ "--de": "40px" } as CSSProperties}>
        {pulo && <Trilha pulos={pulosDasSemanas(pulosDoMes)} posicao={posicao} festa={pulo !== "Nenhum"} rotulo={`Suas semanas: ${pulosDoMes.map((p) => PULOS[p].replace("Semana ", "")).join(", ")}`} />}
        <div role="status">
          <Titulo titulo={titulo}>{texto}</Titulo>
        </div>
        <ul className="divide-y-2 border-y-2">
          {balanco(checkIn).map((linha, i) => (
            <li key={i} className="py-3.5">
              <p className="font-bold break-words">{linha.nome}</p>
              <p className="text-muted-foreground">{linha.texto}</p>
            </li>
          ))}
        </ul>
        {checkIn.medidas.some((m) => m.ritmoRapido) && <Conta>{RITMO_RAPIDO}</Conta>}
        <LinkBotao href="/" className="mt-auto">
          Voltar ao calendário
        </LinkBotao>
      </div>
    </>
  );
}
