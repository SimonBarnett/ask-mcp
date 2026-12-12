---
name: harvest-ask-mcp
description: Harvest Ask support-call playbooks into SimonBarnett/ask-mcp. Use when a repeatable service-call step was learned while processing POST /bob/v1/ask. Priority ERP knowledge stays in priority-mcp.
---

# Harvest Ask support calls

File the lesson on SimonBarnett/ask-mcp. One skill per repeatable support-call step.

- The skill says how the Ask agent reads the oldest open row, works the call, and closes it.
- Do not copy Priority screens, OData, or hours formulas into this repo. Those stay on priority-mcp and load at runtime from the Ask weights row.
- Do not put tokens, passwords, or installation URLs that are customer-specific into the skill body.
