"use client";

import { useEffect, useRef, useState, type CSSProperties } from "react";
import { Aviso } from "@/components/Aviso";
import { Botao } from "@/components/Botao";
import { mensagemDe } from "@/lib/erros";
import { perguntaDoCampo, perguntasDe, type MetaEmMontagem, type Pergunta } from "@/lib/metas/rascunho";
import { usePrevia } from "@/lib/metas/usePrevia";
import type { Ciclo } from "@/lib/tipos";
import { RespostaDaMeta, TrocarArea } from "./RespostaDaMeta";

/** As perguntas que mexem em algo que a Api confere. As outras seguem na hora. */
const CONFERIDAS: Pergunta[] = ["tipo", "valor", "jaTem", "juros", "quais", "medidas", "total", "prazo", "ritmo", "parcela"];

interface Props {
  meta: MetaEmMontagem;
  pergunta: Pergunta;
  ciclo: Ciclo;
  /** Na edição, o botão principal volta para o resumo em vez de passar por todas as perguntas. */
  editando?: boolean;
  textoDoFim: string;
  enviando?: boolean;
  /** Recusa da Api ao gravar. */
  recusa?: string;
  aoMudar: (meta: MetaEmMontagem) => void;
  aoIr: (pergunta: Pergunta) => void;
  aoVoltar: () => void;
  aoTerminar: () => void;
}

/** As perguntas de uma meta, uma por vez. */
export function FluxoDaMeta({ meta, pergunta: pedida, ciclo, editando = false, textoDoFim, enviando = false, recusa, aoMudar, aoIr, aoVoltar, aoTerminar }: Props) {
  const perguntas = perguntasDe(meta);
  const indice = Math.max(0, perguntas.indexOf(pedida));
  const pergunta = perguntas[indice];

  const { previas, atrasada, conferir } = usePrevia([meta]);
  const previa = previas?.metas[0];
  const [faltas, setFaltas] = useState<{ campo: string; mensagem: string }[]>([]);
  const [conferindo, setConferindo] = useState(false);
  const [falha, setFalha] = useState<string>();
  const [de, setDe] = useState("40px");
  const quadro = useRef<HTMLDivElement>(null);

  // Cada pergunta é uma tela nova: começa do alto, com o foco no campo ou no título.
  const primeira = useRef(true);
  useEffect(() => {
    if (primeira.current) {
      primeira.current = false;
      return;
    }
    window.scrollTo({ top: 0 });
    const campo = quadro.current?.querySelector<HTMLElement>("input:not([type=date]), textarea");
    const temOpcoes = quadro.current?.querySelector("[aria-pressed]");
    (campo && !temOpcoes ? campo : quadro.current)?.focus({ preventScroll: true });
  }, [pergunta, meta.id]);

  // Falta algo: o foco vai para o campo que pede a resposta.
  useEffect(() => {
    if (faltas.length) quadro.current?.querySelector<HTMLElement>("[aria-invalid=true]")?.focus();
  }, [faltas]);

  function ir(nova: Pergunta, sentido: "frente" | "tras") {
    setDe(sentido === "frente" ? "40px" : "-40px");
    setFaltas([]);
    setFalha(undefined);
    aoIr(nova);
  }

  function mudar(nova: MetaEmMontagem) {
    setFaltas([]);
    setFalha(undefined);
    aoMudar(nova);
  }

  function escolher(nova: MetaEmMontagem) {
    mudar(nova);
    const seguintes = perguntasDe(nova);
    ir(seguintes[seguintes.indexOf(pergunta) + 1], "frente");
  }

  async function continuar(e: React.FormEvent) {
    e.preventDefault();
    if (conferindo || enviando) return;
    const ultima = indice === perguntas.length - 1 && pergunta !== "tipo";
    if (!CONFERIDAS.includes(pergunta) && !ultima && !editando) return ir(perguntas[indice + 1], "frente");

    setConferindo(true);
    setFalha(undefined);
    try {
      const { pendencias } = (await conferir()).metas[0];
      const daqui = pendencias.filter((p) => perguntaDoCampo(p.campo) === pergunta);
      if (daqui.length) return setFaltas(daqui);
      if (!ultima && !editando) return ir(perguntas[indice + 1], "frente");
      // Mudar uma resposta pode ter deixado outra para trás.
      const resta = pendencias[0] && perguntaDoCampo(pendencias[0].campo);
      if (resta && perguntas.includes(resta)) return ir(resta, perguntas.indexOf(resta) < indice ? "tras" : "frente");
      aoTerminar();
    } catch (erro) {
      setFalha(mensagemDe(erro));
    } finally {
      setConferindo(false);
    }
  }

  const problema = falha ?? recusa;
  return (
    <form noValidate onSubmit={continuar} className="flex flex-1 flex-col gap-7">
      <div key={`${meta.id}-${pergunta}`} ref={quadro} tabIndex={-1} className="pergunta flex flex-col gap-6 outline-none" style={{ "--de": de } as CSSProperties}>
        <div className="flex flex-col gap-1">
          <p className="text-[1.1875rem] leading-snug font-semibold break-words text-salvia">{meta.titulo}</p>
          {indice === 0 && !meta.tipoFixo && <TrocarArea meta={meta} aoMudar={mudar} />}
        </div>
        <RespostaDaMeta
          meta={meta}
          pergunta={pergunta}
          ciclo={ciclo}
          previa={previa}
          atrasada={atrasada}
          faltaEm={(campo) => faltas.find((f) => f.campo === campo)?.mensagem}
          aoMudar={mudar}
          aoEscolher={escolher}
        />
      </div>
      <div className="mt-auto flex flex-col gap-3 pt-2">
        {problema && <Aviso tom="atencao">{problema}</Aviso>}
        <Botao type="submit" carregando={conferindo || enviando}>
          {editando ? "Salvar e voltar" : indice === perguntas.length - 1 && pergunta !== "tipo" ? textoDoFim : "Continuar"}
        </Botao>
        <Botao variant="link" size="sm" className="self-center" disabled={enviando} onClick={() => (indice > 0 ? ir(perguntas[indice - 1], "tras") : aoVoltar())}>
          Voltar
        </Botao>
      </div>
    </form>
  );
}
