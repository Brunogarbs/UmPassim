# UmPassim

App de metas anuais: transforma até 5 metas em ações semanais e refaz o plano quando a pessoa sai do ritmo.
Slogan: "Um passim por semana." O nome é sempre **UmPassim**, por inteiro (nunca só "Passim").

Leia [docs/especificacao.md](docs/especificacao.md) antes de implementar qualquer regra de negócio. Em caso de conflito com este arquivo, a especificação vence e a divergência deve ser apontada.

## Princípios do produto (não negociáveis)

- **Acolhe sem cobrar:** nenhum vermelho, nenhum aviso de falha. Dia vazio é só um dia em branco.
- **Replanejar não é desistir:** meta atrasada ganha plano novo; o histórico nunca é apagado.
- **Regras só na API:** o front mostra e envia. Não recalcule parcela, ritmo, pulo ou replanejamento no front.
- **Gratuito:** nada de cobrança, plano pago ou anúncio.

## Projeto de referência: Bolão Mega

As convenções e o login vêm do Bolão Mega (`github.com/Brunogarbs/bolao-mega`; peça o caminho local se não achar em `../bolao-mega`). O `CLAUDE.md` dele explica cada decisão. Ao copiar algo de lá:

- traga `Autenticacao`, `Email`, `Identidade`, as telas públicas de conta e as rotas internas do site; retire convites, bolões e tudo de loteria;
- atualize o alvo: ele está em `net9.0`, aqui é `net11.0`;
- não altere nada no repositório do bolão.

## Estrutura

```
src/UmPassim.Domain   regras puras (sem EF, sem ASP.NET, sem I/O, sem relógio)
src/UmPassim.Infra    EF Core + PostgreSQL, Identity, e-mail
src/UmPassim.Api      ASP.NET Core, Minimal APIs, JWT
tests/UmPassim.Tests        xUnit do domínio
tests/UmPassim.Infra.Tests  integração com Postgres (Testcontainers)
tests/UmPassim.Api.Tests    ponta a ponta (WebApplicationFactory + Postgres)
web/                  Next.js 16, React, TypeScript, Tailwind, shadcn/ui; PWA, celular primeiro
docs/                 especificação, telas de referência e marca
```

Dependências: `Api → Infra → Domain`. **Domain não referencia nada.** O front só conhece a API por HTTP.
Crie cada projeto só quando a etapa dele chegar (ver "Etapas" na especificação).

## Convenções de código

- **Idioma:** domínio em português, com os termos da especificação (Meta, Plano, Registro, Ciclo, Radar, Pulo). Sem acentos em identificadores. Rotas da API em inglês.
- **`net11.0`**, `Nullable`, `ImplicitUsings`, `TreatWarningsAsErrors` e `InvariantGlobalization` no `Directory.Build.props`.
- **Domínio determinístico:** nada de `DateTime.Now`. Data entra como parâmetro (`DateOnly`); fora do domínio, a hora vem de `TimeProvider` e do fuso do usuário.
- **Dinheiro é `decimal`**, nunca `double`.
- **Entidades:** herdam de `Entidade` (Id com `Guid.CreateVersion7()`), setters privados, construtor que valida, mudança de estado por método. Mapeamento do EF só na Infra.
- **Erros:** regra de negócio violada → `RegraDeNegocioException` (422); formato inválido → 400 por campo; sempre ProblemDetails com `codigo` em snake_case.
- Resultados de cálculo são records imutáveis; cálculo sem estado é classe estática. Um arquivo por conceito, agrupado por pasta.
- Banco em snake_case, enums como texto, datas em UTC.

## Segurança

- Toda consulta filtra pelo usuário logado. Recurso de outra pessoa responde **404**. Cada rota nova com `{id}` ganha um teste que tenta ler o de outra pessoa.
- Valores de dinheiro, peso e medidas nunca vão para log nem para o texto de e-mail.
- Segredos nunca no repositório: `dotnet user-secrets` em desenvolvimento, variável de ambiente em produção.

## Testes

- Regra nova vem com teste. Nome em português descrevendo o comportamento: `Mes_apertado_e_setenta_por_cento_do_normal`.
- Os exemplos da especificação são casos de teste obrigatórios.
- Datas fixas nos testes. `decimal` em `[InlineData]` vai como string, lido com `CultureInfo.InvariantCulture`.
- Integração usa Postgres real (Testcontainers), nunca SQLite nem InMemory.
- `dotnet test` passa sem avisos antes de concluir uma tarefa.

## Visual

Paleta Quintal e fonte **Gabarito** (Google Fonts; títulos 700/800, botões e números 600, textos 400):

```css
:root { --mata:#2F6354; --salvia:#CFE2D3; --pessego:#FFB595; --sombra:#17332B; --folha:#F3F8F4; }
```

- Texto sobre pêssego é sempre Sombra. Texto com contraste mínimo de 4,5:1; toque de no mínimo 44px; campos com 16px ou mais.
- Pulo alto = semana cheia; pulo baixo = semana mínima.
- `docs/telas/*.dc.html` são as telas aprovadas. Use como referência de layout, textos e comportamento, **não** como código a copiar: rodam num editor próprio e têm dados de exemplo.

## Forma de trabalhar

- Uma etapa por vez. Antes de cada uma, mostre um plano curto e espere o ok.
- Commits pequenos, em português. Não faça push nem publique sem pedido.
- Dúvida de regra: pergunte, não invente. Registre a decisão na especificação.
