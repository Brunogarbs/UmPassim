"use client";

import { useEffect, useRef } from "react";

const CHAO = 86;
/** Os três pulos do cadastro, cada um mais alto que o anterior. */
const PULOS = [
  { ate: 106, altura: 34 },
  { ate: 214, altura: 52 },
  { ate: 326, altura: 70 },
];
const INICIO = 16;
const DURACAO = 620;

/** Caminho com os primeiros `quantos` pulos. */
function caminho(quantos: number) {
  let x = INICIO;
  let d = `M${x} ${CHAO}`;
  for (const { ate, altura } of PULOS.slice(0, quantos)) {
    d += `A${(ate - x) / 2} ${altura} 0 0 1 ${ate} ${CHAO}`;
    x = ate;
  }
  return d;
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

/** A bolinha da marca avança um pulo por resposta. `pulos` é quantos já foram dados, de 0 a 3. */
export function Trilha({ pulos }: { pulos: number }) {
  const feito = useRef<SVGPathElement>(null);
  const bolinha = useRef<SVGCircleElement>(null);
  const onde = useRef(0);

  useEffect(() => {
    const linha = feito.current;
    const bola = bolinha.current;
    if (!linha || !bola) return;

    const medida = document.createElementNS("http://www.w3.org/2000/svg", "path");
    medida.setAttribute("d", caminho(pulos));
    const destino = pulos === 0 ? 0 : medida.getTotalLength();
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
  }, [pulos]);

  const fim = pulos === PULOS.length;
  return (
    <svg role="img" aria-label={fim ? "Cadastro feito" : `Passo ${pulos + 1} de ${PULOS.length}`} viewBox="0 0 342 102" className="w-full overflow-visible" fill="none" strokeWidth="7" strokeLinecap="round" strokeLinejoin="round">
      <path d={caminho(3)} stroke="#4a7b6c" />
      <path ref={feito} d={caminho(3)} stroke="#ffffff" strokeDasharray="0 999" />
      {fim &&
        FOLHINHAS.map(([x, y, giro, cor]) => (
          <ellipse
            key={`${x}${y}`}
            cx={PULOS[2].ate}
            cy={CHAO}
            rx="6"
            ry="3"
            fill={cor}
            stroke="none"
            className="folhinha"
            style={{ "--x": `${x}px`, "--y": `${y}px`, "--giro": `${giro}deg` } as React.CSSProperties}
          />
        ))}
      <circle ref={bolinha} cx={INICIO} cy={CHAO} r="11" className="fill-pessego" />
    </svg>
  );
}
