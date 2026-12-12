# ask-mcp

Support-call catalog for the Ask agent. Host: `https://ask-mcp.ntsa.uk/mcp`.

Priority ERP knowledge is not in this repo. The Ask weights row loads priority-mcp at runtime.

`AskAgent.exe` reads the oldest open row from `GET https://bob.ntsa.uk/bob/v1/ask` after each turn and once a minute while idle.
