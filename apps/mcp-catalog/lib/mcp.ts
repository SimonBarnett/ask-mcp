import { listSkills, requiredSkillIds, type SkillRecord } from "./catalog";
import { catalogPublicOrigin } from "./public-origin";

const PROTOCOL = "2024-11-05";
const SERVER = { name: "Ask", version: "0.1.0" };
const TOOLS = [
  {
    name: "list_catalog",
    description: "List skills published from this repository. No secrets; markdown only.",
    inputSchema: { type: "object", properties: {}, additionalProperties: false },
  },
  {
    name: "get_skill",
    description: "Return one skill leaflet. JSON: name, title, version, skillMd, required[], topic.",
    inputSchema: {
      type: "object",
      properties: { name: { type: "string", description: "Skill folder name" } },
      additionalProperties: false,
    },
  },
];

export const corsHeaders = {
  "Access-Control-Allow-Origin": "*",
  "Access-Control-Allow-Methods": "GET, POST, OPTIONS",
  "Access-Control-Allow-Headers": "content-type, authorization",
};

function textResult(text: string) {
  return { content: [{ type: "text", text }] };
}
function jsonResult(obj: unknown) {
  return textResult(JSON.stringify(obj, null, 2));
}

function callTool(name: string, args: Record<string, unknown> | undefined, origin: string) {
  const skillName = typeof args?.name === "string" ? args.name : undefined;
  if (name === "list_catalog") {
    return jsonResult({
      host: origin,
      github: "https://github.com/SimonBarnett/ask-mcp",
      skills: listSkills().map((s) => ({
        name: s.id,
        title: s.meta.title || s.id,
        description: s.meta.description || "",
        version: s.meta.version || "1.0.0",
        topic: s.meta.topic || null,
      })),
    });
  }
  if (name === "get_skill") {
    const all = listSkills();
    const skill: SkillRecord | null = skillName
      ? all.find((s) => s.id.toLowerCase() === skillName.toLowerCase()) || null
      : all.length === 1 ? all[0] : null;
    if (!skill) {
      return { isError: true, ...textResult(skillName ? `unknown skill '${skillName}'` : `name required; catalog has: ${all.map((s) => s.id).join(", ")}`) };
    }
    return jsonResult({
      name: skill.id,
      title: skill.meta.title || skill.id,
      version: skill.meta.version || "1.0.0",
      skillMd: skill.skillMd,
      required: requiredSkillIds(skill.id),
      topic: skill.meta.topic || null,
    });
  }
  return { isError: true, ...textResult(`unknown tool '${name}'`) };
}

export function handleMcp(body: unknown, origin = catalogPublicOrigin()): unknown | null {
  if (!body || typeof body !== "object") {
    return { jsonrpc: "2.0", error: { code: -32600, message: "invalid request" }, id: null };
  }
  const req = body as { id?: unknown; method?: string; params?: unknown };
  const id = "id" in req ? req.id : null;
  const method = String(req.method || "");
  if (method === "initialize") {
    return { jsonrpc: "2.0", id, result: { protocolVersion: PROTOCOL, capabilities: { tools: {} }, serverInfo: SERVER } };
  }
  if (method === "notifications/initialized" || method === "initialized") return null;
  if (method === "tools/list") {
    return { jsonrpc: "2.0", id, result: { tools: TOOLS } };
  }
  if (method === "tools/call") {
    const params = (req.params || {}) as { name?: string; arguments?: Record<string, unknown> };
    return { jsonrpc: "2.0", id, result: callTool(String(params.name || ""), params.arguments, origin) };
  }
  if (method === "ping") return { jsonrpc: "2.0", id, result: {} };
  return { jsonrpc: "2.0", id, error: { code: -32601, message: `method not found: ${method}` } };
}

export function listedToolNames(): string[] {
  return TOOLS.map((tool) => tool.name);
}