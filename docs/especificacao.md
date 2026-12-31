# UmPassim: especificação

Atualizada em 31/12/2026. Protótipo clicável: https://claude.ai/artifact/7VtQXdZ8buPVdC6VaJsJUo

## 1. Metas

- Até **5 metas ativas** por pessoa. As demais ficam no **Radar**.
- Situação: `Radar`, `Ativa`, `Pausada`, `Concluida`, `Abandonada`.
- Cada meta pertence a **uma única área**. A subcategoria decide as perguntas e o acompanhamento.

| Área | Subcategoria | Acompanhamento | Unidade semanal | Pergunta própria |
| --- | --- | --- | --- | --- |
| Financas | JuntarDinheiro, Investir | mensal, dinheiro | – | valor desejado, quanto já tem |
| Financas | QuitarDivida | mensal, dinheiro | – | quanto deve, juros ao mês (opcional) |
| Corpo | Treino | semanal | treino | – |
| Corpo | Esporte | semanal | treino | nome do esporte; praticar, alcançar uma marca ou participar de um evento (texto livre nos dois últimos) |
| Corpo | Peso | mensal, medição | – | valor de hoje e desejado, em kg |
| Corpo | Medidas | mensal, medição | – | uma ou mais entre cintura, quadril, braço, coxa e peito, cada uma com hoje e desejado, em cm |
| EstudoECrescimento | Leitura | semanal | dia (0 a 7) | total de livros |
| EstudoECrescimento | Curso | semanal | aula | total de aulas |
| EstudoECrescimento | Idioma, Faculdade, ProvaOuConcurso | semanal | hora | onde quer chegar |
| Carreira | AprenderHabilidade, CrescerOndeEstou, NegocioProprio, CertificadoOuRegistro | semanal | hora | onde quer chegar |
| Carreira | NovoEmprego | semanal | candidatura | onde quer chegar |
| Mente, Relacionamentos, Casa, Lazer | nenhuma | semanal | vez | onde quer chegar |

Toda meta também tem título, porquê (opcional) e prazo. Meta semanal tem **ritmo normal** e **ritmo mínimo** (1 ≤ mínimo ≤ normal).

## 2. Ciclo, prazo e semana

- O prazo sugerido é o último dia do ano do ciclo. Em dezembro, o ciclo novo é o do ano seguinte.
- Semana vai de segunda a domingo. A primeira semana de uma meta começa na segunda-feira depois da criação, nunca antes do início do ciclo (ciclo 2027 → 04/01/2027).
- O mês fecha no **último domingo** dele (janeiro/2027 → dia 31; março/2027 → dia 28).
- Meses até o prazo: do mês de início ao mês do prazo, contando os dois. O mês de início é o da criação ou o do início do ciclo, o que vier depois (01/01/2027 a 31/12/2027 → 12).

## 3. Parcela mensal

- `falta = max(0, valor desejado − valor inicial)`. Em dívida, o valor inicial não existe.
- **Mês normal** = `falta ÷ meses`, arredondado **para cima** em reais inteiros.
- **Mês apertado** = 70% do mês normal (opção de 60%), arredondado para o real mais próximo.
- **Dívida com juros** = Tabela Price: `falta × i ÷ (1 − (1 + i)^−n)`, arredondado para cima.
- A cada fechamento a parcela sugerida é refeita: `(valor desejado − total guardado) ÷ meses restantes`.

| Caso | Normal | Apertado |
| --- | --- | --- |
| 40.000, nada guardado, 12 meses | 3.334 | 2.334 (70%) ou 2.000 (60%) |
| 40.000, 5.000 guardados, 18 meses | 1.945 | 1.167 (60%) |
| 40.000, guardou 2.334 em janeiro, restam 11 meses | 3.425 | – |
| 40.000, guardou 3.334 em janeiro, restam 11 meses | 3.334 | – |
| Dívida de 12.000, sem juros, 12 meses | 1.000 | 700 (70%) |
| Dívida de 12.000, 2,5% ao mês, 12 meses | 1.170 | 819 (70%) |

## 4. Ritmo

`índice = realizado ÷ esperado`, sempre contado **desde o início do plano vigente**. Trocar de plano recomeça a contagem: atraso não acumula.

- Semanal: `esperado = ritmo normal × semanas fechadas`.
- Mensal em dinheiro: `esperado = parcela do plano × meses fechados`.
- Medição (peso e medidas): sem índice; mostra a distância até o valor desejado.

| Situação | Índice |
| --- | --- |
| `Comecando` | 2 primeiras semanas; no dinheiro, antes do primeiro fechamento |
| `NoRitmo` | ≥ 0,90 |
| `Atencao` | ≥ 0,70 e < 0,90 |
| `Rever` | < 0,70 (oferece o replanejamento) |

Compare o índice sem arredondar.

| Caso | Situação |
| --- | --- |
| 44 de 48 treinos | NoRitmo |
| 47 de 60 dias | Atencao |
| 14 de 36 horas | Rever |
| 6.000 de 10.002 | Rever |

## 5. Pulo da semana

Considera só as metas semanais ativas naquela semana.

- `Alto` (semana cheia): **todas** chegaram ao ritmo normal.
- `Baixo` (semana mínima): **pelo menos metade** chegou ao mínimo.
- `Nenhum` (semana parada): menos da metade.
- Sem meta semanal: não há pulo nem sequência.

Alto e baixo mantêm a sequência de semanas. A semana atual mostra o pulo parcial, mas só conta para a sequência depois de fechada.

Exemplo com treino 4/3, leitura 5/2, inglês 3/1 e programação 3/1 (normal/mínimo):

| Feito | Pulo |
| --- | --- |
| 4, 5, 3, 3 | Alto |
| 3, 4, 2, 2 | Baixo |
| 3, 2, 0, 2 | Baixo |
| 3, 2, 0, 0 | Baixo (metade exata) |
| 3, 0, 0, 0 | Nenhum |

## 6. Replanejamento

**Dinheiro.** A pessoa informa quanto cabe por mês (`cabe`). Exemplo: 40.000 desejados, 6.000 guardados até março/2027, prazo dezembro/2027 (faltam 34.000 em 9 meses).

| Saída | Conta | Com 2.000 |
| --- | --- | --- |
| `ChegarMaisTarde` | `teto(falta ÷ cabe)` meses a partir do próximo | 17 meses → agosto/2028 |
| `DiminuirValor` | `guardado + cabe × meses restantes` | 24.000 em dezembro/2027 |
| `ManterValorEData` | `teto(falta ÷ meses restantes)` | 3.778 por mês |

Se `cabe` ≥ a parcela de `ManterValorEData`, só ela aparece (ex.: 3.800). Com 3.334, `ChegarMaisTarde` dá 11 meses → fevereiro/2028.

**Semanal.** Saídas: `SemanaMaisLeve` (novo ritmo normal, menor que o atual), `ManterPlano` (recomeça a contagem) e `GuardarNoRadar` (libera a vaga).

Escolher uma saída cria um **Plano** novo, com versão seguinte, motivo e `vigente desde`. O plano antigo não muda. `GuardarNoRadar` só muda a situação da meta.

## 7. Check-in

1. **Calendário do mês:** toca no dia e marca. Treino e leitura são sim ou não no dia; as outras unidades aceitam quantidade. Dia futuro fica bloqueado; dia passado pode ser corrigido.
2. **Fechar a semana**, no domingo:
   1. o que atrapalhou, só se alguma meta ficou abaixo do mínimo; opcional: FaltouTempo, Cansaco, Imprevisto, Viagem, Esqueci, PerdiAVontade; mostra o porquê da meta;
   2. no último domingo do mês: quanto guardou (normal, apertado, outro valor ou nada) e as medições, que podem ficar em branco;
   3. próxima semana: normal ou mínima;
   4. resultado: pulo, balanço das metas e plano da próxima semana.

A meta de peso avisa quando o ritmo passa de 0,9 kg por semana: "É um ritmo rápido. Dê mais tempo à meta ou fale antes com um profissional de saúde."

## 8. Modelo de dados

| Entidade | Campos | Relação |
| --- | --- | --- |
| Usuario | nome, e-mail, fuso, dia do check-in | tem ciclos |
| Ciclo | título, início, fim | tem metas |
| Meta | área, subcategoria, título, porquê, onde quer chegar, esporte, situação, data de inclusão | tem planos, registros e indicadores |
| Plano | versão, vigente desde, prazo, ritmo normal, ritmo mínimo, valor desejado, valor inicial, parcela, percentual do mês apertado, juros, motivo | pertence a uma meta |
| Indicador | nome, unidade, valor inicial, valor desejado | peso, medidas, livros e aulas |
| Medicao | data, valor | pertence a um indicador |
| Registro | data, quantidade | um por meta por dia (índice único) |
| CheckIn | semana, motivos, próxima semana | um por usuário por semana (índice único) |

Progresso, ritmo e pulo são calculados, nunca gravados. Dinheiro guardado é um `Registro` com a data do fechamento.

## 9. Rotas

`/auth/*` e `GET /me` iguais às do Bolão Mega, sem convites. Todas as outras exigem login.

| Rota | Função |
| --- | --- |
| `POST /cycles` | cria o ciclo |
| `POST /goals` · `PUT /goals/{id}` | cria com o primeiro plano · corrige os textos |
| `POST /goals/{id}/activate` | tira do Radar, valida o limite de 5 |
| `GET /calendar/{ano}/{mes}` | registros do mês e pulo de cada semana |
| `PUT /goals/{id}/entries/{data}` | grava a quantidade do dia; zero apaga |
| `POST /check-ins` | fecha a semana e, se for o caso, o mês |
| `GET /pace` | ritmo, sequência e metas a rever |
| `POST /goals/{id}/replan/preview` | recebe quanto cabe e devolve as saídas |
| `POST /goals/{id}/plans` | grava a saída escolhida |

## 10. Hospedagem

Site na Vercel, API no Render (Docker, Virgínia), banco no Neon. No plano gratuito a API dorme após 15 minutos e o SMTP é bloqueado: o e-mail sai pelo site, como no Bolão Mega. `/health/live` não toca no banco.

## 11. Etapas

1. **Cálculo** (`UmPassim.Domain` e testes): parcela, ritmo, pulo e replanejamento. Pronta quando todos os exemplos deste documento passarem.
2. **Base e login:** API, banco, site e login trazidos do bolão, publicados. Pronta quando a conta for criada, confirmada por e-mail e usada no celular.
3. **Metas:** ciclo, criação e Radar.
4. **Semana:** calendário, registros e check-in.
5. **Ritmo e replanejamento.**
6. **Abertura ao público:** só depois de 4 check-ins semanais seguidos.

## 12. Em aberto (perguntar, não decidir sozinho)

- Leitura e curso: em que momento a pessoa marca um livro ou o curso como terminado?
- Uma meta criada no meio do mês já conta aquele mês na parcela? Hoje conta.
