import type { TipoDePulo } from "@/lib/tipos";

/** O pulo da semana ao lado dos dias: cresce e desce conforme a pessoa marca. */
export function MiniPulo({ pulo }: { pulo: TipoDePulo | null }) {
  if (!pulo) return null;
  const altura = { Alto: 1, Baixo: 0.45, Nenhum: 0 }[pulo];
  const mover = "transition-transform duration-500 ease-[cubic-bezier(0.2,0.9,0.3,1.3)] motion-reduce:transition-none";
  return (
    <svg aria-hidden viewBox="0 0 38 36" className="w-9 overflow-visible" fill="none">
      <path
        d="M5 30A12 25 0 0 1 29 30"
        stroke="currentColor"
        strokeWidth="4.5"
        strokeLinecap="round"
        vectorEffect="non-scaling-stroke"
        className={`${mover} ${altura ? "opacity-100" : "opacity-0"}`}
        style={{ transform: `scaleY(${altura || 0.05})`, transformOrigin: "0 30px" }}
      />
      <circle cx="17" cy="30" r="5" className={`fill-pessego ${mover}`} style={{ transform: `translateX(${altura ? 12 : 0}px)` }} />
    </svg>
  );
}
