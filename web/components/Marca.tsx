/** O pulo da marca. `d` vem de docs/marca. */
export function Pulo({ className = "" }: { className?: string }) {
  return (
    <svg aria-hidden viewBox="10 26 97 74" className={className} fill="none">
      <path d="M18 86A15 24 0 0 1 48 86A23 52 0 0 1 94 86" pathLength={1} className="pulo" stroke="currentColor" strokeWidth="14" strokeLinecap="round" strokeLinejoin="round" />
      <circle cx="94" cy="86" r="12" className="bolinha fill-pessego" />
    </svg>
  );
}

export function Marca({ grande = false }: { grande?: boolean }) {
  return (
    <span className={`inline-flex items-end font-extrabold tracking-tight ${grande ? "gap-3 text-[2.5rem]/none" : "gap-2 text-[1.375rem]/none"}`}>
      <Pulo className={grande ? "h-11" : "h-6"} />
      UmPassim
    </span>
  );
}
