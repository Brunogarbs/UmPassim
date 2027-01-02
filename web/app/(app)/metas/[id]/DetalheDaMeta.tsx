"use client";

import { useState } from "react";
import { Aviso } from "@/components/Aviso";
import { Botao, LinkBotao, LinkDeTexto } from "@/components/Botao";
import { Campo } from "@/components/Campo";
import { Carregando } from "@/components/Carregando";
import { ErroAoCarregar } from "@/components/ErroAoCarregar";
import { Formulario } from "@/components/Formulario";
import { Titulo } from "@/components/Titulo";
import { MesAMes } from "@/components/semana/MesAMes";
import { api, useApi } from "@/lib/api";
import { erroQueImpede } from "@/lib/erros";
import { data, diaEMes, numero, quantidade, reais } from "@/lib/formato";
import { MEDIDAS, nomeDoTipo } from "@/lib/metas/catalogo";
import { resumoDoPlano } from "@/lib/metas/textos";
import type { Meta, Metas, Plano } from "@/lib/tipos";
import { useEnvio } from "@/lib/useEnvio";

export function DetalheDaMeta({ id }: { id: string }) {
  const { data: situacao, error, mutate } = useApi<Metas>("goals");
  const erro = erroQueImpede(error, situacao);
  if (erro) return <ErroAoCarregar erro={erro} tentarDeNovo={() => mutate()} />;
  if (!situacao) return <Carregando />;

  const meta = situacao.metas.find((m) => m.id === id);
  if (!meta)
    return (
      <div className="flex flex-col gap-6">
        <Titulo titulo="Não achamos esta meta" />
        <LinkBotao href="/">Ver minhas metas</LinkBotao>
      </div>
    );
  return <Detalhe key={meta.id} meta={meta} hoje={situacao.hoje} vagas={situacao.vagas} aoSalvar={() => mutate()} />;
}

function Detalhe({ meta, hoje, vagas, aoSalvar }: { meta: Meta; hoje: string; vagas: number; aoSalvar: () => Promise<unknown> }) {
  const [editando, setEditando] = useState(false);
  const noRadar = meta.situacao === "Radar";
  return (
    <div className="flex flex-col gap-7">
      <LinkDeTexto href="/" className="-my-3 self-start">
        Voltar
      </LinkDeTexto>
      <Titulo titulo={meta.titulo}>{nomeDoTipo(meta.area, meta.subcategoria)}</Titulo>
      {editando ? (
        <EditarTextos meta={meta} aoFechar={() => setEditando(false)} aoSalvar={aoSalvar} />
      ) : (
        <>
          {meta.porque && (
            <blockquote className="rounded-2xl bg-salvia p-5 text-[1.1875rem] leading-snug font-semibold break-words whitespace-pre-line">{meta.porque}</blockquote>
          )}
          {noRadar ? (
            vagas > 0 ? (
              <LinkBotao href={`/metas/${meta.id}/ativar`}>Trazer para agora</LinkBotao>
            ) : (
              <p>Está guardada no Radar. Você já tem 5 metas em andamento; quando abrir uma vaga, dá para trazer esta.</p>
            )
          ) : (
            <>
              <Combinados meta={meta} />
              {meta.plano!.motivo && meta.plano!.vigenteDesde > hoje && <p>Este plano começa em {diaEMes(meta.plano!.vigenteDesde)}. Até lá, vale o anterior.</p>}
              {meta.plano!.parcela !== null && <MesAMes meta={meta} />}
            </>
          )}
          <Historico planos={[...(noRadar && meta.plano ? [meta.plano] : []), ...meta.planosAnteriores]} />
          {!noRadar && (meta.plano!.unidade || meta.plano!.parcela !== null) && <LinkBotao href={`/metas/${meta.id}/replanejar`}>Mudar o plano</LinkBotao>}
          {meta.faltaDizerAondeChegar && <p>Falta dizer aonde você quer chegar com esta meta.</p>}
          <Botao variant="outline" onClick={() => setEditando(true)}>
            Editar textos
          </Botao>
        </>
      )}
    </div>
  );
}

/** Os planos que a meta já teve. Nada se apaga. */
function Historico({ planos }: { planos: Plano[] }) {
  if (!planos.length) return null;
  return (
    <section>
      <h2 className="text-[1.3125rem] font-bold">Planos anteriores</h2>
      <ul className="mt-1 divide-y-2 border-b-2">
        {planos.map((plano) => {
          const { nome, texto } = resumoDoPlano(plano);
          return (
            <li key={plano.versao} className="py-3.5">
              <p className="font-semibold">{nome}</p>
              <p className="text-muted-foreground">{texto}</p>
            </li>
          );
        })}
      </ul>
    </section>
  );
}

function Combinados({ meta }: { meta: Meta }) {
  const plano = meta.plano!;
  const linhas: [string, string | 0 | null][] = [
    ["Esporte", meta.esporte],
    ["Aonde quer chegar", meta.ondeQuerChegar],
    [meta.subcategoria === "QuitarDivida" ? "Dívida" : "Valor desejado", plano.valorDesejado && reais(plano.valorDesejado)],
    ["Já tinha", plano.valorInicial ? reais(plano.valorInicial) : null],
    ["Juros ao mês", plano.jurosAoMes && `${numero(plano.jurosAoMes)}%`],
    ["Mês normal", plano.parcela && reais(plano.parcela)],
    ["Mês apertado", plano.parcelaApertada && reais(plano.parcelaApertada)],
    ["Semana normal", plano.ritmoNormal && quantidade(plano.ritmoNormal, plano.unidade!)],
    ["Semana difícil", plano.ritmoMinimo && quantidade(plano.ritmoMinimo, plano.unidade!)],
    ...meta.indicadores.map((i): [string, string] => [
      MEDIDAS[i.medida],
      i.valorInicial ? `${numero(i.valorInicial)} para ${numero(i.valorDesejado)} ${i.unidade}` : numero(i.valorDesejado),
    ]),
    ["Prazo", data(plano.prazo)],
  ];
  return (
    <dl className="divide-y-2 border-y-2">
      {linhas.map(
        ([rotulo, valor]) =>
          valor && (
            <div key={rotulo} className="flex items-baseline justify-between gap-4 py-3.5">
              <dt className="shrink-0 text-muted-foreground">{rotulo}</dt>
              <dd className="min-w-0 text-right font-semibold break-words">{valor}</dd>
            </div>
          ),
      )}
    </dl>
  );
}

function EditarTextos({ meta, aoFechar, aoSalvar }: { meta: Meta; aoFechar: () => void; aoSalvar: () => Promise<unknown> }) {
  const [titulo, setTitulo] = useState(meta.titulo);
  const [porque, setPorque] = useState(meta.porque ?? "");
  const [chegada, setChegada] = useState(meta.ondeQuerChegar ?? "");
  const [esporte, setEsporte] = useState(meta.esporte ?? "");
  const { carregando, erro, enviar } = useEnvio();
  const temEsporte = meta.subcategoria === "Esporte";
  const temChegada = temEsporte ? meta.objetivoNoEsporte !== "Praticar" : meta.faltaDizerAondeChegar || !!meta.ondeQuerChegar;

  async function salvar(e: React.FormEvent) {
    e.preventDefault();
    const ok = await enviar(async () => {
      await api(`goals/${meta.id}`, "PUT", { titulo, porque, ondeQuerChegar: temChegada ? chegada : null, esporte: temEsporte ? esporte : null });
      await aoSalvar();
      return true;
    });
    if (ok) aoFechar();
  }

  return (
    <Formulario erro={erro} onSubmit={salvar} className="flex flex-col gap-6">
      {erro && Object.keys(erro.campos).length === 0 && <Aviso tom="atencao">{erro.message}</Aviso>}
      <Campo nome="titulo" rotulo="Nome da meta" maxLength={80} value={titulo} onChange={(e) => setTitulo(e.target.value)} erro={erro?.campo("titulo")} />
      {temEsporte && <Campo nome="esporte" rotulo="Esporte" maxLength={40} value={esporte} onChange={(e) => setEsporte(e.target.value)} erro={erro?.campo("esporte")} />}
      {temChegada && <Campo nome="chegada" rotulo="Aonde quer chegar" maxLength={100} value={chegada} onChange={(e) => setChegada(e.target.value)} erro={erro?.campo("ondeQuerChegar")} />}
      <Campo longo nome="porque" rotulo="Por que isso importa" maxLength={500} value={porque} onChange={(e) => setPorque(e.target.value)} erro={erro?.campo("porque")} />
      <div className="flex flex-col gap-2.5">
        <Botao type="submit" carregando={carregando}>
          Salvar
        </Botao>
        <Botao variant="link" size="sm" className="self-center" disabled={carregando} onClick={aoFechar}>
          Cancelar
        </Botao>
      </div>
    </Formulario>
  );
}
