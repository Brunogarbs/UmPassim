# UmPassim: especificação

Atualizada em 02/01/2027. Protótipo clicável: https://claude.ai/artifact/7VtQXdZ8buPVdC6VaJsJUo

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
| EstudoECrescimento | Leitura | semanal | dia (1 a 7) | total de livros |
| EstudoECrescimento | Curso | semanal | aula | total de aulas |
| EstudoECrescimento | Idioma, Faculdade, ProvaOuConcurso | semanal | hora | onde quer chegar |
| Carreira | AprenderHabilidade, CrescerOndeEstou, NegocioProprio, CertificadoOuRegistro | semanal | hora | onde quer chegar |
| Carreira | NovoEmprego | semanal | candidatura | onde quer chegar |
| Mente, Relacionamentos, Casa, Lazer | nenhuma | semanal | vez | onde quer chegar |

Toda meta também tem título, porquê (opcional) e prazo. Meta semanal tem **ritmo normal** e **ritmo mínimo** (1 ≤ mínimo ≤ normal).

**Montagem** (decidido na etapa 3):

- A pessoa escolhe as áreas, escreve as metas e responde **uma pergunta por vez** sobre cada uma. `docs/telas/Main.dc.html` vale para textos e ordem, não para a página única.
- Sem "aonde quer chegar" a meta é criada, com um lembrete. O que entra em conta (valor, medidas, total de livros ou aulas, prazo e ritmo) é obrigatório.
- Até concluir, as respostas ficam **só no aparelho**. Somem ao concluir ou ao sair da conta.
- Sem vaga entre as 5, a meta vai para o Radar só com área e título. O plano é feito ao trazê-la para agora.
- Limites: 50 metas no Radar, prazo de até 30 anos, 40 unidades por semana (treino e leitura, 7).
- Tempo estimado da semana: 1h por treino, hora ou vez, 45 min por aula, 30 min por candidatura e 20 min por dia de leitura. As metas que já estão ativas entram na soma.

## 2. Ciclo, prazo e semana

- O prazo sugerido é o último dia do ano do ciclo. Em dezembro, o ciclo novo é o do ano seguinte.
- Semana vai de segunda a domingo. A primeira semana de uma meta começa na segunda-feira depois da criação, nunca antes do início do ciclo (ciclo 2027 → 04/01/2027). Quem cria numa segunda começa na segunda seguinte.
- O mês fecha no **último domingo** dele (janeiro/2027 → dia 31; março/2027 → dia 28).
- Meses até o prazo: do mês de início ao mês do prazo, contando os dois. O mês de início é o da criação ou o do início do ciclo, o que vier depois (01/01/2027 a 31/12/2027 → 12).

## 3. Parcela mensal

- `falta = max(0, valor desejado − valor inicial)`. Em dívida, o valor inicial não existe.
- **Mês normal** = `falta ÷ meses`, arredondado **para cima** em reais inteiros.
- **Mês apertado** = 70% do mês normal (opção de 60%), arredondado para o real mais próximo.
- **Dívida com juros** = Tabela Price: `falta × i ÷ (1 − (1 + i)^−n)`, arredondado para cima.
- A cada fechamento a parcela sugerida é refeita: `(valor desejado − total guardado) ÷ meses restantes`.
- Na dívida, a parcela é refeita sobre o **saldo**: a cada mês fechado, `saldo = saldo × (1 + i) − pago`. Com juros, aplica-se de novo a Tabela Price aos meses restantes.

| Caso | Normal | Apertado |
| --- | --- | --- |
| 40.000, nada guardado, 12 meses | 3.334 | 2.334 (70%) ou 2.000 (60%) |
| 40.000, 5.000 guardados, 18 meses | 1.945 | 1.167 (60%) |
| 40.000, guardou 2.334 em janeiro, restam 11 meses | 3.425 | – |
| 40.000, guardou 3.334 em janeiro, restam 11 meses | 3.334 | – |
| Dívida de 12.000, sem juros, 12 meses | 1.000 | 700 (70%) |
| Dívida de 12.000, 2,5% ao mês, 12 meses | 1.170 | 819 (70%) |
| A mesma dívida, pagou 1.170, restam 11 meses (saldo 11.130) | 1.170 | – |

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

No dinheiro, quem guardou pelo menos o mês apertado em **todos** os meses fechados do plano fica no mínimo em `Atencao`, mesmo com índice abaixo de 0,70.

| Caso | Situação |
| --- | --- |
| 44 de 48 treinos | NoRitmo |
| 47 de 60 dias | Atencao |
| 14 de 36 horas | Rever |
| 6.000 de 10.002 (2.000 por mês, apertado de 2.334) | Rever |
| 2.000 de 3.334, apertado de 60% (2.000) | Atencao |

**Decidido na etapa 5:**

- Semana fechada é a que teve check-in ou a que já passou do período de check-in.
- Mês sem valor informado fica fora da conta até a pessoa contar quanto foi. Zero informado entra.
- A tela convida a rever quando a meta está em `Rever` ou com o prazo vencido. Meta de dinheiro que já chegou ao valor não recebe convite.

## 5. Pulo da semana

Considera só as metas semanais ativas naquela semana.

- `Alto` (semana cheia): **todas** chegaram ao ritmo normal.
- `Baixo` (semana mínima): **pelo menos metade** chegou ao mínimo.
- `Nenhum` (semana parada): menos da metade.
- Sem meta semanal: não há pulo. A semana é pulada e **não quebra** a sequência.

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

Com o prazo vencido, só `ChegarMaisTarde` aparece.

**Dívida.** A conta usa o saldo com juros. Não há `DiminuirValor`, e `ChegarMaisTarde` só aparece se `cabe` for maior que os juros do mês. Exemplo: saldo de 12.000 a 2,5% ao mês, com 819 por mês → 19 meses.

**Semanal.** Saídas: `SemanaMaisLeve` (novo ritmo normal, menor que o atual; o mínimo desce junto se passar dele, nunca abaixo de 1), `ManterPlano` (recomeça a contagem) e `GuardarNoRadar` (libera a vaga).

Escolher uma saída cria um **Plano** novo, com versão seguinte, motivo e `vigente desde`. O plano antigo não muda, só ganha a data em que foi encerrado. `GuardarNoRadar` muda a situação da meta e encerra o plano, sem criar outro.

**Decidido na etapa 5:**

- Qualquer meta semanal ou de dinheiro ativa pode mudar de plano pela página dela, mesmo sem convite. Peso e medidas não têm replanejamento.
- O plano novo começa na próxima segunda-feira (semanal) ou no mês seguinte ao último que fechou (dinheiro). Até lá, vale o anterior.
- Antes da resposta, `cabe` traz uma sugestão: a média feita no plano vigente ou, sem nenhum período fechado, o mínimo ou o mês apertado.
- Para replanejar dinheiro, todo mês fechado precisa de valor informado.
- Em `ChegarMaisTarde`, a parcela do plano é refeita para os meses inteiros: cabendo 3.334, são 11 meses de 3.091. O limite é de 30 anos.
- O que foi guardado ou pago conta desde o primeiro plano. Só o ritmo recomeça.
- Meta semanal com prazo vencido ganha prazo até o fim do ano em que o plano novo começa.
- Meta guardada no Radar segue no calendário até a semana terminar, e o que foi feito fica. Ao voltar, ganha a versão seguinte do plano, já preenchida com as últimas respostas. O tipo não muda mais, para o histórico continuar valendo.
- Quem envia uma saída diz de qual versão do plano partiu. Se o plano mudou enquanto isso, a API recusa em vez de gravar duas vezes.
- Com ritmo de 1 hora, o texto é "1 hora já conta": o mínimo nunca fica abaixo de 1.

## 7. Check-in

1. **Calendário do mês** (na tela inicial): toca no dia e marca. Treino e leitura são sim ou não no dia; as outras unidades aceitam quantidade. Dia futuro fica bloqueado; dia passado pode ser corrigido.
2. **Fechar a semana**, no domingo:
   1. o que atrapalhou, só se alguma meta ficou abaixo do mínimo; opcional: FaltouTempo, Cansaco, Imprevisto, Viagem, Esqueci, PerdiAVontade; mostra o porquê da meta;
   2. no último domingo do mês: quanto guardou (normal, apertado, outro valor ou nada) e as medições, que podem ficar em branco;
   3. próxima semana: normal ou mínima;
   4. resultado: pulo, balanço das metas e plano da próxima semana.

**Decidido na etapa 4:**

- A semana pode ser fechada do domingo dela até o domingo seguinte, e o check-in pode ser refeito nesse período. Depois, ela **se fecha sozinha** com o que foi marcado, sem aviso de falha.
- Corrigir um dia de semana já fechada é permitido, e o pulo dela se ajusta.
- Escolher a semana mínima muda o plano mostrado, não a regra: cumprir o mínimo dá pulo baixo.
- As marcações começam na primeira semana da meta. Limite por dia: 1 em treino e leitura, 24 horas, 40 nas outras unidades.
- A semana pertence ao mês em que termina. "Em janeiro: 13 de 16" soma essas semanas.
- No check-in do mês, dizer quanto guardou é obrigatório, e "não deu" grava zero. Mês que se fechou sozinho pode ser informado depois, na página da meta.
- O valor "normal" oferecido é a parcela refeita com o que já foi guardado; o "apertado" é a porcentagem dela.

A meta de peso avisa quando o ritmo passa de 0,9 kg por semana: "É um ritmo rápido. Dê mais tempo à meta ou fale antes com um profissional de saúde."

## 8. Modelo de dados

| Entidade | Campos | Relação |
| --- | --- | --- |
| Usuario | nome, e-mail, fuso, dia do check-in | tem ciclos |
| Ciclo | título, início, fim | tem metas |
| Meta | área, subcategoria, título, porquê, onde quer chegar, esporte, situação, data de inclusão | tem planos, registros e indicadores |
| Plano | versão, vigente desde, prazo, ritmo normal, ritmo mínimo, valor desejado, valor inicial, parcela, percentual do mês apertado, juros, motivo, encerrado em | pertence a uma meta |
| Indicador | nome, unidade, valor inicial, valor desejado | peso, medidas, livros e aulas |
| Medicao | data, valor | pertence a um indicador |
| Registro | data, quantidade | um por meta por dia (índice único) |
| CheckIn | semana, motivos, próxima semana | um por usuário por semana (índice único) |

Progresso, ritmo e pulo são calculados, nunca gravados. Dinheiro guardado é um `Registro` com a data do fechamento.

## 9. Rotas

`/auth/*` e `GET /me` vêm do Bolão Mega, sem convites, com estas diferenças:

- Entra-se **só com o e-mail**; não existe nome de usuário.
- O cadastro recebe o fuso do aparelho. Fuso desconhecido vira `America/Sao_Paulo` e nunca impede o cadastro. O dia do check-in começa como domingo.
- O cadastro é uma pergunta por vez: nome, e-mail e senha (repetida, para a pessoa ter certeza do que digitou).
- Só entra quem confirmou pelo botão do e-mail. O HTML do e-mail mostra só o botão, sem o endereço por extenso.
- `POST /me/delete` pede a senha e **apaga** a conta e tudo o que é dela, sem deixar linha anônima. Toda tabela nova ligada ao usuário sai em cascata com ele.

Todas as outras rotas exigem login.

| Rota | Função |
| --- | --- |
| `POST /cycles` | cria o ciclo; repetir devolve o mesmo |
| `GET /goals` | metas, ciclo, vagas e primeira semana |
| `POST /goals/preview` | as contas de até 5 planos, sem gravar, com o que falta responder |
| `POST /goals` · `PUT /goals/{id}` | cria uma ou mais metas, todas ou nenhuma (sem plano, vão para o Radar) · corrige os textos |
| `POST /goals/{id}/activate` | tira do Radar, valida o limite de 5 |
| `GET /calendar/{ano}/{mes}` | registros do mês, pulo de cada semana e o que dá para fechar |
| `PUT /goals/{id}/entries/{data}` | grava a quantidade do dia (zero apaga) ou o valor do mês que fecha nele (zero fica) |
| `POST /goals/{id}/entries/{data}/preview` | a conta do mês com um valor ainda não gravado |
| `GET /goals/{id}/months` | quanto guardou em cada mês fechado |
| `GET /check-ins/{semana}` | o que o check-in pergunta e, depois de feito, o resultado |
| `POST /check-ins` | fecha a semana e, se for o caso, o mês; repetir refaz |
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

- Pausar, concluir e abandonar uma meta: como funcionam e o que acontece com a vaga? Até lá, a vaga só é liberada ao guardar uma meta semanal no Radar.
- Leitura e curso: em que momento a pessoa marca um livro ou o curso como terminado?
- Uma meta criada no meio do mês já conta aquele mês na parcela? Hoje conta, mesmo se ela foi criada depois do último domingo.
