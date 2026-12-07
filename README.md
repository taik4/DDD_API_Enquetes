# 🗳️ API de Enquetes (DDD) — Projeto Final de Integração DevOps

API REST para criar enquetes, publicá-las, receber votos dentro de um prazo e consultar os resultados. Foi construída em .NET 8 seguindo Domain-Driven Design. O objetivo do projeto é mostrar o ciclo DevOps completo: versionamento, CI, testes, artefatos, entrega/implantação, segurança e observabilidade.

> Detalhes da arquitetura DDD, entidades e regras de negócio: [docs/ARQUITETURA.md](docs/ARQUITETURA.md)

## 👥 Integrantes

| Nome | GitHub |
|------|--------|
| Adler Murga | [@AdlerMrF](https://github.com/AdlerMrF) |
| Samuel Maciel Fonseca | [@taik4](https://github.com/taik4) |
| Vinicius | [@Vinicius665a](https://github.com/Vinicius665a) |

## 🧰 Tecnologias e ferramentas

| Área | Ferramenta |
|------|-----------|
| Linguagem / framework | C# · .NET 8 · ASP.NET Core Web API |
| Persistência | Entity Framework Core 8 · Pomelo (MySQL 8) |
| Testes | xUnit |
| Contêineres | Docker (multi-stage) · Docker Compose |
| CI/CD | GitHub Actions |
| Registro de artefatos | GitHub Container Registry (GHCR) · artefatos do Actions |
| Segurança | `dotnet list package --vulnerable` · CodeQL · Dependabot · GitHub Secrets |
| Observabilidade | Health checks (`/health`, `/health/live`) · logs estruturados em JSON |

## 🌐 Endpoints

| Método | Rota | Descrição |
|--------|------|-----------|
| GET | `/api/enquetes` | Lista as enquetes |
| GET | `/api/enquetes/{id}` | Busca uma enquete |
| POST | `/api/enquetes` | Cria uma enquete (status Rascunho) |
| PUT | `/api/enquetes/{id}` | Edita pergunta e prazo |
| DELETE | `/api/enquetes/{id}` | Remove |
| PATCH | `/api/enquetes/{id}/publicar` | Rascunho → Publicada |
| PATCH | `/api/enquetes/{id}/encerrar` | Publicada → Encerrada |
| POST | `/api/enquetes/{id}/votar` | Registra um voto |
| GET | `/api/enquetes/{id}/resultados` | Contagem e percentuais |
| GET | `/health` · `/health/live` | Saúde da aplicação e do banco |

Quando uma regra de negócio é violada, a API responde `400` com `{"erro": "..."}`. Um recurso inexistente retorna `404`.

## ▶️ Como executar

### Opção 1 — Docker Compose (recomendado, ambiente reproduzível)

Pré-requisitos: Docker e Docker Compose.

```bash
cp .env.example .env        # ajuste as senhas
docker compose up -d        # baixa a imagem do GHCR e sobe MySQL + API
curl http://localhost:8080/health
```

O Swagger fica em http://localhost:8080/swagger. Para construir a imagem localmente em vez de baixá-la, use `docker compose up -d --build`.

### Opção 2 — Local com .NET SDK

Pré-requisitos: .NET 8 SDK e um MySQL acessível.

```bash
export ConnectionStrings__DefaultConnection="server=localhost;port=3306;database=EnqueteDb;user=root;password=SUA_SENHA"
dotnet run --project "02 - Serviços/Enquete.Servicos.Api"
```

As migrations do EF Core rodam automaticamente na inicialização.

### Testando a API

```bash
# criar
curl -X POST http://localhost:8080/api/enquetes -H "Content-Type: application/json" \
  -d '{"pergunta":"Melhor linguagem?","prazoInicio":"2026-01-01T00:00:00Z","prazoFim":"2030-01-01T00:00:00Z","opcoes":["C#","Go"]}'
# listar (copie o id)
curl http://localhost:8080/api/enquetes
# publicar, votar e ver resultado
curl -X PATCH http://localhost:8080/api/enquetes/<id>/publicar
curl -X POST http://localhost:8080/api/enquetes/<id>/votar -H "Content-Type: application/json" \
  -d '{"participanteId":"3fa85f64-5717-4562-b3fc-2c963f66afa6","opcaoTexto":"C#"}'
curl http://localhost:8080/api/enquetes/<id>/resultados
```

O arquivo `02 - Serviços/Enquete.Servicos.Api/Enquete.Servicos.Api.http` também tem requisições prontas.

### Configuração (variáveis de ambiente)

| Variável | Uso |
|----------|-----|
| `ConnectionStrings__DefaultConnection` | String de conexão do MySQL (nunca versionada) |
| `MYSQL_ROOT_PASSWORD`, `MYSQL_PASSWORD`, `MYSQL_USER`, `MYSQL_DATABASE` | Credenciais do banco no Compose (`.env`) |
| `IMAGE_TAG` | Versão da imagem a implantar (`latest`, `1.0.0`, `sha-abc1234`) |
| `ENABLE_SWAGGER` | Habilita o Swagger fora de Development |
| `APP_VERSION` | Versão exibida no `/health` (definida no build da imagem) |

## 🌿 Versionamento e branches (GitHub Flow)

- `main` é sempre implantável e protegida: só recebe código por **Pull Request** com o pipeline verde.
- Cada mudança nasce numa branch curta, com prefixo pelo tipo: `feature/`, `fix/`, `chore/`, `ci/`, `docs/`.
- Commits seguem o padrão *Conventional Commits* (`feat:`, `fix:`, `test:`, `ci:`, `docs:`, `chore:`).
- Releases são marcadas com tags SemVer (`v1.0.0`), que geram a imagem versionada.

Escolhemos o GitHub Flow por ser simples, combinar com entrega contínua e, num time pequeno, dispensar as branches longas do GitFlow (`develop`, `release`).

PRs do projeto: [https://github.com/AdlerMrF/DDD_API_Enquetes/pulls?q=is%3Apr](https://github.com/AdlerMrF/DDD_API_Enquetes/pulls?q=is%3Apr)

## ⚙️ Pipeline CI/CD (`.github/workflows/ci-cd.yml`)

Disparado em `push` na `main`, em tags `v*.*.*`, em todo `pull_request` e manualmente.

```
 checkout → setup .NET 8 → restore → build → testes → publish → artefato
                                    │
 verificação de dependências vulneráveis ┘
                                    ▼
             imagem Docker → push GHCR (fora de PR)
                                    ▼
     deploy homologação: docker compose + /health + smoke test
```

| Job | O que faz | Etapa DevOps |
|-----|-----------|--------------|
| **Build e testes** | Checkout, instala o .NET 8, restaura, compila em Release, roda os testes (TRX), executa `dotnet publish` e envia o artefato `enquete-api-<sha>` | Construção + teste |
| **Verificação de segurança** | Falha se algum pacote NuGet (direto ou transitivo) tiver CVE conhecido | DevSecOps |
| **Imagem Docker** | Gera a imagem e publica no GHCR com as tags `sha-<commit>`, `latest` e a versão SemVer | Entrega |
| **Deploy** | Baixa a imagem publicada, sobe com Docker Compose, valida `/health` e faz um teste de fumaça | Implantação |

O workflow `codeql.yml` faz análise estática do código C#. O `dependabot.yml` abre PRs de atualização de NuGet, Actions e imagens Docker.

## 🧪 Testes automatizados

O projeto `06 - Testes/Enquete.Testes` tem **16 casos xUnit** sobre as regras de domínio:

- a enquete nasce como Rascunho; uma pergunta vazia é rejeitada;
- publicar e encerrar respeitam o ciclo de status; não se publica sem opções;
- o voto exige enquete publicada, prazo ativo, opção válida e **um voto por participante**;
- uma enquete encerrada não pode ser editada;
- o cálculo de resultados e percentuais;
- as regras do value object `PrazoDeVotacao`.

```bash
dotnet test Enquete.sln
```

No pipeline, um teste que falha faz o `dotnet test` retornar código ≠ 0, o que derruba o job e bloqueia o PR. Os resultados ficam no artefato `resultados-testes` e no resumo da execução.

## ✅❌ Evidências: execução com sucesso e com falha

| Execução | Resultado | Link |
|----------|-----------|------|
| Pipeline do PR de CI | ✅ sucesso | [run 47725487077](https://github.com/AdlerMrF/DDD_API_Enquetes/actions/runs/47725487077) |
| PR #5: refatoração que removeu a regra de voto único | ❌ falha no teste | [run 47725696468](https://github.com/AdlerMrF/DDD_API_Enquetes/actions/runs/47725696468) |
| PR #5: correção | ✅ sucesso | [run 47725860773](https://github.com/AdlerMrF/DDD_API_Enquetes/actions/runs/47725860773) |

**O que causou a falha:** a refatoração do PR #5 tirou da entidade `Enquete` a verificação de voto duplicado. O job *Build e testes* falhou com:

```
Enquete.Testes.EnqueteTestes.Votar_MesmoParticipanteDuasVezes_DeveLancarExcecao [FAIL]
  Assert.Throws() Failure: No exception was thrown
```

**Como foi identificada:** o PR ficou com o check vermelho. No log do passo *Executar testes automatizados* aparece exatamente o teste e a asserção que falharam.

**Correção:** a regra voltou para a entidade, porque no DDD quem garante as invariantes do agregado é o próprio agregado. O commit de correção disparou um novo pipeline, que passou.

Também houve uma falha real de segurança: a primeira verificação encontrou AutoMapper 12.0.1, MySqlConnector 2.3.5, System.Text.Json 8.0.0 e Caching.Memory 8.0.0 com CVEs. O PR #3 corrigiu isso removendo o AutoMapper e atualizando os demais pacotes.

## 📦 Artefatos

| Artefato | Onde | Identificação |
|----------|------|---------------|
| Imagem Docker | `ghcr.io/adlermrf/ddd_api_enquetes` ([Packages](https://github.com/AdlerMrF/DDD_API_Enquetes/pkgs/container/ddd_api_enquetes)) | `sha-<commit>`, `latest`, `1.0.0` |
| Binários publicados | Aba *Actions* → execução → *Artifacts* | `enquete-api-<sha do commit>` |
| Resultados de testes | Aba *Actions* → *Artifacts* | `resultados-testes` |

```bash
docker pull ghcr.io/adlermrf/ddd_api_enquetes:latest
docker run --rm -p 8080:8080 -e ConnectionStrings__DefaultConnection="server=...;..." ghcr.io/adlermrf/ddd_api_enquetes:latest
```

O `Dockerfile` é multi-stage: o SDK compila e a imagem final usa só o runtime ASP.NET. O container roda como usuário não-root (`$APP_UID`) e carrega labels OCI com a versão e o repositório de origem.

## 🚀 Estratégia de entrega e implantação

- **Construção:** o job *Build e testes* compila e publica o código.
- **Teste:** os testes xUnit e a verificação de segurança rodam a cada push/PR.
- **Entrega:** a imagem imutável é publicada no GHCR com tag por commit (`sha-…`) e por release (`v1.0.0` → `1.0.0`).
- **Implantação:** o servidor alvo roda `docker compose` com a `IMAGE_TAG` desejada. O pipeline faz isso automaticamente num ambiente de homologação efêmero e valida o `/health`.

**Implantação em um servidor:**

```bash
git clone https://github.com/AdlerMrF/DDD_API_Enquetes && cd DDD_API_Enquetes
cp .env.example .env   # senhas reais; o .env não é versionado
IMAGE_TAG=1.0.0 docker compose up -d
```

**Atualização de versão:**

1. Mergear o PR na `main`.
2. Criar a tag com `git tag v1.1.0 && git push --tags`; o pipeline publica `:1.1.0`.
3. No servidor: `IMAGE_TAG=1.1.0 docker compose pull api && IMAGE_TAG=1.1.0 docker compose up -d api`.
4. Conferir com `curl localhost:8080/health`, que mostra a versão em execução.

**Rollback:** basta subir a tag anterior, que continua no registro:

```bash
IMAGE_TAG=1.0.0 docker compose up -d api
```

Os dados do MySQL ficam no volume `mysql-data` e não são afetados pela troca de imagem.

## 🏗️ Infraestrutura

- **Execução via Compose:** Docker 24+ e Docker Compose v2; cerca de 1 GB de RAM para MySQL + API; porta 8080 livre.
- **Execução local:** .NET 8 SDK e MySQL 8.
- **Configuração externa ao código:** variáveis de ambiente e `.env` (modelo em `.env.example`). O `appsettings.json` não contém credenciais.
- **Ordem de inicialização:** o `docker-compose.yml` só inicia a API depois que o healthcheck do MySQL estiver saudável.

## 🔐 Segurança (DevSecOps)

- **Segredos:** nenhuma senha ou token no repositório. O `.env` está no `.gitignore`. O pipeline usa `secrets.GITHUB_TOKEN` para o GHCR e aceita `secrets.MYSQL_ROOT_PASSWORD`/`MYSQL_PASSWORD` para o banco de homologação.
- **Dependências:** o job de segurança bloqueia o pipeline se houver CVE, e o Dependabot mantém os pacotes atualizados.
- **Código:** o CodeQL faz análise estática a cada PR e semanalmente.
- **Imagem:** a imagem final é mínima (só o runtime) e roda como usuário não-root.
- **Permissões:** o `GITHUB_TOKEN` só recebe `packages: write` no job que publica.

Essas práticas levam os problemas de segurança para o início do ciclo (*shift-left*): uma vulnerabilidade é barrada no PR, antes de chegar à imagem ou ao ambiente.

## 📈 Monitoramento e observabilidade

- `GET /health` informa o status geral, a versão e o estado de cada dependência (inclusive o MySQL):
  `{"status":"Healthy","versao":"1.0.0","checks":[{"nome":"self","status":"Healthy"},{"nome":"mysql","status":"Healthy"}]}`
- `GET /health/live` serve como liveness probe (o processo está de pé).
- **Logs estruturados em JSON** no console. O middleware `TratamentoDeErrosMiddleware` registra regras violadas (Warning) e erros inesperados com stack trace (Error), sempre com método e rota.

**Como identificar uma falha depois do deploy:**

1. `curl /health` retorna `Unhealthy` e mostra qual check falhou (por exemplo, `mysql`).
2. `docker compose ps` mostra o estado dos containers.
3. `docker compose logs -f api` mostra as entradas `"LogLevel":"Error"` com o erro.
4. No pipeline, o job *Deploy* falha se o `/health` não ficar saudável e imprime os logs da API.

## 📁 Estrutura

```
02 - Serviços/Enquete.Servicos.Api   → API (controllers, middleware, health checks)
03 - Aplicação/Enquete.Aplicacao     → casos de uso e DTOs
04 - Domínio/Enquete.Dominio         → entidades, value objects e regras
05 - Infra/                          → EF Core/MySQL e injeção de dependências
06 - Testes/Enquete.Testes           → testes xUnit
.github/workflows/                   → CI/CD e CodeQL
Dockerfile · docker-compose.yml · .env.example
```
