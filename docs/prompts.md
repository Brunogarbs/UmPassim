# Prompts para o Claude Code

Use um por vez, numa conversa nova por etapa. Só passe para o próximo quando a etapa estiver pronta e com commit.

## Etapa 1: cálculo

```
Leia CLAUDE.md e docs/especificacao.md inteiros.

Vamos fazer só a etapa 1: o projeto UmPassim.Domain e os testes. Nada de API, banco ou front.

1. Confira se o SDK do .NET 11 está instalado (dotnet --list-sdks). Se não estiver, pare e me avise.
2. Crie a solução, o Directory.Build.props, o .gitignore, src/UmPassim.Domain e tests/UmPassim.Tests (xUnit).
3. Implemente as seções 2 a 6: semana e fechamento do mês, parcela mensal, ritmo, pulo da semana e replanejamento.
4. Transforme todas as tabelas de exemplo da especificação em testes, e acrescente os casos de borda que faltarem.

Antes de escrever código, me mostre um plano curto: pastas, tipos principais e assinaturas dos cálculos. Se achar contradição na especificação, aponte em vez de decidir.
```

## Etapa 2: base e login

```
Leia CLAUDE.md e docs/especificacao.md. Vamos fazer a etapa 2: base e login.

A referência é o Bolão Mega, em <CAMINHO DO BOLAO NO SEU COMPUTADOR>. Leia o CLAUDE.md dele e as pastas Autenticacao, Email e Identidade, além das telas públicas e das rotas internas do web. Não altere nada lá.

Traga o fluxo completo para cá: cadastro, confirmação por e-mail com senha, reenvio, login, esqueci a senha, sessão em cookie HttpOnly pelo Next.js e envio de e-mail pelo site. Retire convites, bolões e loteria. Traga também os testes, o docker-compose, o Dockerfile e o render.yaml, com os nomes do UmPassim e no .NET 11.

O visual das telas segue a seção Visual do CLAUDE.md. Comece pelo plano, com a lista do que vai copiar, adaptar e deixar de fora.
```

## Etapa 3: metas

```
Leia CLAUDE.md e docs/especificacao.md. Vamos fazer a etapa 3: ciclo, criação de metas e Radar, da API ao front.

A tela aprovada é docs/telas/Main.dc.html: siga layout, textos e ordem das perguntas, mas escreva em componentes próprios. As contas mostradas na tela vêm da API. Comece pelo plano.
```

## Etapa 4: semana

```
Leia CLAUDE.md e docs/especificacao.md. Vamos fazer a etapa 4: calendário, registros e check-in (seção 7).

As telas aprovadas são docs/telas/Calendario.dc.html (semana comum) e docs/telas/CheckInMes.dc.html (fim do mês). Marcar um dia precisa responder na hora, mesmo com a API acordando: mostre a marca e desfaça se a gravação falhar. Comece pelo plano.
```

## Etapa 5: ritmo e replanejamento

```
Leia CLAUDE.md e docs/especificacao.md. Vamos fazer a etapa 5: a tela Seu ritmo e o replanejamento (seções 4 e 6).

A tela aprovada é docs/telas/Replanejar.dc.html. Comece pelo plano.
```
