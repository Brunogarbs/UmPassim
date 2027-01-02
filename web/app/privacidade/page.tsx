import type { Metadata } from "next";
import Link from "next/link";
import { Marca } from "@/components/Marca";
import { Titulo } from "@/components/Titulo";

export const metadata: Metadata = { title: "Privacidade" };

/** Aberta a todos. Ao mudar o que o app guarda ou por onde os dados passam, atualize o texto e a data. */
const ATUALIZADA_EM = "1º de janeiro de 2027";

export default function PaginaPrivacidade() {
  // Lido no build: trocar a variável exige publicar de novo.
  const contato = process.env.CONTATO_PRIVACIDADE;
  return (
    <>
      <header className="sobre-mata bg-mata px-6 pt-[calc(1.25rem+env(safe-area-inset-top))] pb-3 text-white">
        <div className="mx-auto max-w-xl">
          <Link href="/" className="inline-flex min-h-11 items-center">
            <Marca />
          </Link>
        </div>
      </header>
      <main className="mx-auto flex w-full max-w-xl flex-1 flex-col gap-7 px-6 pt-7 pb-12 sm:px-0">
        <Titulo titulo="Privacidade">Atualizada em {ATUALIZADA_EM}</Titulo>

        <Secao titulo="O que guardamos">
          <p>Seu nome, seu e-mail, o fuso horário do seu aparelho e sua senha. A senha fica embaralhada (hash): ninguém consegue lê-la.</p>
          <p>Também o que você escreve nas suas metas: os textos, os prazos, os ritmos e, se a meta pedir, valores em dinheiro, peso e medidas.</p>
          <p>E o que você registra no dia a dia: o que marcou no calendário, quanto guardou, as medidas e o que atrapalhou a semana, se quiser contar.</p>
          <p>Enquanto você monta um plano, as respostas ficam só no seu aparelho. Elas somem dele quando você conclui ou sai da conta.</p>
        </Secao>

        <Secao titulo="Para que usamos">
          <p>Só para o app funcionar: montar seu plano e fazer as contas dele, entrar na conta, saber que dia é hoje para você, confirmar seu e-mail e trocar a senha. Não há anúncios, e não vendemos dados.</p>
        </Secao>

        <Secao titulo="Quem vê">
          <p>Só você. Nenhuma outra pessoa do app vê seus dados. Quem administra o site tem acesso técnico ao banco de dados.</p>
        </Secao>

        <Secao titulo="Por onde os dados passam">
          <p>
            O site fica na Vercel, em São Paulo; o servidor, no Render, e o banco de dados, no Neon, ficam nos Estados Unidos. Os e-mails passam pela Vercel e saem pelo
            Gmail.
          </p>
        </Secao>

        <Secao titulo="Cookies">
          <p>Um só, para manter você conectado. Não há cookies de rastreamento.</p>
        </Secao>

        <Secao titulo="Seus direitos">
          <p>
            Você pode ver seus dados e excluir a conta a qualquer momento em “Minha conta”. Tudo é apagado na hora; cópias de segurança somem depois, no ciclo normal do
            provedor.
          </p>
          {contato && (
            <p>
              Para corrigir um dado ou tirar dúvidas, escreva para{" "}
              <a href={`mailto:${contato}`} className="font-semibold text-mata underline underline-offset-4">
                {contato}
              </a>
              .
            </p>
          )}
        </Secao>
      </main>
    </>
  );
}

function Secao({ titulo, children }: { titulo: string; children: React.ReactNode }) {
  return (
    <section className="flex flex-col gap-1.5">
      <h2 className="text-[1.1875rem] leading-tight font-bold">{titulo}</h2>
      {children}
    </section>
  );
}
