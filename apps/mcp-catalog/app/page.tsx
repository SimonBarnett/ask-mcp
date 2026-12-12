import { headers } from "next/headers";
import { SiteFrame } from "../components/SiteFrame";
import { catalogHealth, listSkills } from "../lib/catalog";
import { catalogPublicOrigin } from "../lib/public-origin";

export const runtime = "nodejs";
export const dynamic = "force-dynamic";

export default function Home() {
  const requestHeaders = headers();
  const origin = catalogPublicOrigin({
    host: requestHeaders.get("host"),
    forwardedHost: requestHeaders.get("x-forwarded-host"),
    proto: requestHeaders.get("x-forwarded-proto"),
  });
  const mcpUrl = `${origin}/mcp`;
  const health = catalogHealth();
  const skills = listSkills();
  const github = "https://github.com/SimonBarnett/ask-mcp";
  let body;
  if (health !== "ok") {
    body = (
      <>
        <h1>Ask</h1>
        <p>The skill catalog did not load from ask-mcp.</p>
        <pre>{mcpUrl}</pre>
      </>
    );
  } else {
    body = (
      <>
        <section className="hero">
          <div className="hero-copy">
            <div className="eyebrow">ask-mcp.ntsa.uk</div>
            <h1>Ask</h1>
            <p className="lede">Support-call catalog. Priority ERP knowledge stays in priority-mcp and is loaded at runtime.</p>
            <div className="actions">
              <a className="btn btn-gold" href="https://bob.ntsa.uk/downloads">Downloads</a>
              <a className="btn btn-primary" href={github}>GitHub: ask-mcp</a>
            </div>
          </div>
          <aside className="hero-panel">
            <h2>MCP</h2>
            <p>Connect an MCP client to:</p>
            <pre>{mcpUrl}</pre>
            <div className="stat"><span>Tools</span><code>list_catalog</code></div>
            <div className="stat"><span>One skill</span><code>get_skill</code></div>
            <p>Skills are public markdown from this repository. This host stores no secrets.</p>
          </aside>
        </section>
        <div className="section-title"><h2>Repository</h2></div>
        <p>This catalog is built from <a href={github}>SimonBarnett/ask-mcp</a>.</p>
        <div className="section-title"><h2>Skills ({skills.length})</h2><span>From the repo</span></div>
        <ul className="skill-list">
          {skills.map((skill) => (
            <li key={skill.id}>
              <code>{skill.id}</code> — {skill.meta.description || skill.meta.title}
            </li>
          ))}
        </ul>
      </>
    );
  }
  return (
    <SiteFrame host="ask-mcp.ntsa.uk" tagline="Ask catalog" github={github}>
      {body}
    </SiteFrame>
  );
}