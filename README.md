<div align="center">

# ragtime

**Chat with your documents. Every claim links to its source.**

[![CI](https://github.com/baggelisp/ragtime/actions/workflows/ci.yml/badge.svg)](https://github.com/baggelisp/ragtime/actions/workflows/ci.yml)
![Tests](https://img.shields.io/badge/tests-xUnit%20%C2%B7%20Vitest%20%C2%B7%20Playwright-1e3a34)
[![License: MIT](https://img.shields.io/badge/license-MIT-f4c95d)](LICENSE)

![Asking ragtime about the EU AI Act and opening a cited passage](docs/demo.gif)

</div>

## What it is

A complete retrieval-augmented generation (RAG) app on **React 19**, **.NET 10**
and **Azure OpenAI**, or a **local LLM** with no key and nothing leaving your machine.

Upload a PDF, DOCX, Markdown or text file, or use the preloaded EU AI Act. Ask a
question: the answer streams in word by word, and each claim carries a number
that opens the exact passage it came from. If the documents don't contain the
answer, it says so.

- **Follow-ups and history:** ask on, and return to earlier conversations.
- **Collections:** group your documents and choose which ones a question searches.
- **Agent mode:** the model searches several times and summarises whole documents,
  showing each step.
- **MCP server:** use the same documents from Claude, VS Code or any other MCP
  client: see [docs/mcp.md](docs/mcp.md).
- **English and Greek, light and dark, phone and desktop.**

| Layer | Built with |
|---|---|
| Front end | React 19, TypeScript, Vite, Tailwind CSS, TanStack Query, i18next |
| API | ASP.NET Core 10 minimal API, EF Core, Microsoft.Extensions.AI |
| Search | SQL Server 2025 / Azure SQL `VECTOR` column |
| Models | Azure OpenAI, Ollama, or any OpenAI-compatible server |
| Local run | .NET Aspire |
| Cloud | Azure Container Apps, Bicep, managed identity, GitHub Actions |

## Run locally in 2 commands

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download),
[Node.js 22+](https://nodejs.org) and [Docker](https://www.docker.com).

```bash
git clone https://github.com/baggelisp/ragtime.git && cd ragtime
dotnet run --project src/Ragtime.AppHost
```

.NET Aspire starts SQL Server, the API and the front end. Open
**http://localhost:5173**. The first run downloads SQL Server and two local
models (about 2.6 GB); the header shows when the model is ready.

## Screenshots

Taken from the app running on the local default models.

| Start with the EU AI Act | An answer with its sources |
| --- | --- |
| ![Start page with example questions](docs/screenshots/home.png) | ![Answer with numbered citations and the source below it](docs/screenshots/answer.png) |
| **Search only the collections you tick** | **Agent mode shows each step** |
| ![Question answered from the Recipes collection only](docs/screenshots/collections.png) | ![Agent mode listing the search it ran above its answer](docs/screenshots/agent.png) |

| Dark mode, in Greek | On a phone |
| --- | --- |
| ![Start page in Greek with dark colours](docs/screenshots/dark-greek.png) | <img src="docs/screenshots/phone.png" alt="Answer on a phone with dark colours" width="260"> |

## Choose a model

| Provider | When | Settings |
|---|---|---|
| **Ollama** | Default, no key needed | Uses an Ollama already running on your machine (it can use the GPU), otherwise starts one in Docker. Missing models are pulled for you. |
| **Azure OpenAI** | Hosted | `Provider=AzureOpenAI`, `Endpoint`, and `ApiKey` or a managed identity |
| **OpenAI-compatible** | LM Studio, llama.cpp, vLLM and others | `Provider=OpenAICompatible`, `Endpoint`, `ChatModel`, `EmbeddingModel`, and `SupportsTools=false` if the chat model cannot use tools |

Set them once as user secrets, outside the repo:

```bash
cd src/Ragtime.AppHost

# Another local model
dotnet user-secrets set Ai:ChatModel qwen3:8b

# Azure OpenAI
dotnet user-secrets set Ai:Provider AzureOpenAI
dotnet user-secrets set Ai:Endpoint https://<resource>.openai.azure.com
dotnet user-secrets set Ai:ChatModel <deployment>
dotnet user-secrets set Ai:ApiKey <key>
```

Things to know when you switch:

- **Switching is safe.** Each document remembers which model embedded it:
  samples are embedded again, and vectors of different models are never compared.
- **Questions can cross languages.** The default `embeddinggemma` lets a Greek
  question find an English passage.
- **Bigger chat models answer better.** The default `llama3.2:3b` is small and
  best in English. Pick a larger one for other languages, exact figures and agent mode.
- **Agent mode needs tool use.** Ollama reports whether its model supports it. The
  other providers are assumed to, unless `Ai:SupportsTools` is `false`.

## Architecture

```mermaid
flowchart LR
  UI[React 19 app] -- "POST /api/chat (SSE)" --> API[ASP.NET Core 10 API]
  UI -- "POST /api/documents" --> API
  API -- embeddings + chat --> AI[Azure OpenAI or local LLM]
  API -- vector search --> SQL[(SQL Server / Azure SQL<br/>VECTOR column)]
  Worker[Ingestion worker] -- chunks + embeddings --> SQL
  Worker -- embeddings --> AI
  API -- queue document --> Worker
```

**Ingestion:** extract text → split into chunks of about 800 tokens with 100
overlap → embed → store in SQL. **Question:** embed it → take the 5 closest
chunks with `VECTOR_DISTANCE` → number them in the prompt → stream the answer →
send the citations the answer really used.

<details>
<summary><b>API</b></summary>

| Method | Path | What it does |
|---|---|---|
| `POST` | `/api/documents` | Upload a file; it is ingested in the background |
| `GET` | `/api/documents` | Samples and your own documents, with their status |
| `DELETE` | `/api/documents/{id}` | Delete one of your documents |
| `GET` | `/api/documents/{id}/chunks/{chunkId}` | The full text of a cited passage |
| `POST` | `/api/chat` | `{ "question": "…", "conversationId": null, "collectionIds": null, "mode": "answer" }` → a stream of `token`, `citation`, `tool` (agent mode) and `done` events |
| `GET` | `/api/conversations` | Your conversations |
| `GET`, `DELETE` | `/api/conversations/{id}` | Read or delete one of them |
| `GET`, `POST` | `/api/collections` | The collections you can search; create one |
| `DELETE` | `/api/collections/{id}` | Delete one of yours with its documents |
| `GET` | `/api/model` | Which model answers, and whether it is ready |
| `POST` | `/mcp` | MCP server (Streamable HTTP) with read-only tools: see [docs/mcp.md](docs/mcp.md) |

```
event: token
data: {"text":"The AI Act "}

event: citation
data: {"index":1,"documentId":"…","documentName":"…","chunkId":"…","preview":"…"}

event: done
data: {"conversationId":"…","usage":{"promptTokens":1830,"completionTokens":212}}
```

</details>

## Design decisions

**SQL vector search instead of a vector database.** Documents, chunks and
vectors live in one place: deleting a document removes its vectors in the same
transaction, and "samples plus this visitor's files" is a plain `WHERE` clause.
Exact search over a few thousand chunks takes milliseconds. Millions of chunks
would call for a vector index or a dedicated engine.

**Server-Sent Events instead of WebSockets.** Tokens flow one way. SSE is plain
HTTP: it passes proxies, works with rate limiting and ordinary error responses,
and closing the request cancels the model call.

**One embedding column for every model.** Shorter vectors from local models are
padded with zeros to 1536 dimensions. That leaves cosine distance unchanged and
avoids a schema per model.

**Citations are checked.** Small models often quote one passage and write the
number of another. While the answer streams, the words of each claim are compared
with the passages, and a number that clearly points at the wrong one is corrected.
A claim in the model's own words keeps its number. Numbers of passages that do not
exist stay plain text.

**The agent cannot widen its own reach.** Its three tools only read, and take
nothing but what to look for. Whose documents and which collections they search is
set on the server, so an instruction hidden in a document cannot change it. Each
turn is capped: 6 rounds and 12 calls of tools, 5,000 tokens of tool results, 6
model calls for summaries and 3 minutes.

**Files are parsed in a separate process.** A small crafted PDF can unpack to
gigabytes. The parser runs with its own memory and time limit, so a bad file
fails alone.

## Built for a public demo

- Limits per address: 20 questions an hour and 50 a day, 5 agent turns an hour and 10 a day, 20 uploads a day
- Daily totals for everyone. Agent mode has its own total of 400 model calls a day, so running out of it leaves answer mode working
- An output token cap on every completion, and a monthly budget alert in Azure
- Uploads and conversations are visible only to their visitor and deleted 24 hours after they were created
- Model output is rendered as text: no HTML, links or images
- Requests from other websites are refused, so none can plant a document in your session
- No stored cloud secrets: managed identity in Azure, OIDC from GitHub

## Tests

| Layer | Tools | What runs |
|---|---|---|
| Unit | xUnit | Chunking, extraction, prompt building, citations |
| Integration | xUnit, Testcontainers | The API on a real SQL Server 2025, with a fake model |
| Front end | Vitest, Testing Library | Stream parser, citations, chat state, uploads |
| End to end | Playwright | The whole app on a real local model: ask, stream, cite, open the source |

```bash
dotnet test --project tests/Ragtime.UnitTests
dotnet test --project tests/Ragtime.IntegrationTests   # needs Docker
cd src/web && npm run check
cd e2e && npm ci && npx playwright install chromium && npm test
```

GitHub Actions runs all of it on every pull request.

## Deploy

`infra/` holds the Bicep for Azure Container Apps, Azure SQL (free offer), Azure
OpenAI, Key Vault, monitoring and a budget alert. The deploy workflow stays off
until you configure it: see [docs/deploy.md](docs/deploy.md).

## Contributing

[AGENTS.md](AGENTS.md) has the commands, layout and conventions, for people and
coding agents alike.

## License

[MIT](LICENSE). The sample documents are extracts of Regulation (EU) 2024/1689,
© European Union, reused with attribution: see [samples/NOTICE](samples/NOTICE).
