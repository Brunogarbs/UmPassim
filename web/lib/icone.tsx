import { ImageResponse } from "next/og";

const MATA = "#2F6354";
const PESSEGO = "#FFB595";

/** Ícone do app: o pulo da marca (docs/marca/umpassim-icone.svg). `margem` deixa a área segura dos ícones maskable. */
export function desenharIcone(tamanho: number, { margem = 0, arredondar = true } = {}) {
  const desenho = tamanho - margem * 2;
  return new ImageResponse(
    (
      <div
        style={{
          width: "100%",
          height: "100%",
          display: "flex",
          alignItems: "center",
          justifyContent: "center",
          background: MATA,
          borderRadius: arredondar && !margem ? tamanho * 0.22 : 0,
        }}
      >
        <svg width={desenho} height={desenho} viewBox="-14 -14 140 140">
          <path d="M18 86A15 24 0 0 1 48 86A23 52 0 0 1 94 86" fill="none" stroke="#FFFFFF" strokeWidth="14" strokeLinecap="round" strokeLinejoin="round" transform="translate(-2.5 -6.5)" />
          <circle cx="91.5" cy="79.5" r="12" fill={PESSEGO} />
        </svg>
      </div>
    ),
    { width: tamanho, height: tamanho },
  );
}
