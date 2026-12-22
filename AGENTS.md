# ragtime

Chat with your documents: React 19 + .NET 10 + RAG with streaming answers and
citations, on Azure OpenAI or a local LLM.

## Commands

| What | Command |
|---|---|
| Run everything | `dotnet run --project src/Ragtime.AppHost` |
| Build | `dotnet build ragtime.slnx` |
| Unit tests | `dotnet test --project tests/Ragtime.UnitTests` |
| Integration tests (Docker) | `dotnet test --project tests/Ragtime.IntegrationTests` |
| Front end checks | `cd src/web && npm run check` (typecheck, lint, format, unit tests) |
| E2E | `cd e2e && npm test` (starts the whole app) |
| New migration | `dotnet ef migrations add <Name> --project src/Ragtime.Api --output-dir Data/Migrations` |

`TEST_SQL_CONNECTION` points the integration tests at a running SQL Server 2025
instead of starting a container. Each run creates and drops its own database.

## Layout

| Path | Holds |
|---|---|
| `src/Ragtime.AppHost` | .NET Aspire: SQL Server, model server, API and front end |
| `src/Ragtime.Api` | Minimal API, one folder per feature (`Documents/`, `Chat/`, …) |
| `src/Ragtime.Api/Ai` | Provider choice (Azure OpenAI, Ollama, OpenAI-compatible) |
| `src/Ragtime.Api/Data` | `RagtimeDbContext`, entities, migrations |
| `src/web` | React app |
| `samples/` | Preloaded documents |
| `infra/` | Bicep for Azure |

## Invariants

- **Visitors never see each other's data.** Every query on documents, chunks,
  conversations or collections is limited to `SessionId == null` (samples) or
  the caller's own session. Someone else's id answers 404, never 403.
- **Samples are read-only** for visitors.
- **Answers come only from the passages.** A citation is sent only for a
  passage the answer actually referenced.
- **Every completion has an output token cap.**
- **No secrets in the repo.** Azure access uses managed identity.
- The model is only reached through `IChatClient` and `IEmbeddingGenerator`.

## Rules

Read the file for what you are editing:

- `.claude/rules/csharp.md`: anything under `src/Ragtime.*` and `tests/`
- `.claude/rules/typescript-react.md`: anything under `src/web` and `e2e/`
- `.claude/rules/git-workflow.md`: branches, commits, pull requests

Features, fixes and other non-trivial changes go through the `lead` skill
(`.claude/skills/lead/SKILL.md`).
