"use client";

import { useRouter } from "next/navigation";
import { useState } from "react";
import { Carregando } from "@/components/Carregando";
import { ErroAoCarregar } from "@/components/ErroAoCarregar";
import { FluxoDaMeta } from "@/components/metas/FluxoDaMeta";
import { Topo } from "@/components/metas/Topo";
import { pulosIguais, Trilha } from "@/components/Trilha";
import { Titulo } from "@/components/Titulo";
import { api, useApi } from "@/lib/api";
import { erroQueImpede } from "@/lib/erros";
import { novaMeta, perguntasDe, planoDe, type Pergunta } from "@/lib/metas/rascunho";
import type { Ciclo, Meta, Metas } from "@/lib/tipos";
import { useEnvio } from "@/lib/useEnvio";

/** Dá um plano a uma meta do Radar. */
export function AtivarMeta({ id }: { id: string }) {
  const { data, error, mutate } = useApi<Metas>("goals", { revalidateOnFocus: false });
  const erro = erroQueImpede(error, data);
  if (erro)
    return (
      <>
        <Topo etapa="Do Radar" />
        <ErroAoCarregar erro={erro} tentarDeNovo={() => mutate()} />
      </>
    );
  if (!data) return <Carregando linhas={2} />;

  const meta = data.metas.find((m) => m.id === id && m.situacao === "Radar");
  if (!meta || data.vagas === 0)
    return (
      <>
        <Topo etapa="Do Radar" />
        <Titulo titulo={meta ? "Você já tem 5 metas em andamento" : "Esta meta não está no Radar"}>{meta ? "Ela continua guardada para quando abrir uma vaga." : "Ela pode já fazer parte do seu plano."}</Titulo>
      </>
    );
  return <Montagem meta={meta} ciclo={data.ciclo} aoAtivar={() => mutate()} />;
}

function Montagem({ meta: doRadar, ciclo, aoAtivar }: { meta: Meta; ciclo: Ciclo; aoAtivar: () => Promise<unknown> }) {
  const router = useRouter();
  const [meta, setMeta] = useState(() => ({ ...novaMeta(doRadar.area, doRadar.titulo, ciclo.fim, doRadar.id), porque: doRadar.porque ?? "" }));
  const [pergunta, setPergunta] = useState<Pergunta>(perguntasDe(meta)[0]);
  const { carregando, erro, enviar, limparErro } = useEnvio();

  async function ativar() {
    const ok = await enviar(async () => {
      // O porquê é texto da meta, não do plano. Vai antes: se só um dos dois der certo, a meta segue no Radar.
      if (meta.porque.trim() !== (doRadar.porque ?? "")) await api(`goals/${meta.id}`, "PUT", { titulo: meta.titulo, porque: meta.porque.trim() || null });
      await api(`goals/${meta.id}/activate`, "POST", planoDe(meta));
      return true;
    });
    if (!ok) return;
    router.replace("/");
    await aoAtivar();
  }

  const perguntas = perguntasDe(meta);
  const total = Math.max(perguntas.length, 5);
  return (
    <>
      <Topo etapa="Do Radar">
        <Trilha pulos={pulosIguais(total)} posicao={Math.max(0, perguntas.indexOf(pergunta))} rotulo={`Pergunta ${Math.max(0, perguntas.indexOf(pergunta)) + 1}`} className="mt-1" />
      </Topo>
      <FluxoDaMeta
        meta={meta}
        pergunta={pergunta}
        ciclo={ciclo}
        textoDoFim="Trazer para agora"
        enviando={carregando}
        recusa={erro ? (Object.values(erro.campos)[0]?.[0] ?? erro.message) : undefined}
        aoMudar={(nova) => (setMeta(nova), limparErro())}
        aoIr={setPergunta}
        aoVoltar={() => router.back()}
        aoTerminar={() => void ativar()}
      />
    </>
  );
}
