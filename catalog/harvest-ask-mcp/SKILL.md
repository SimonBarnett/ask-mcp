---
name: harvest-ask-mcp
description: Foundation harvest for Ask support-call skills.
---

# harvest-ask-mcp

Ask only processes service calls from `POST /bob/v1/ask`.

1. Read `GET /bob/v1/ask` for the oldest open row.
2. Work that one call with the model and MCP URLs from the agentBase Ask row.
3. `POST /bob/v1/ask/close` with `{"id": <AskId>}` when the call is finished.
4. Read again as soon as the turn ends. When idle, read once a minute.
