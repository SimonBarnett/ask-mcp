const fs = require("fs");
const path = require("path");

const appRoot = process.cwd();
const repoRoot = path.resolve(appRoot, "../..");
const sources = [
  path.join(repoRoot, "catalog"),
  path.join(repoRoot, ".grok", "skills"),
];
const outRoot = path.join(appRoot, "catalog");
function rm(dir) {
  if (!fs.existsSync(dir)) return;
  for (const name of fs.readdirSync(dir)) {
    const child = path.join(dir, name);
    if (fs.statSync(child).isDirectory()) rm(child);
    else fs.unlinkSync(child);
  }
  fs.rmdirSync(dir);
}
rm(outRoot);
fs.mkdirSync(outRoot);

function frontMatter(text) {
  const match = text.match(/^---\r?\n([\s\S]*?)\r?\n---/);
  const body = match ? match[1] : "";
  const name = (body.match(/^name:\s*(.+)$/m) || [])[1];
  const description = (body.match(/^description:\s*>?-?\s*([\s\S]*?)(?:\n[a-z]|\n---|$)/m) || [])[1];
  return {
    name: name ? name.trim().replace(/^['"]|['"]$/g, "") : "",
    description: description ? description.replace(/\s+/g, " ").trim() : "",
  };
}

const nodes = [];
for (const source of sources) {
  if (!fs.existsSync(source)) continue;
  for (const name of fs.readdirSync(source)) {
    const dir = path.join(source, name);
    const skillPath = path.join(dir, "SKILL.md");
    if (!fs.existsSync(skillPath) || !fs.statSync(dir).isDirectory()) continue;
    const skillMd = fs.readFileSync(skillPath, "utf8");
    const fm = frontMatter(skillMd);
    const id = fm.name || name;
    const dest = path.join(outRoot, id);
    if (fs.existsSync(dest)) continue;
    fs.mkdirSync(dest);
    fs.writeFileSync(path.join(dest, "SKILL.md"), skillMd);
    fs.writeFileSync(path.join(dest, "meta.json"), JSON.stringify({
      name: id,
      title: id,
      description: fm.description,
      version: "1.0.0",
      topic: "catalog",
    }, null, 2));
    nodes.push({ id: `skill:${id}` });
  }
}

const dataDir = path.join(appRoot, "data");
if (!fs.existsSync(dataDir)) fs.mkdirSync(dataDir);
fs.writeFileSync(path.join(dataDir, "dag.json"), JSON.stringify({ nodes, edges: [] }, null, 2));
if (nodes.length === 0) {
  console.error("sync-skills: no SKILL.md folders under catalog/ or .grok/skills");
  process.exit(1);
}
console.log(`sync-skills: ${nodes.length} skill(s)`);