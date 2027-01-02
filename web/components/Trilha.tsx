"use client";

import { useEffect, useRef } from "react";
import type { TipoDePulo } from "@/lib/tipos";
import { cn } from "@/lib/utils";

const CHAO = 86;
const INICIO = 16;
const FIM = 326;
const DURACAO = 620;

interface PuloDaTrilha {
  ate: number;
  altura: number;
}

/** Os três pulos do cadastro, cada um mais alto que o anterior. */
const CADASTRO: PuloDaTrilha[] = [
  { ate: 106, altura: 34 },
  { ate: 214, altura: 52 },
  { ate: FIM, altura: 70 },
];

/** Pulos de mesma largura: um baixo, um alto, como as semanas. */
export function pulosIguais(quantos: number): PuloDaTrilha[] {
  const largura = (FIM - INICIO) / quantos;
  return Array.from({ length: quantos }, (_, i) => ({ ate: INICIO + largura * (i + 1), altura: Math.min(largura * (i % 2 ? 0.95 : 0.6), i % 2 ? 62 : 40) }));
}

/** Caminho com os primeiros `quantos` pulos. */
function caminho(pulos: PuloDaTrilha[], quantos = pulos.length) {
  let x = INICIO;
  let d = `M${x} ${CHAO}`;
  for (const { ate, altura } of pulos.slice(0, quantos)) {
    d += `A${(ate - x) / 2} ${altura} 0 0 1 ${ate} ${CHAO}`;
    x = ate;
  }
  return d;
}

function comprimento(d: string) {
  const medida = document.createElementNS("http://www.w3.org/2000/svg", "path");
  medida.setAttribute("d", d);
  return medida.getTotalLength();
}

/** Distância, ao longo da trilha, de uma posição como 2,5 (no alto do terceiro pulo). */
function distanciaAte(pulos: PuloDaTrilha[], posicao: number) {
  const inteiros = Math.floor(posicao);
  const antes = inteiros === 0 ? 0 : comprimento(caminho(pulos, inteiros));
  return inteiros >= pulos.length ? antes : antes + (posicao - inteiros) * (comprimento(caminho(pulos, inteiros + 1)) - antes);
}

const FOLHINHAS = [
  [-58, -46, 200, "#cfe2d3"],
  [-34, -66, -160, "#ffb595"],
  [-8, -74, 240, "#ffffff"],
  [14, -60, -220, "#cfe2d3"],
  [-78, -22, 140, "#ffb595"],
  [10, -30, 180, "#ffffff"],
  [-50, -82, -200, "#cfe2d3"],
] as const;

/** Um pulo por semana: alto na cheia, baixo na mínima e rente ao chão na parada. */
export function pulosDasSemanas(semanas: TipoDePulo[]): PuloDaTrilha[] {
  const largura = (FIM - INICIO) / semanas.length;
  return semanas.map((pulo, i) => ({ ate: INICIO + largura * (i + 1), altura: { Alto: 70, Baixo: 32, Nenhum: 0 }[pulo] }));
}

interface Props {
  posicao: number;
  pulos?: PuloDaTrilha[];
  rotulo: string;
  /** Solta as folhas quando a bolinha chega ao fim. */
  festa?: boolean;
  className?: string;
}

/** A bolinha da marca avança pela trilha. `posicao` é quantos pulos já foram dados; as frações ficam no meio do pulo. */
export function Trilha({ posicao, pulos = CADASTRO, rotulo, festa = true, className }: Props) {
  const feito = useRef<SVGPathElement>(null);
  const bolinha = useRef<SVGCircleElement>(null);
  const onde = useRef(0);
  const completo = caminho(pulos);

  useEffect(() => {
    const linha = feito.current;
    const bola = bolinha.current;
    if (!linha || !bola) return;

    const destino = distanciaAte(pulos, posicao);
    const total = linha.getTotalLength();
    const origem = onde.current;

    function desenhar(distancia: number) {
      onde.current = distancia;
      const { x, y } = linha!.getPointAtLength(distancia);
      bola!.setAttribute("cx", String(x));
      bola!.setAttribute("cy", String(y));
      linha!.style.strokeDasharray = `${distancia} ${total}`;
    }

    if (origem === destino || window.matchMedia("(prefers-reduced-motion: reduce)").matches) {
      desenhar(destino);
      return;
    }
    let quadro = 0;
    let comeco: number | undefined;
    const passo = (agora: number) => {
      comeco ??= agora;
      const t = Math.min((agora - comeco) / DURACAO, 1);
      // Sai rápido, flutua no alto e cai rápido, como um pulo.
      desenhar(origem + (destino - origem) * (t + Math.sin(2 * Math.PI * t) / 12));
      if (t < 1) quadro = requestAnimationFrame(passo);
    };
    quadro = requestAnimationFrame(passo);
    return () => cancelAnimationFrame(quadro);
    // O caminho resume os pulos: a lista é outra a cada desenho da tela, mesmo igual.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [completo, posicao]);

  const fim = festa && posicao >= pulos.length;
  const topo = CHAO - Math.max(...pulos.map((p) => p.altura)) - 16;
  const grossura = pulos.length > 3 ? 5 : 7;
  return (
    <svg role="img" aria-label={rotulo} viewBox={`0 ${topo} 342 ${102 - topo}`} className={cn("w-full overflow-visible", className)} fill="none" strokeWidth={grossura} strokeLinecap="round" strokeLinejoin="round">
      <path d={completo} stroke="#4a7b6c" />
      <path ref={feito} d={completo} stroke="#ffffff" strokeDasharray="0 999" />
      {fim &&
        FOLHINHAS.map(([x, y, giro, cor]) => (
          <ellipse
            key={`${x}${y}`}
            cx={FIM}
            cy={CHAO}
            rx="6"
            ry="3"
            fill={cor}
            stroke="none"
            className="folhinha"
            style={{ "--x": `${x}px`, "--y": `${y}px`, "--giro": `${giro}deg` } as React.CSSProperties}
          />
        ))}
      <circle ref={bolinha} cx={INICIO} cy={CHAO} r={grossura * 1.6} className="fill-pessego" />
    </svg>
  );
}
