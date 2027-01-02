"use client";

import { useEffect, useRef, useState, type CSSProperties, type FormEvent } from "react";
import useSWR, { mutate as atualizar } from "swr";
import { Aviso } from "@/components/Aviso";
import { Botao, LinkBotao, LinkDeTexto } from "@/components/Botao";
import { Carregando } from "@/components/Carregando";
import { ErroAoCarregar } from "@/components/ErroAoCarregar";
import { BotaoRedondo, CampoDeNumero, Falta, MaisOuMenos, Opcao, PuloDeAltura } from "@/components/metas/Pecas";
import { Topo } from "@/components/metas/Topo";
import { Titulo } from "@/components/Titulo";
import { pulosIguais, Trilha } from "@/components/Trilha";
import { api, useApi } from "@/lib/api";
import { erroQueImpede, type ErroDaApi } from "@/lib/erros";
import { lerNumero, mascararInteiro, quantidade } from "@/lib/formato";
import { ateAqui, quandoComeca, textoDaSaida } from "@/lib/ritmo/textos";
import type { Meta, Metas, Proposta, Saida, TipoDeSaida } from "@/lib/tipos";
import { useEnvio } from "@/lib/useEnvio";
import { cn } from "@/lib/utils";

const ETAPA = "Mudar o plano";

export function Replanejar({ id }: { id: string }) {
  const { data, error, mutate } = useApi<Metas>("goals", { revalidateOnFocus: false });
  const [feito, setFeito] = useState<Escolhida | null>(null);
  const [vez, setVez] = useState(0);

  // O Next guarda a tela escondida ao sair dela: quem volta encontra a pergunta de novo, com o plano de agora.
  useEffect(
    () => () => {
      setFeito(null);
      setVez((v) => v + 1);
    },
    [],
  );

  if (feito) return <Pronto {...feito} />;
  const erro = erroQueImpede(error, data);
  if (erro)
    return (
      <>
        <Topo etapa={ETAPA} />
        <ErroAoCarregar erro={erro} tentarDeNovo={() => mutate()} />
      </>
    );
  if (!data) return <Carregando linhas={2} />;

  const meta = data.metas.find((m) => m.id === id && m.situacao === "Ativa");
  if (!meta || (!meta.plano!.unidade && meta.plano!.parcela === null))
    return (
      <>
        <Topo etapa={ETAPA} />
        <Titulo titulo="Esta meta não tem plano para mudar">Só uma meta semanal ou de dinheiro em andamento pode mudar de plano.</Titulo>
        <LinkBotao href="/" className="mt-auto">
          Ver minhas metas
        </LinkBotao>
      </>
    );
  return <Escolha key={vez} meta={meta} aoConcluir={setFeito} />;
}

interface Escolhida {
  meta: Meta;
  proposta: Proposta;
  saida: Saida;
}

const ESPERA = 250;
const PASSO = 100;

const propor = ([rota, cabe]: [string, number | null, number]) => api<Proposta>(rota, "POST", { cabe });

function Escolha({ meta, aoConcluir }: { meta: Meta; aoConcluir: (escolhida: Escolhida) => void }) {
  // Nulo até a pessoa mexer: vale a sugestão da Api.
  const [texto, setTexto] = useState<string | null>(null);
  const [escolhida, setEscolhida] = useState<TipoDeSaida>();
  const [falta, setFalta] = useState(false);
  const { carregando, erro: recusa, enviar, limparErro } = useEnvio();

  const dito = texto === null ? null : lerNumero(texto);
  const vazio = texto !== null && !dito;
  const [assentado, setAssentado] = useState(dito);
  useEffect(() => {
    const espera = setTimeout(() => !vazio && setAssentado(dito), ESPERA);
    return () => clearTimeout(espera);
  }, [dito, vazio]);

  const { data: proposta, error, isLoading, mutate } = useSWR<Proposta, ErroDaApi>([`goals/${meta.id}/replan/preview`, assentado, meta.plano!.versao], propor, {
    keepPreviousData: true,
    revalidateOnFocus: false,
  });

  if (error && (!proposta || error.codigo))
    return (
      <>
        <Topo etapa={ETAPA} />
        {error.codigo === "mes_sem_valor" ? (
          <>
            <Titulo titulo="Falta contar um mês">{error.message}</Titulo>
            <LinkBotao href={`/metas/${meta.id}`} className="mt-auto">
              Contar quanto foi
            </LinkBotao>
          </>
        ) : error.codigo === "meta_ja_alcancada" ? (
          <>
            <Titulo titulo="Você já chegou lá">{error.message} Não há plano para mudar.</Titulo>
            <LinkBotao href="/" className="mt-auto">
              Ver minhas metas
            </LinkBotao>
          </>
        ) : (
          <ErroAoCarregar erro={error} tentarDeNovo={() => mutate()} />
        )}
      </>
    );
  if (!proposta) return <Carregando linhas={2} />;

  const { unidade, saidas, combinado } = proposta;
  const cabe = texto === null ? proposta.cabe : (dito ?? 0);
  const atrasada = isLoading || vazio || (texto !== null && assentado !== dito);
  const saida = saidas.find((s) => s.tipo === escolhida);

  function mudar(valor: string) {
    setTexto(valor);
    setFalta(false);
    limparErro();
  }

  async function usar(e: FormEvent) {
    e.preventDefault();
    if (carregando || atrasada) return;
    if (!saida) return setFalta(true);
    const nova = await enviar(() => api<Meta>(`goals/${meta.id}/plans`, "POST", { versao: proposta!.versao, saida: saida.tipo, cabe: proposta!.cabe }));
    if (!nova) return;
    aoConcluir({ meta: nova, proposta: proposta!, saida });
    void atualizar((chave) => typeof chave === "string" && /^(calendar\/|goals|pace$|check-ins\/)/.test(chave));
  }

  return (
    <>
      <Topo etapa={ETAPA} />
      <form noValidate onSubmit={usar} className="pergunta flex flex-1 flex-col gap-7" style={{ "--de": "40px" } as CSSProperties}>
        <Titulo titulo={`${meta.titulo}: vamos ajustar`}>{ateAqui(proposta)}</Titulo>

        {unidade === null ? (
          <div>
            <p aria-hidden className="text-[1.1875rem] font-bold">
              Quanto cabe por mês de agora em diante?
            </p>
            <div className="mt-3 flex items-start gap-3">
              <CampoDeNumero
                rotulo="Quanto cabe por mês"
                rotuloEscondido
                className="flex-1"
                antes="R$"
                inputMode="numeric"
                value={texto ?? mascararInteiro(String(Math.trunc(cabe)))}
                onChange={(e) => mudar(mascararInteiro(e.target.value))}
                erro={vazio && falta ? "Preencha quanto cabe." : undefined}
              />
              <div className="flex gap-2 pt-3">
                <BotaoRedondo rotulo="Cem reais a menos" desligado={cabe <= PASSO} onClick={() => mudar(mascararInteiro(String(cabe - PASSO)))} d="M4 10H16" />
                <BotaoRedondo rotulo="Cem reais a mais" onClick={() => mudar(mascararInteiro(String(cabe + PASSO)))} d="M4 10H16M10 4V16" />
              </div>
            </div>
          </div>
        ) : (
          combinado > 1 && (
            <div className="flex flex-col gap-3">
              <p className="text-[1.1875rem] font-bold">Quanto cabe por semana de agora em diante?</p>
              <div className="flex items-center gap-4">
                <PuloDeAltura altura={cabe / combinado} className="text-salvia" />
                <p aria-live="polite" className="flex-1 text-[1.625rem] leading-tight font-extrabold">
                  <span key={cabe} className="quicar">
                    {quantidade(cabe, unidade)}
                  </span>
                </p>
                <MaisOuMenos rotulo="quanto cabe" valor={cabe} minimo={1} maximo={combinado - 1} aoMudar={(v) => mudar(String(v))} />
              </div>
            </div>
          )
        )}

        <div className="flex flex-col gap-3">
          <p className="text-[1.1875rem] font-bold">{saidas.length === 1 ? "A saída que cabe" : "Qual saída faz mais sentido?"}</p>
          {saidas.length === 0 && <p>Com este valor, a conta não fecha em 30 anos ou não cobre os juros do mês. Tente um pouco mais.</p>}
          <div className={cn("flex flex-col gap-3 transition-opacity", atrasada && "opacity-60")}>
            {saidas.map((s) => {
              const { nome, resultado, detalhe } = textoDaSaida(s, proposta);
              return (
                <Opcao
                  key={s.tipo}
                  escolhida={s.tipo === escolhida}
                  onClick={() => (setEscolhida(s.tipo), setFalta(false), limparErro())}
                  className="chegar flex-col items-start gap-0.5 rounded-3xl p-5 active:scale-[0.98]"
                >
                  <span>{nome}</span>
                  <span className="text-[1.4375rem] leading-tight font-extrabold">{resultado}</span>
                  <span className="text-base leading-snug font-normal">{detalhe}</span>
                </Opcao>
              );
            })}
          </div>
          {falta && !vazio && !saida && <Falta>Escolha uma saída.</Falta>}
        </div>

        <div className="mt-auto flex flex-col gap-3">
          <p>
            O que você já fez continua no histórico.{" "}
            {escolhida === "GuardarNoRadar" ? `A meta sai do calendário na ${quandoComeca(proposta)}.` : `O plano novo começa ${unidade ? "na" : "em"} ${quandoComeca(proposta)}.`}
          </p>
          {recusa && (
            <Aviso tom="atencao">
              {Object.values(recusa.campos)[0]?.[0] ?? recusa.message}
              {recusa.codigo === "plano_mudou" && (
                <>
                  {" "}
                  <LinkDeTexto href={`/metas/${meta.id}`}>Ver a meta</LinkDeTexto>
                </>
              )}
            </Aviso>
          )}
          {saidas.length > 0 && (
            <Botao type="submit" carregando={carregando}>
              {escolhida === "GuardarNoRadar" ? "Guardar no Radar" : "Usar este plano"}
            </Botao>
          )}
        </div>
      </form>
    </>
  );
}

function Pronto({ meta, proposta, saida }: Escolhida) {
  const noRadar = saida.tipo === "GuardarNoRadar";
  const [posicao, setPosicao] = useState(0);
  const quadro = useRef<HTMLDivElement>(null);
  useEffect(() => {
    window.scrollTo({ top: 0 });
    quadro.current?.focus({ preventScroll: true });
    const partida = setTimeout(() => setPosicao(3), 350);
    return () => clearTimeout(partida);
  }, []);

  const { resultado, detalhe } = textoDaSaida(saida, proposta);
  return (
    <>
      <Topo etapa={noRadar ? "No Radar" : "Plano novo"} />
      <div ref={quadro} tabIndex={-1} className="pergunta flex flex-1 flex-col gap-7 outline-none" style={{ "--de": "40px" } as CSSProperties}>
        {!noRadar && <Trilha pulos={pulosIguais(3)} posicao={posicao} rotulo="Plano novo pronto" />}
        <div role="status">
          <Titulo titulo={noRadar ? "Guardada no Radar" : `Plano acertado para ${proposta.unidade ? "segunda" : quandoComeca(proposta)}`}>
            {noRadar ? `${meta.titulo} espera por você, com tudo o que já foi feito. Abriu uma vaga para outra meta.` : `${meta.titulo}: a conta recomeça agora, sem nada para compensar.`}
          </Titulo>
        </div>
        {!noRadar && (
          <div className="border-y-2 py-4">
            <p className="text-[1.4375rem] leading-tight font-extrabold">{resultado}</p>
            <p className="mt-1">{detalhe}</p>
          </div>
        )}
        <div className="mt-auto flex flex-col items-center gap-3">
          <LinkBotao href="/ritmo" className="self-stretch">
            Ver seu ritmo
          </LinkBotao>
          <LinkDeTexto href="/">Voltar ao início</LinkDeTexto>
        </div>
      </div>
    </>
  );
}
