Depends-on: #1

# Ask agent release

Refs #1 #2

Ship a self-contained Windows `AskAgent.exe` and publish it on an `ask-v*` GitHub release.

## Ultimate objective

An operator can download `AskAgent.exe` from `SimonBarnett/ask-mcp` and that exe starts a support-call turn only with the model and MCP URLs from the shared agentBase Ask row.

## Shape

LOCKED

Primary: app

## Success

| id | metric | target | how measured | fail-when |
| --- | --- | --- | --- | --- |
| S1 | Release asset | tag `ask-v*` lists `AskAgent.exe` | `gh release view <tag> --repo SimonBarnett/ask-mcp --json assets` | workflow green and the asset is missing, or the exe is not a self-contained win-x64 single file |
| S2 | Version exit | `--version` prints the release version and exits 0 | `AskAgent.exe --version` in workflow job `build-ask-agent` | the process calls `GET /bob/v1/ask` or the exit code is not 0 |
| S3 | Embedded icon | PE icon resource matches `launcher/ask.ico` | `python tools/check_pe_icon_resource.py launcher/out/AskAgent.exe` in job `build-ask-agent` | resource missing, default .NET icon, or bytes do not match `ask.ico` |
| S5 | agentBase start | grok starts with the Ask-row model and MCP URLs | `dotnet test launcher.Tests/AskAgent.Tests.csproj -c Release` | grok starts with no model, a hardcoded ask-mcp URL, or the exe parses `/bob/v1/models` itself |

## Stack

.NET 8, self-contained single-file `win-x64`, GitHub Actions job `build-ask-agent` on `windows-latest`, release tag `ask-v*`.

## Architecture

`AskAgent.exe` polls `https://bob.ntsa.uk/bob/v1/ask`, asks sibling `agentbase-cli Ask` for the model and MCP URLs, starts `grok` with those values, then `POST /bob/v1/ask/close`. A missing model or an empty MCP map does not start `grok`. `--version` returns before agentBase and before HTTP.

The question mark is `launcher/ask.ico`, set as `ApplicationIcon`, and read from the exe resource.

Caption: one release asset is the exe the fleet vendors.

```mermaid
flowchart LR
  repo --> ci
  ci --> rel
```

Caption: a turn starts only with the agentBase model and MCP URLs.

```mermaid
flowchart TD
  start --> ver
  ver --> print
  ver --> poll
  poll --> base
  base --> ready
  ready --> grok
  ready --> skip
```
