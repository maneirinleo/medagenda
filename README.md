# MedAgenda — Agendamento de Consultas Hospitalares

> API REST para agendamento de consultas, usada como base do **Projeto Final de Integração DevOps**: Git, CI/CD com GitHub Actions, testes automatizados, artefato Docker, implantação com rollback, DevSecOps e observabilidade básica.

| | |
|---|---|
| **Autor** | Leonardo Maneiro (projeto individual) |
| **Disciplina** | Integração DevOps |
| **Repositório** | https://github.com/maneirinleo/medagenda |
| **Imagem Docker** | `ghcr.io/maneirinleo/medagenda` ([pacote](https://github.com/maneirinleo/medagenda/pkgs/container/medagenda)) |

---

## 1. Aplicação

**Problema:** hospitais precisam marcar consultas sem conflitos de horário e com regras claras de cancelamento. A API cadastra pacientes e médicos e agenda, cancela e conclui consultas aplicando as regras de negócio.

**Regras de negócio** (implementadas no domínio e cobertas por testes):

| # | Regra |
|---|---|
| R1 | Não é possível agendar no passado |
| R2 | Atendimento de segunda a sexta, das 08:00 às 18:00 (a consulta deve terminar até as 18:00) |
| R3 | Duração entre 15 minutos e 2 horas |
| R4 | Médico e paciente não podem ter duas consultas ativas sobrepostas |
| R5 | Cancelar exige motivo e antecedência mínima de 2 horas |
| R6 | Só consultas agendadas podem ser canceladas ou concluídas; concluir só depois do início |

**Endpoints**

| Método | Rota | Descrição |
|---|---|---|
| GET | `/health` | Saúde da aplicação **e** do banco de dados |
| GET | `/health/live` | Processo está vivo (sem consultar o banco) |
| GET | `/version` | Versão e commit da imagem em execução |
| POST / GET | `/api/patients`, `/api/patients/{id}` | Cadastrar e consultar pacientes |
| POST / GET | `/api/doctors`, `/api/doctors/{id}` | Cadastrar e consultar médicos (filtro `?specialty=`) |
| POST | `/api/appointments` | Agendar consulta |
| GET | `/api/appointments` | Listar (filtros `doctorId`, `patientId`, `status`) |
| GET | `/api/appointments/{id}` | Consultar uma consulta |
| GET | `/api/appointments/stats` | Totais por status (versão 1.1.0) |
| PATCH | `/api/appointments/{id}/cancel` | Cancelar (exige `reason`) |
| PATCH | `/api/appointments/{id}/complete` | Concluir |

Erros seguem o padrão ProblemDetails: **404** (não existe), **409** (conflito de horário, e-mail ou CRM repetido) e **422** (regra de negócio violada).

**Documentação interativa:** `http://localhost:8080/scalar/v1` (Scalar/OpenAPI).

## 2. Tecnologias

C# / **.NET 10** (ASP.NET Core Minimal API) · EF Core 10 + Npgsql · **PostgreSQL 17** · xUnit · **Docker** (multi-stage) · **Docker Compose** · **GitHub Actions** · GitHub Container Registry (GHCR) · CodeQL · Trivy · Dependabot · Scalar (OpenAPI).

**Arquitetura** (3 projetos + 2 de testes):

<<<<<<< HEAD
=======

>>>>>>> 027fead48eb818c7b10d5ef923057600e1d50851
## 3. Como executar e testar

### Opção A — Docker Compose com a imagem publicada (é o "deploy")
Requer Docker Desktop.
```powershell
Copy-Item .env.example .env        # edite POSTGRES_PASSWORD e GHCR_IMAGE (usuário em minúsculas)
docker compose up -d --wait
.\scripts\smoke-test.ps1           # Linux/macOS: bash scripts/smoke-test.sh
```
API em `http://localhost:8080` · Scalar em `/scalar/v1`.

### Opção B — Desenvolvimento local (requer .NET 10 SDK)
```powershell
docker compose up -d db
$env:ConnectionStrings__Default = "Host=localhost;Port=5432;Database=medagenda;Username=medagenda;Password=SUA_SENHA"
$env:MIGRATE_ON_STARTUP = "true"
dotnet run --project src/MedAgenda.Api --urls http://localhost:5080
```

### Exemplo de uso
```powershell
$h = @{ "Content-Type" = "application/json" }
$p = Invoke-RestMethod -Method Post -Uri http://localhost:8080/api/patients -Headers $h -Body '{"name":"Maria Silva","email":"maria@email.com","birthDate":"1990-05-20"}'
$d = Invoke-RestMethod -Method Post -Uri http://localhost:8080/api/doctors  -Headers $h -Body '{"name":"Dr. Joao Souza","specialty":"Cardiologia","crm":"CRM-SP-12345"}'
$b = @{ patientId = $p.id; doctorId = $d.id; startsAt = "2026-12-21T10:00:00-03:00"; durationMinutes = 30 } | ConvertTo-Json
Invoke-RestMethod -Method Post -Uri http://localhost:8080/api/appointments -Headers $h -Body $b
```
> Dica: no PowerShell 5.1, evite acentos em corpos JSON enviados com `Invoke-RestMethod`; use o Scalar ou o `curl`.

### Executar os testes
```powershell
docker compose up -d db
docker exec medagenda-db psql -U medagenda -d postgres -c "CREATE DATABASE medagenda_tests;"
$env:TEST_DB_CONNECTION = "Host=localhost;Port=5432;Database=medagenda_tests;Username=medagenda;Password=SUA_SENHA"
dotnet test
```

## 4. Estratégia de versionamento (GitHub Flow)

- `main` é sempre estável e implantável. Está **protegida por ruleset**: só recebe código por **Pull Request** com o check `Build e testes` aprovado.
- Todo trabalho nasce em branch curta: `feature/...`, `fix/...`, `ci/...`, `docs/...`, `test/...`.
- **Commits** no padrão Conventional Commits (`feat:`, `fix:`, `test:`, `ci:`, `build:`, `docs:`, `chore:`).
- Integração por **Pull Request** com template (o quê, por quê, como foi testado, decisões) e revisão registrada em *Files changed*. Merge com *merge commit*, para preservar o histórico de commits.
- **Releases** são tags semânticas (`v1.0.0`, `v1.1.0`) que disparam a publicação da imagem com a versão.

*Por que GitHub Flow e não GitFlow?* Há um único ambiente e entrega contínua a partir da `main`. GitFlow (develop/release/hotfix) acrescentaria cerimônia sem benefício neste contexto.

> Projeto **individual**: a colaboração é evidenciada pelo fluxo completo de branches, Pull Requests, revisões próprias e checks obrigatórios.

## 5. Pipeline de CI/CD

```mermaid
flowchart LR
  A["Push / Pull Request"] --> B["Build e testes"]
  A --> S["Segurança: dependências, CodeQL, Trivy"]
  B --> C["Imagem Docker"]
  C -->|"push na main ou tag v*"| D["Publicar no GHCR"]
  D --> E["Implantação + smoke test"]
```

| Workflow / job | Gatilho | O que faz | Fase |
|---|---|---|---|
| `ci.yml` › **Build e testes** | PR e push na main / tags | checkout → setup .NET (versão do `global.json`) → restore → build → **testes** (com PostgreSQL em service container) → `dotnet publish` → upload dos artefatos | Construção e teste |
| `ci.yml` › **Imagem Docker** | após os testes | constrói a imagem; em push na `main` ou tag `v*` publica no GHCR com tags rastreáveis | Entrega |
| `ci.yml` › **Implantação** | push na `main` / tags | `docker compose up` com a imagem publicada + smoke test | Implantação |
| `security.yml` | PR, push e semanal | dependências NuGet vulneráveis e scan da imagem com Trivy | DevSecOps |
| `codeql.yml` | PR, push e semanal | análise estática do código C# | DevSecOps |

**Distinção das fases:** *construir* = compilar e empacotar · *testar* = validar o comportamento · *entregar* = publicar o artefato versionado no registro · *implantar* = executar esse artefato num ambiente.

## 6. Testes automatizados

**21 testes xUnit** (`dotnet test`):
- **10 unitários** — regras de negócio: agendar, passado, fim de semana, horário comercial, cancelamento com e sem antecedência, conclusão antes do início, sobreposição e consultas "coladas" (limite).
- **11 de integração** — sobem a API completa em memória (`WebApplicationFactory`) contra um **PostgreSQL real**: health, versão, cadastro, duplicidade (409), validação (422), agendamento, conflito de horário, fim de semana, paciente inexistente (404), cancelamento e estatísticas.

Se um teste falha, `dotnet test` retorna código diferente de zero: o step falha, o job falha e o **merge fica bloqueado**.

## 7. Artefato e rastreabilidade

- **Artefato principal:** imagem Docker (`Dockerfile` multi-stage, sem SDK no runtime, executando como **usuário não-root**), publicada em `ghcr.io/maneirinleo/medagenda`.
- **Tags:** `latest` (main) · `sha-<commit>` (cada push na main) · `X.Y.Z` e `X.Y` (tags `vX.Y.Z`).
- **Rastreabilidade:** a imagem carrega `APP_VERSION` e `GIT_SHA`; `GET /version` informa qual versão e qual commit estão em execução.
- **Artefato secundário:** binários do `dotnet publish` e resultados dos testes (aba *Actions → Artifacts*).

## 8. Estratégia de implantação, atualização e rollback

- **Ambiente:** Docker Compose (API + PostgreSQL com volume persistente). O `docker-compose.yml` **só referencia a imagem publicada**: o que foi testado no CI é exatamente o que roda.
- **Implantar:** `docker compose up -d --wait` (aguarda os healthchecks).
- **Atualizar:** `$env:TAG = "1.1.0"; docker compose up -d --wait`.
- **Rollback:** `$env:TAG = "1.0.0"; docker compose up -d --wait`. As versões antigas permanecem no registro e a imagem é imutável. Verifica-se com `/version` e `/health`.
- **Dados:** o volume do banco não é tocado ao trocar a versão da API. A versão 1.1.0 **não altera o schema**, por isso o rollback é seguro. Para mudanças de schema, usar a estratégia *expand/contract* (migration compatível com as duas versões antes de remover o que ficou obsoleto).
- **No pipeline:** o job `Implantação` executa esse processo automaticamente (ambiente `staging`) e roda o smoke test.
- **Limitações conhecidas:** há breve indisponibilidade ao recriar o contêiner e tudo roda em um único host. Em produção, usar *rolling update* ou *blue/green* (ou Kubernetes) com banco gerenciado.

## 9. Infraestrutura e configuração

**Requisitos:** Docker 24+ com Compose v2 (ou .NET 10 SDK para rodar sem contêiner) · ~500 MB de disco · 1 vCPU e 512 MB de RAM bastam · portas 8080 (API) e 5432 (banco) livres.

**Configuração externa ao código (variáveis de ambiente):**

| Variável | Uso |
|---|---|
| `ConnectionStrings__Default` | conexão com o PostgreSQL |
| `MIGRATE_ON_STARTUP` | aplica migrations ao iniciar (`true`/`false`) |
| `DOCS_ENABLED` | habilita a documentação Scalar |
| `APP_VERSION`, `GIT_SHA` | preenchidas pelo pipeline na imagem |
| `Logging__LogLevel__Default` | nível de log |
| `POSTGRES_USER`, `POSTGRES_PASSWORD`, `POSTGRES_DB` | credenciais do banco no Compose |
| `GHCR_IMAGE`, `TAG`, `HOST_PORT` | imagem, versão e porta da implantação |
| `TEST_DB_CONNECTION` | banco dos testes de integração |

Ambiente **reproduzível**: `docker compose up -d --wait` produz o mesmo resultado em qualquer máquina.

## 10. Segurança (DevSecOps)

| Prática | Como contribui |
|---|---|
| **GitHub Secrets** (`TEST_DB_PASSWORD`) e `GITHUB_TOKEN` | credenciais fora do código, mascaradas nos logs |
| `.env` no `.gitignore` + `.env.example` com placeholders | evita vazar senhas no repositório |
| *Secret scanning* e *push protection* | bloqueia o push de segredos por engano |
| `permissions:` mínimas nos workflows | limita o dano se um passo for comprometido |
| `dotnet list package --vulnerable` | detecta dependências com CVEs conhecidas |
| **CodeQL** (SAST) | encontra falhas de segurança no código-fonte |
| **Trivy** na imagem | detecta vulnerabilidades críticas no SO e bibliotecas |
| Contêiner **não-root** + multi-stage | reduz a superfície de ataque |
| **Dependabot** | mantém dependências e actions atualizadas |
| Branch protection (ruleset) | nada chega à `main` sem PR e CI verde |

## 11. Monitoramento e observabilidade

- `GET /health` verifica a aplicação e o PostgreSQL; `GET /health/live` verifica só o processo. O Compose usa o healthcheck: `docker compose ps` mostra `healthy` ou `unhealthy`.
- **Logs estruturados em JSON** no stdout: cada requisição (método, rota, status, duração) e eventos de negócio (consulta agendada, cancelada, conflito). Consulta: `docker compose logs -f api`.
- **Como detectar uma falha após o deploy:** contêiner `unhealthy`, smoke test falhando, `/version` diferente do esperado, ou status 5xx nos logs. Para investigar: `docker compose ps` → `docker compose logs api`.
- *Evolução natural (não implementada):* métricas com Prometheus e dashboard no Grafana.

## 12. Evidências do GitHub Actions

| Evidência | Link |
|---|---|
<<<<<<< HEAD
| Execução **com falha** (teste quebrado de propósito) |  |
| Execução **bem-sucedida** (após a correção) |  |
| Pull Request da falha controlada |  |
=======
| Execução **com falha** (teste quebrado de propósito) | https://github.com/maneirinleo/medagenda/actions/runs/49540256440 |
| Execução **bem-sucedida** (após a correção) | https://github.com/maneirinleo/medagenda/actions/runs/49541287232 |
| Pull Request da falha controlada | https://github.com/maneirinleo/medagenda/pull/6 |
>>>>>>> 027fead48eb818c7b10d5ef923057600e1d50851
| Todas as execuções | https://github.com/maneirinleo/medagenda/actions |
| Pull Requests | https://github.com/maneirinleo/medagenda/pulls?q=is%3Apr |
| Imagem no GHCR | https://github.com/maneirinleo/medagenda/pkgs/container/medagenda |

**Falha demonstrada:** a regra R5 (antecedência mínima de cancelamento) foi alterada de 2 horas para 30 minutos **sem atualizar os testes**. O teste `Cancel_WithLessThanTwoHoursNotice_ThrowsDomainException` falhou no step *Executar testes automatizados*, o job ficou vermelho e o merge foi bloqueado. A causa foi identificada no log do step; a correção restaurou a regra e a nova execução ficou verde.