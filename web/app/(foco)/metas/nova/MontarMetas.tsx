"use client";

import { useEffect, useState } from "react";
import { mutate as atualizar } from "swr";
import { Carregando } from "@/components/Carregando";
import { ErroAoCarregar } from "@/components/ErroAoCarregar";
import { pulosIguais, Trilha } from "@/components/Trilha";
import { FluxoDaMeta } from "@/components/metas/FluxoDaMeta";
import { Topo } from "@/components/metas/Topo";
import { api, useApi } from "@/lib/api";
import { erroQueImpede } from "@/lib/erros";
import { TODAS_AS_AREAS } from "@/lib/metas/catalogo";
import { apagarRascunho, guardarRascunho, lerRascunho } from "@/lib/metas/guardado";
import { pedidoDe, perguntasDe, posicaoNaTrilha, RASCUNHO_VAZIO, type Passo, type Rascunho } from "@/lib/metas/rascunho";
import type { Metas, Usuario } from "@/lib/tipos";
import { useEnvio } from "@/lib/useEnvio";
import { Areas } from "./Areas";
import { Conferir } from "./Conferir";
import { Lista } from "./Lista";
import { Pronto } from "./Pronto";

const ETAPAS = { areas: "Áreas da vida", lista: "Suas metas", resumo: "Conferir" };

export function MontarMetas() {
  const eu = useApi<Usuario>("me", { revalidateOnFocus: false });
  const metas = useApi<Metas>("goals", { revalidateOnFocus: false });
  const erro = erroQueImpede(eu.error, eu.data) ?? erroQueImpede(metas.error, metas.data);
  if (erro)
    return (
      <>
        <Topo etapa="Suas metas" />
        <ErroAoCarregar erro={erro} tentarDeNovo={() => void Promise.all([eu.mutate(), metas.mutate()])} />
      </>
    );
  if (!eu.data || !metas.data) return <Carregando linhas={2} />;
  return <Montagem usuarioId={eu.data.id} situacao={metas.data} />;
}

function Montagem({ usuarioId, situacao }: { usuarioId: string; situacao: Metas }) {
  const [rascunho, setRascunho] = useState(() => lerRascunho(usuarioId));
  // Congelada ao concluir: depois disso a situação nova já conta as metas criadas.
  const [criadas, setCriadas] = useState<(Rascunho & { primeiras: boolean }) | null>(null);
  const { carregando, erro, enviar, limparErro } = useEnvio();
  const { ciclo, vagas } = situacao;
  const primeiras = situacao.metas.length === 0;

  useEffect(() => {
    if (criadas || rascunho === RASCUNHO_VAZIO) return;
    guardarRascunho(usuarioId, rascunho);
  }, [usuarioId, rascunho, criadas]);

  // O Next guarda a tela escondida ao sair dela: quem volta depois de concluir começa outra montagem.
  useEffect(() => {
    if (!criadas) return;
    return () => {
      setCriadas(null);
      setRascunho(RASCUNHO_VAZIO);
    };
  }, [criadas]);

  const { metas, passo } = rascunho;
  const mudar = (dados: Partial<Rascunho>) => setRascunho((r) => ({ ...r, ...dados }));

  function ir(novo: Passo, dados: Partial<Rascunho> = {}) {
    limparErro();
    mudar({ ...dados, passo: novo });
    window.scrollTo({ top: 0 });
  }

  const irParaMeta = (indice: number, ordem = metas) => ir({ tela: "meta", indice, pergunta: perguntasDe(ordem[indice])[0], editando: false }, { metas: ordem });

  async function concluir() {
    const ok = await enviar(async () => {
      if (!ciclo.iniciado) await api("cycles", "POST");
      await api("goals", "POST", pedidoDe(rascunho));
      return true;
    });
    if (!ok) return;
    setCriadas({ ...rascunho, primeiras });
    apagarRascunho();
    window.scrollTo({ top: 0 });
    void atualizar("goals");
  }

  const total = 3 + Math.max(metas.length, 1);
  const etapa = criadas ? "Tudo certo" : passo.tela === "meta" ? `Meta ${passo.indice + 1} de ${metas.length}` : ETAPAS[passo.tela];
  return (
    <>
      <Topo etapa={etapa}>
        <Trilha pulos={pulosIguais(total)} posicao={criadas ? total : Math.min(posicaoNaTrilha(rascunho), total - 1)} rotulo={etapa} className="mt-1" />
      </Topo>
      {criadas ? (
        <Pronto criadas={criadas} primeiraSemana={situacao.primeiraSemana} primeiras={criadas.primeiras} />
      ) : passo.tela === "areas" ? (
        <Areas ano={ciclo.titulo} escolhidas={rascunho.areas} aoMudar={(areas) => mudar({ areas })} aoSeguir={() => ir({ tela: "lista" })} />
      ) : passo.tela === "lista" ? (
        <Lista
          rascunho={rascunho}
          vagas={vagas}
          maximo={situacao.maximoDeAtivas}
          prazo={ciclo.fim}
          aoMudar={mudar}
          aoVoltar={() => ir({ tela: "areas" })}
          aoSeguir={(final) => {
            const ordem = [...final.metas].sort((a, b) => TODAS_AS_AREAS.indexOf(a.area) - TODAS_AS_AREAS.indexOf(b.area));
            mudar(final);
            if (ordem.length) irParaMeta(0, ordem);
            else ir({ tela: "resumo" });
          }}
        />
      ) : passo.tela === "meta" ? (
        <FluxoDaMeta
          key={metas[passo.indice].id}
          meta={metas[passo.indice]}
          pergunta={passo.pergunta}
          ciclo={ciclo}
          editando={passo.editando}
          textoDoFim={passo.indice < metas.length - 1 ? "Próxima meta" : "Conferir meu plano"}
          aoMudar={(nova) => setRascunho((r) => ({ ...r, metas: r.metas.map((m) => (m.id === nova.id ? nova : m)) }))}
          aoIr={(pergunta) => mudar({ passo: { ...passo, pergunta } })}
          aoVoltar={() => {
            if (passo.editando) ir({ tela: "resumo" });
            else if (passo.indice === 0) ir({ tela: "lista" });
            else ir({ tela: "meta", indice: passo.indice - 1, pergunta: "porque", editando: false });
          }}
          aoTerminar={() => {
            if (passo.editando || passo.indice === metas.length - 1) ir({ tela: "resumo" });
            else irParaMeta(passo.indice + 1);
          }}
        />
      ) : (
        <Conferir
          rascunho={rascunho}
          primeiras={primeiras}
          vagas={vagas}
          enviando={carregando}
          erro={erro}
          aoAjustar={(indice, pergunta) => ir({ tela: "meta", indice, pergunta, editando: true })}
          aoVoltar={() => (metas.length ? ir({ tela: "meta", indice: metas.length - 1, pergunta: "porque", editando: false }) : ir({ tela: "lista" }))}
          aoConcluir={concluir}
        />
      )}
    </>
  );
}
