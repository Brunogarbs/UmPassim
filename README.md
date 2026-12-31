# UmPassim

Metas do ano em ações da semana. Um passim por semana.

Regras do produto em [docs/especificacao.md](docs/especificacao.md); convenções em [CLAUDE.md](CLAUDE.md); publicação em [docs/publicar.md](docs/publicar.md).

## Rodar na sua máquina

Precisa de .NET 11, Node 22 ou mais novo e Docker.

```bash
docker compose up -d
dotnet tool restore
dotnet ef database update --project src/UmPassim.Infra
dotnet run --project src/UmPassim.Api
```

Em outro terminal, dentro de `web/`:

```bash
cp .env.example .env.local
npm install
npm run dev
```

- Site: <http://localhost:3000>
- E-mails que o app envia (nada sai da máquina): <http://localhost:8026>
- Documentação da API: <http://localhost:5141/scalar>

## Testes

```bash
dotnet test
```

```bash
cd web && npm run lint && npm run typecheck && npm test
```
