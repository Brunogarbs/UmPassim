import { Skeleton } from "./ui/skeleton";

export function Carregando({ linhas = 3 }: { linhas?: number }) {
  return (
    <div role="status" className="flex flex-col gap-4">
      <Skeleton className="h-8 w-2/3" />
      {Array.from({ length: linhas }, (_, i) => (
        <Skeleton key={i} className="h-14" />
      ))}
      <span className="sr-only">Carregando…</span>
    </div>
  );
}
