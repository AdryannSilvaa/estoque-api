# 📦 Estoque API

[![ci](https://github.com/AdryannSilvaa/estoque-api/actions/workflows/ci.yml/badge.svg)](https://github.com/AdryannSilvaa/estoque-api/actions/workflows/ci.yml)
![.NET 8](https://img.shields.io/badge/.NET-8-512BD4?logo=dotnet)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-16-4169E1?logo=postgresql&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-pronto-2496ED?logo=docker&logoColor=white)

API REST para **controle de estoque**: cadastro de produtos, entradas, saídas, ajustes de inventário, histórico de movimentações (kardex), custo médio ponderado e relatórios de reposição.

Feita com **ASP.NET Core 8 (Minimal APIs)**, **Entity Framework Core** e **PostgreSQL**, com testes unitários e de integração.

## ✨ Funcionalidades

- CRUD de produtos com **SKU único**, busca, filtro por categoria e **paginação**
- **Entradas**, **saídas** e **ajustes de inventário**, todos registrados no histórico com saldo anterior e posterior
- Bloqueio de **saldo negativo** (retorna `409 Conflict`)
- **Custo médio ponderado** recalculado a cada entrada com custo informado
- **Exclusão lógica**: o produto é desativado e o histórico é preservado
- Relatórios: **resumo** (itens e valor do estoque a custo e a preço de venda) e **reposição** (produtos no mínimo, com sugestão de compra)
- Erros padronizados com **Problem Details (RFC 7807)**
- **Swagger/OpenAPI**, **health check** e **Docker Compose**

## 🧱 Arquitetura

```
src/EstoqueApi/
├── Domain/      # Entidades: Produto, Movimentacao
├── Data/        # DbContext (mapeamento EF Core) e dados iniciais
├── Services/    # Regras de negócio, DTOs e padrão Resultado<T>
├── Endpoints/   # Rotas (Minimal APIs) e conversão Resultado → HTTP
└── Program.cs   # Injeção de dependência e pipeline
tests/EstoqueApi.Tests/
├── EstoqueServiceTests.cs   # regras de estoque (EF Core InMemory)
├── ProdutoServiceTests.cs   # validações
└── ApiTests.cs              # testes de integração HTTP (WebApplicationFactory)
```

**Decisões de projeto**

- As regras ficam nos *services* e retornam `Resultado<T>`, em vez de lançar exceções para casos esperados (ex.: estoque insuficiente). Os endpoints só traduzem o resultado para o status HTTP.
- O saldo do produto **só muda por movimentações**. Produto e movimentação são gravados no mesmo `SaveChanges`, ou seja, na mesma transação.
- O provedor de banco é configurável (`Database:Provider`): **PostgreSQL** em produção e **InMemory** para demonstração rápida e testes.

## ▶️ Como executar

**Com Docker (API + PostgreSQL):**

```bash
docker compose up --build
```

Acesse o Swagger em **http://localhost:8080/swagger**.

**Sem banco de dados (modo demonstração):**

```bash
cd src/EstoqueApi
dotnet run --Database:Provider=InMemory
```

O arquivo [`exemplos.http`](exemplos.http) tem requisições prontas para o VS Code (REST Client) ou o Visual Studio.

## 📡 Endpoints

| Método | Rota | Descrição |
|---|---|---|
| GET | `/api/produtos` | Lista (busca, categoria, abaixoDoMinimo, pagina, tamanhoPagina) |
| GET | `/api/produtos/{id}` | Detalhes |
| POST | `/api/produtos` | Cadastra |
| PUT | `/api/produtos/{id}` | Atualiza dados cadastrais |
| DELETE | `/api/produtos/{id}` | Desativa (só sem saldo) |
| POST | `/api/produtos/{id}/entradas` | Entrada de estoque |
| POST | `/api/produtos/{id}/saidas` | Saída de estoque |
| POST | `/api/produtos/{id}/ajustes` | Ajuste de inventário |
| GET | `/api/produtos/{id}/movimentacoes` | Histórico (filtros `de` e `ate`) |
| GET | `/api/relatorios/resumo` | Totais e valor do estoque |
| GET | `/api/relatorios/reposicao` | Sugestão de compra |
| GET | `/health` | Health check |

## 🧪 Testes

```bash
dotnet test tests/EstoqueApi.Tests
```

O GitHub Actions roda os testes e o build da imagem Docker a cada push.

## Licença

MIT
