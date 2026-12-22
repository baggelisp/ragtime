# Use ragtime from an MCP client

The API is also an [MCP](https://modelcontextprotocol.io) server, at `/mcp` (Streamable HTTP, stateless). An assistant
can search the documents and read passages; it cannot change anything.

| Tool | Arguments | Returns |
|---|---|---|
| `search_documents` | `query`, `maxResults` (1 to 10, default 5) | The closest passages with document name, ids and text |
| `list_documents` | | The documents that can be searched |
| `read_passage` | `documentId`, `chunkId` | The full text of one passage |

Start the app first (`dotnet run --project src/Ragtime.AppHost`). The addresses below are for that local run.

## Claude Code

```bash
claude mcp add --transport http ragtime http://localhost:5180/mcp
```

## Claude Desktop

The configuration file of Claude Desktop only starts local programs, so use the
[`mcp-remote`](https://www.npmjs.com/package/mcp-remote) bridge (needs Node.js). Under Settings, Developer, Edit Config,
add this to `claude_desktop_config.json`, then restart Claude Desktop:

```json
{
  "mcpServers": {
    "ragtime": {
      "command": "npx",
      "args": ["-y", "mcp-remote", "http://localhost:5180/mcp"]
    }
  }
}
```

## VS Code

Add `.vscode/mcp.json` to your workspace:

```json
{
  "servers": {
    "ragtime": {
      "type": "http",
      "url": "http://localhost:5180/mcp"
    }
  }
}
```

## What a client sees

An MCP client has no visitor session, so the setting `Mcp:Scope` decides.

| `Mcp:Scope` | Documents |
|---|---|
| `Samples` (default) | The preloaded samples |
| `AllDocuments` | The samples and every visitor's uploads |

The Aspire AppHost sets `AllDocuments`, so that on your own machine you can search what you uploaded. Never use it where
others can reach the app. The app refuses to start with `AllDocuments` outside the Development environment or when
`RateLimits:TrustedProxies` is above 0, and in that mode it only answers clients on this machine. A proxy or port
forward on the same machine looks like such a client.

## Limits and safety

- A search calls the embedding model, so it counts as a question: the same hourly and daily limits per client address
  (`RateLimits:QuestionsPerHour`, `QuestionsPerDay`) as in the web app, one count for both, and the same daily total.
- Every tool call, a search included, also counts against `RateLimits:McpToolCallsPerHour` per address, and every
  request against `McpRequestsPerMinute`. A request body may have 64 KB at most.
- A request with an `Origin` header is accepted only when the origin is this machine (`localhost`, `127.0.0.1`,
  `[::1]`). This stops web pages, also through DNS rebinding.
- Document names and passage texts are untrusted: a document may contain text written to steer an assistant. Check what
  your assistant wants to do before you approve it, especially with `AllDocuments` on an app that others have used.
