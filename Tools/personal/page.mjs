// Makes one page out of one file: a person, the ways open to them, the coming years, the narrow places, the next steps, a register that learns.
//
//   node Tools/personal/page.mjs Tools/personal/sample.json OUT.html
//
// The page needs no network and sends nothing anywhere: the engine (paths.mjs) lies inside it, and what is typed in stays in the browser.
// A file about a real person belongs into LocalPersonal/ (ignored by git), never into the repository.
import { readFileSync, writeFileSync } from "node:fs";
import { compare, decides, robust } from "./paths.mjs";

const [, , from, to] = process.argv;
if (!from || !to) { console.error("node page.mjs IN.json OUT.html"); process.exit(2); }
const file = JSON.parse(readFileSync(from, "utf8")), page = file.page ?? {};
const engine = readFileSync(new URL("./paths.mjs", import.meta.url), "utf8").replace(/^export /gm, "");
const esc = s => String(s ?? "").replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;").replace(/"/g, "&quot;");
const text = s => esc(s).replace(/\*\*(.+?)\*\*/g, "<b>$1</b>").replace(/\[(.+?)\]\((https?:[^)]+)\)/g, '<a href="$2" rel="noreferrer">$1</a>');
const chosen = page.chosen ?? Object.keys(file.plans)[0], soon = page.soon ?? 23;

const lives = compare(file, { lives: page.lives ?? 4000 });
const [own, kept] = decides(file, chosen, [x => x.free[soon], x => x.end[2]], { lives: 700 }).map(a => a.slice(0, 10));
const [sturdy, sturdyMoney] = robust(file, [x => x.free[soon], x => x.end[2]], { worlds: page.worlds ?? 300, lives: 120 });
const out = { lives, own, kept, sturdy, sturdyMoney };

const list = (a, cls = "") => a?.length ? `<ul class="${cls}">${a.map(x => `<li>${text(x)}</li>`).join("")}</ul>` : "";
const section = (id, title, lead, body) => body ? `<section id="${id}"><h2>${esc(title)}</h2>${lead ? `<p class="lead">${text(lead)}</p>` : ""}${body}</section>` : "";

const short = page.short ? `<div class="short">${page.short.map(x => `<div class="cut"><div class="big">${esc(x.big)}</div><p>${text(x.text)}</p></div>`).join("")}</div>` : "";
const unknown = page.unknown ? `<div class="ask"><h3>${esc(page.unknown.title)}</h3><p>${text(page.unknown.why)}</p>${page.unknown.list.map((q, i) => `<fieldset data-ask="${i}"><legend>${esc(q.ask)}</legend>${q.options.map((o, j) => `<label><input type="radio" name="ask${i}" value="${j}" ${j === (q.now ?? 0) ? "checked" : ""}> ${esc(o.label)}</label>`).join("")}</fieldset>`).join("")}</div>` : "";
const gates = (page.gates ?? []).map((g, i) => `
<article class="gate cut" id="gate-${i}"><header><span class="nr">${i + 1}</span><h3>${esc(g.name)}</h3><span class="until">${esc(g.until)}</span></header>
<p class="scarce">${text(g.scarce)}</p>
<dl>${[["Who pays", g.who], ["What they pay", g.price], ["Usual share", g.usual], ["What you bring", g.edge], ["What speaks against it", g.against], ["Law behind it", g.law]].filter(([, x]) => x?.length).map(([k, x]) => `<dt>${k}</dt><dd>${Array.isArray(x) ? list(x) : text(x)}</dd>`).join("")}</dl>
${g.test ? `<div class="test"><b>Test:</b> ${text(g.test.what)}<br><b>Costs:</b> ${text(g.test.cost)} <b>Stop if:</b> ${text(g.test.stop)}</div>` : ""}</article>`).join("");
const next = page.next ? `<ol class="steps">${page.next.map(s => `<li class="cut"><div class="when">${esc(s.when)}</div><div><b>${text(s.do)}</b><p>${text(s.how)}</p>${s.stop ? `<p class="stop">Stop or change if: ${text(s.stop)}</p>` : ""}</div></li>`).join("")}</ol>` : "";
const register = page.register ? `<table class="reg"><thead><tr><th>Question</th><th>By</th><th class="n">Chance</th><th>What settles it</th></tr></thead><tbody>${page.register.map(q => `<tr><td>${text(q.q)}</td><td>${esc(q.by)}</td><td class="n">${esc(q.chance)}</td><td>${text(q.settles)}</td></tr>`).join("")}</tbody></table>` : "";
const tally = page.tally ? `<div class="tally cut"><h3>${esc(page.tally.title)}</h3><p>${text(page.tally.text)}</p><table><thead><tr><th>What was asked</th><th class="n">Asked</th><th class="n">Said yes</th><th>Usual share</th><th>With your own count</th></tr></thead><tbody>${page.tally.rows.map((r, i) => `<tr data-row="${i}"><td>${esc(r.name)}</td><td class="n"><input type="number" min="0" value="0" aria-label="asked"></td><td class="n"><input type="number" min="0" value="0" aria-label="said yes"></td><td>${esc((100 * r.mean).toFixed(r.mean < 0.02 ? 1 : 0))} of 100</td><td class="learnt"></td></tr>`).join("")}</tbody></table></div>` : "";
const laws = page.laws ? `<div class="laws">${page.laws.map(l => `<div class="law cut"><h3>${esc(l.name)}</h3><code>${esc(l.formula)}</code><p>${text(l.says)}</p><p class="trust">${text(l.trust)}</p></div>`).join("")}</div>` : "";
const knobs = (page.knobs ?? own.slice(0, 6).map(x => ({ path: x.path }))).map(k => { let o = file; for (const p of k.path.split(".")) o = o[p]; return { ...k, name: k.name ?? o.name, v: o.v, lo: o.lo, hi: o.hi }; });

const html = `<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><meta name="robots" content="noindex"><title>${esc(page.title ?? "The next sixty months")}</title>
<style>
:root{--ground:#07090c;--panel:#0d1218;--line:#1d2732;--ink:#eaf0f5;--dim:#a3b1be;--faint:#6d7b89;--mind:#5aa9ff;--deep:#1f5fa8;--steel:#8fa3b5;--gold:#e8b84d;--matter:#ff6a4d;--cut:14px}
*{box-sizing:border-box}html{background:var(--ground);color:var(--ink);font:16px/1.55 system-ui,"Segoe UI",Inter,Roboto,sans-serif}body{margin:0 auto;max-width:1120px;padding:40px 22px 90px}
h1{font-size:clamp(30px,5vw,50px);line-height:1.08;letter-spacing:-.02em;margin:0 0 10px;font-weight:650}h2{font-size:27px;letter-spacing:-.01em;margin:72px 0 6px;font-weight:620}h3{font-size:18px;margin:0 0 6px;font-weight:620}
p{margin:6px 0;max-width:74ch}.lead{color:var(--dim);margin-bottom:18px}a{color:var(--mind)}ul{margin:4px 0;padding-left:18px}li{margin:3px 0}b{font-weight:640}
.cut{background:var(--panel);clip-path:polygon(0 0,calc(100% - var(--cut)) 0,100% var(--cut),100% 100%,var(--cut) 100%,0 calc(100% - var(--cut)));padding:18px 20px}
.short{display:grid;grid-template-columns:repeat(auto-fit,minmax(240px,1fr));gap:14px;margin:26px 0}.short .big{font-size:32px;font-weight:660;letter-spacing:-.02em;color:var(--mind);line-height:1.1}.short p{color:var(--dim)}
.ask{border-left:3px solid var(--mind);padding:4px 0 4px 18px;margin:26px 0}fieldset{border:0;padding:0;margin:12px 0}legend{font-weight:600;padding:0;margin-bottom:4px}label{display:inline-block;margin-right:18px;color:var(--dim);cursor:pointer}input[type=radio]{accent-color:var(--mind)}
.plans{display:grid;grid-template-columns:repeat(auto-fit,minmax(138px,1fr));gap:8px;margin:14px 0}.plans button{font:inherit;text-align:left;display:flex;flex-direction:column;justify-content:flex-start;color:var(--dim);background:var(--panel);border:0;padding:11px 14px;cursor:pointer;clip-path:polygon(0 0,calc(100% - 10px) 0,100% 10px,100% 100%,0 100%)}.plans button b{display:block;color:var(--ink);line-height:1.25}.plans button small{display:block;line-height:1.35;margin-top:4px;color:var(--faint)}.plans button[aria-pressed=true]{background:#10263d}.plans button[aria-pressed=true] b{color:#fff}.plans button:focus-visible,input:focus-visible{outline:2px solid var(--mind);outline-offset:2px}
.two{display:grid;grid-template-columns:1fr 1fr;gap:18px}@media(max-width:860px){.two{grid-template-columns:1fr}}figure{margin:0;display:flex;flex-direction:column}figcaption{color:var(--dim);font-size:15px;margin-bottom:8px}.two>figure>figcaption{min-height:2.9em;display:flex;align-items:flex-end}svg{width:100%;height:auto;display:block;overflow:visible}svg text{fill:var(--dim);font-size:13px}svg .hi{fill:var(--ink);font-weight:600}
.knobs{display:grid;grid-template-columns:repeat(auto-fit,minmax(240px,1fr));gap:12px 26px;margin:20px 0}.knobs label{display:grid;grid-template-columns:1fr auto;column-gap:18px;align-items:end;margin:0;font-size:15px;line-height:1.35}.knobs output{color:var(--ink);font-variant-numeric:tabular-nums}.knobs input{grid-column:1/-1;width:100%;accent-color:var(--mind)}
table{border-collapse:collapse;width:100%;font-size:15px}.wide{overflow-x:auto}th{text-align:left;color:var(--faint);font-weight:500;padding:6px 12px 6px 0;border-bottom:1px solid var(--line);vertical-align:bottom}td{padding:9px 12px 9px 0;border-bottom:1px solid var(--line);vertical-align:top}.n{text-align:right;font-variant-numeric:tabular-nums;white-space:nowrap}tr.on td{background:#10263d}#table td:first-child{min-width:190px;padding-left:10px}#table th:first-child{padding-left:10px}#table th,#table td{padding-right:16px}#table td:last-child,#table th:last-child{padding-right:10px}
.gate{margin:14px 0}.gate header{display:flex;gap:14px;align-items:baseline;flex-wrap:wrap}.gate .nr{font-size:26px;color:var(--mind);font-weight:660}.gate .until{margin-left:auto;color:var(--dim);font-size:15px}.gate .scarce{font-size:18px}dl{display:grid;grid-template-columns:150px 1fr;gap:6px 16px;margin:12px 0}dt{color:var(--faint)}dd{margin:0}@media(max-width:640px){dl{grid-template-columns:1fr}}.test{border-top:1px solid var(--line);padding-top:10px;margin-top:8px}
.steps{list-style:none;padding:0;margin:0}.steps li{display:grid;grid-template-columns:130px 1fr;gap:16px;margin:10px 0}.steps .when{color:var(--mind);font-weight:620}.stop{color:var(--dim)}@media(max-width:640px){.steps li{grid-template-columns:1fr}}
.tally{margin-top:18px}.tally input{width:78px;font:inherit;color:var(--ink);background:#0a0e13;border:1px solid var(--line);padding:5px 8px;text-align:right}.laws{display:grid;grid-template-columns:repeat(auto-fit,minmax(300px,1fr));gap:14px}.law code{display:block;font:15px/1.5 ui-monospace,Menlo,Consolas,monospace;color:#cfe3f8;margin:4px 0 8px;white-space:pre-wrap}.trust{color:var(--faint);font-size:15px}
.weak{color:var(--dim)}footer{margin-top:70px;color:var(--faint);font-size:14px}.tip{position:fixed;pointer-events:none;background:#111a24;color:var(--ink);padding:8px 11px;font-size:14px;line-height:1.45;opacity:0;transition:opacity .08s;z-index:9;max-width:280px}
</style></head><body>
<header><h1>${esc(page.title ?? "The next sixty months")}</h1><p class="lead">${text(page.lead ?? "")}</p></header>
${short}${unknown}
${section("lives", page.livesTitle ?? "The same life, thousands of times", page.livesLead ?? "Each plan is lived thousands of times, month by month, with the same luck where that is possible.", `<div class="plans" id="plans"></div><div class="two"><figure><figcaption>Of 100 lives: how many pay for a life of their own</figcaption><div id="free"></div></figure><figure><figcaption id="fanTitle"></figcaption><div id="fan"></div></figure></div><h3 style="margin-top:26px">Move what you doubt</h3><div class="knobs" id="knobs"></div><div class="wide"><table id="table"></table></div><p class="lead">${text(page.tableNote ?? "")}</p>`)}
${section("decides", page.decidesTitle ?? "What decides", page.decidesLead ?? "Each number is moved from its low to its high end, all others stay. The longer the bar, the more hangs on it.", `<div class="two"><figure><figcaption>Of 100 lives on their own feet after ${soon + 1} months</figcaption><div id="own"></div></figure><figure><figcaption>Money kept after sixty months, the middle life</figcaption><div id="keptBars"></div></figure></div>`)}
${section("world", page.worldTitle ?? "Where the world goes", page.worldLead, page.world ? `<div class="two"><div><h3>Gets cheaper</h3>${list(page.world.cheap)}</div><div><h3>Stays scarce beside it</h3>${list(page.world.scarce)}</div></div><figure style="margin-top:24px"><figcaption>${text(page.world.caption ?? "How long each place stays narrow")}</figcaption><div id="narrow"></div></figure>` : "")}
${section("gates", page.gatesTitle ?? "Narrow places within reach", page.gatesLead, gates)}
${section("circles", page.circlesTitle ?? "Between which circles", page.circlesLead, page.circles ? `<div id="circlesFig"></div>${list(page.circles.text)}` : "")}
${section("next", page.nextTitle ?? "The next thirty days", page.nextLead, next)}
${section("register", page.registerTitle ?? "Your own register", page.registerLead, register + tally)}
${section("laws", page.lawsTitle ?? "The laws behind it", page.lawsLead, laws)}
${section("weak", page.weakTitle ?? "What is weak here", "", page.weak ? `<div class="weak">${list(page.weak)}</div>` : "")}
<footer>${text(page.foot ?? "")}</footer><div class="tip" id="tip" role="status"></div>
<script type="application/json" id="file">${JSON.stringify({ person: file.person, world: file.world, ways: file.ways, plans: file.plans, start: file.start, page: { unknown: page.unknown, world: page.world, circles: page.circles, tally: page.tally } }).replace(/</g, "\\u003c")}</script>
<script type="application/json" id="done">${JSON.stringify({ ...out, chosen, soon, knobs }).replace(/</g, "\\u003c")}</script>
<script type="module">
${engine}
const F = JSON.parse(document.getElementById("file").textContent), D = JSON.parse(document.getElementById("done").textContent), $ = id => document.getElementById(id);
let chosen = D.chosen, lives = D.lives; const names = Object.fromEntries(Object.entries(F.plans).map(([k, p]) => [k, p.name])), start = Number(F.start.slice(0, 4)), M = 60;
const e = s => String(s).replace(/&/g, "&amp;").replace(/</g, "&lt;");
const usd = x => { const a = Math.abs(x), s = x < 0 ? "−" : ""; return a >= 1e6 ? s + "$" + (a / 1e6).toFixed(1) + "m" : a >= 1000 ? s + "$" + Math.round(a / 1000) + "k" : s + "$" + Math.round(a); };
const month = t => ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"][t % 12] + " " + (start + Math.floor(t / 12));
const tip = $("tip"), show = (ev, html) => { tip.innerHTML = html; tip.style.opacity = 1; const w = tip.offsetWidth; tip.style.left = Math.min(innerWidth - w - 12, ev.clientX + 16) + "px"; tip.style.top = (ev.clientY + 14) + "px"; }, hide = () => { tip.style.opacity = 0; };
const W = 540, H = 340, L = 50, R = 142, T = 12, B = 30, X = t => L + (W - L - R) * t / (M - 1);

function hover(box, make) { const svg = box.querySelector("svg"); svg.addEventListener("pointermove", ev => { const r = svg.getBoundingClientRect(), t = Math.max(0, Math.min(M - 1, Math.round(((ev.clientX - r.left) / r.width * W - L) / (W - L - R) * (M - 1)))); const line = svg.querySelector(".at"); line.setAttribute("x1", X(t)); line.setAttribute("x2", X(t)); line.style.opacity = .6; show(ev, make(t)); }); svg.addEventListener("pointerleave", () => { hide(); svg.querySelector(".at").style.opacity = 0; }); }
const years = () => Array.from({ length: 5 }, (_, i) => '<text x="' + X(i * 12) + '" y="' + (H - 8) + '">' + (start + i) + "</text>").join("");

// moves labels off each other, keeping their order: at least a gap between two, none below the lowest place
function apart(a, gap, high, low) { a.sort((p, q) => p.y - q.y); a.forEach((x, i) => { x.y = Math.max(x.y, i ? a[i - 1].y + gap : high); }); for (let i = a.length - 1, y = low; i >= 0; i--, y -= gap) a[i].y = Math.min(a[i].y, y); return a; }

function drawFree() {
  const Y = v => T + (H - T - B) * (1 - v), ends = Object.entries(lives).map(([k, x]) => ({ k, y: Y(x.free[M - 1]) })).sort((a, b) => a.y - b.y);
  apart(ends, 16, T + 4, H - B + 4);
  const order = Object.keys(lives).filter(k => k !== chosen).concat(chosen);
  $("free").innerHTML = '<svg viewBox="0 0 ' + W + " " + H + '" role="img" aria-label="Share of lives on their own feet, by month">' + [0, 25, 50, 75, 100].map(v => '<line x1="' + L + '" x2="' + (W - R) + '" y1="' + Y(v / 100) + '" y2="' + Y(v / 100) + '" stroke="var(--line)"/><text x="' + (L - 8) + '" y="' + (Y(v / 100) + 4) + '" text-anchor="end">' + v + "</text>").join("") + years() +
    order.map(k => '<polyline fill="none" stroke="' + (k === chosen ? "var(--mind)" : "var(--steel)") + '" stroke-opacity="' + (k === chosen ? 1 : .45) + '" stroke-width="' + (k === chosen ? 3 : 1.6) + '" points="' + lives[k].free.map((v, t) => X(t).toFixed(1) + "," + Y(v).toFixed(1)).join(" ") + '"/>').join("") +
    ends.map(x => '<text class="' + (x.k === chosen ? "hi" : "") + '" x="' + (W - R + 8) + '" y="' + (x.y + 4) + '">' + e(short(x.k)) + "</text>").join("") + '<line class="at" y1="' + T + '" y2="' + (H - B) + '" stroke="var(--ink)" style="opacity:0"/></svg>';
  hover($("free"), t => "<b>" + month(t) + "</b><br>" + Object.keys(lives).sort((a, b) => lives[b].free[t] - lives[a].free[t]).map(k => (k === chosen ? "<b>" : "") + e(names[k]) + ": " + Math.round(100 * lives[k].free[t]) + (k === chosen ? "</b>" : "")).join("<br>"));
}
const short = k => F.plans[k].short ?? names[k];

function drawFan() {
  const q = lives[chosen].money, hi = Math.max(...q.map(x => x[4]), 1000), lo = Math.min(...q.map(x => x[0]), 0), Y = v => T + (H - T - B) * (hi - v) / (hi - lo);
  const step = [5e3, 1e4, 2e4, 5e4, 1e5, 2e5, 5e5, 1e6, 2e6, 5e6].find(s => (hi - lo) / s <= 6) ?? 1e7, ticks = []; for (let v = Math.ceil(lo / step) * step; v <= hi; v += step) ticks.push(v);
  const band = (a, b, o) => '<polygon fill="var(--mind)" fill-opacity="' + o + '" points="' + q.map((x, t) => X(t).toFixed(1) + "," + Y(x[b]).toFixed(1)).join(" ") + " " + q.map((x, t) => X(t).toFixed(1) + "," + Y(x[a]).toFixed(1)).reverse().join(" ") + '"/>';
  $("fanTitle").textContent = "Money kept under “" + names[chosen] + "”: the middle life, and where 5 and 8 of 10 lives lie";
  $("fan").innerHTML = '<svg viewBox="0 0 ' + W + " " + H + '" role="img" aria-label="Money kept, by month">' + ticks.map(v => '<line x1="' + L + '" x2="' + (W - R) + '" y1="' + Y(v) + '" y2="' + Y(v) + '" stroke="' + (v === 0 ? "var(--faint)" : "var(--line)") + '"/><text x="' + (L - 8) + '" y="' + (Y(v) + 4) + '" text-anchor="end">' + usd(v) + "</text>").join("") + years() + band(0, 4, .16) + band(1, 3, .26) +
    '<polyline fill="none" stroke="var(--mind)" stroke-width="3" points="' + q.map((x, t) => X(t).toFixed(1) + "," + Y(x[2]).toFixed(1)).join(" ") + '"/>' + apart([[4, "best tenth"], [2, "middle"], [0, "worst tenth"]].map(([i, w]) => ({ i, w, y: Y(q[M - 1][i]) })), 18, T + 4, H - B + 4).map(x => '<text class="' + (x.i === 2 ? "hi" : "") + '" x="' + (W - R + 8) + '" y="' + (x.y + 4) + '">' + usd(q[M - 1][x.i]) + " " + x.w + "</text>").join("") + '<line class="at" y1="' + T + '" y2="' + (H - B) + '" stroke="var(--ink)" style="opacity:0"/></svg>';
  hover($("fan"), t => "<b>" + month(t) + "</b><br>best tenth above " + usd(q[t][4]) + "<br><b>middle " + usd(q[t][2]) + "</b><br>worst tenth below " + usd(q[t][0]));
}

function drawTable() {
  const when = t => t === Infinity || t === null || t > 200 ? "never" : t < 1 ? "first month" : "month " + Math.round(t + 1);
  $("table").innerHTML = "<thead><tr><th>Plan</th><th class=n>First money,<br>middle life</th><th class=n>Of 100 on own feet, end<br>" + [0, 1, 4].map(i => start + i).join(" / ") + "</th><th class=n>Money kept, end " + (start + 4) + "<br>worst tenth / middle / best</th><th class=n>With what the<br>things are worth</th><th class=n>Had to<br>go back</th><th class=n>Best in … of<br>100 worlds</th></tr></thead><tbody>" +
    Object.entries(lives).sort((a, b) => b[1].free[D.soon] - a[1].free[D.soon]).map(([k, x]) => '<tr class="' + (k === chosen ? "on" : "") + '"><td><b>' + e(names[k]) + "</b></td><td class=n>" + when(x.first.middle) + "</td>" + "<td class=n>" + [11, 23, 59].map(t => Math.round(100 * x.free[t])).join(" / ") + "</td><td class=n>" + [0, 2, 4].map(i => usd(x.end[i])).join(" / ") + "</td><td class=n>" + [0, 2, 4].map(i => usd(x.endWithThings[i])).join(" / ") + "</td><td class=n>" + Math.round(100 * x.back) + "</td><td class=n>" + Math.round(100 * D.sturdy[k].wins) + "</td></tr>").join("") + "</tbody>";
}

function drawPlans() { $("plans").innerHTML = Object.entries(F.plans).map(([k, p]) => '<button data-plan="' + k + '" aria-pressed="' + (k === chosen) + '"><b>' + e(p.name) + "</b><small>" + e(p.what) + "</small></button>").join(""); for (const b of $("plans").children) b.onclick = () => { chosen = b.dataset.plan; draw(); }; }
function draw() { drawPlans(); drawFree(); drawFan(); drawTable(); }

function bars(box, rows, say, scale) {
  if (!box) return; const w = 520, rowH = 44, h = rows.length * rowH + 8, lo = Math.min(...rows.flatMap(r => [r.atLow, r.atHigh])), hi = Math.max(...rows.flatMap(r => [r.atLow, r.atHigh])), x = v => 8 + (w - 90) * (v - lo) / (hi - lo || 1);
  box.innerHTML = '<svg viewBox="0 0 ' + w + " " + h + '" role="img" aria-label="What moves the outcome most">' + '<line x1="' + x(rows[0].base) + '" x2="' + x(rows[0].base) + '" y1="0" y2="' + h + '" stroke="var(--faint)"/>' + rows.map((r, i) => { const a = Math.min(r.atLow, r.atHigh), b = Math.max(r.atLow, r.atHigh), y = i * rowH; return '<g data-i="' + i + '"><rect x="0" y="' + y + '" width="' + w + '" height="' + rowH + '" fill="transparent"/><text x="8" y="' + (y + 16) + '" style="fill:var(--ink)">' + e(r.name) + '</text><rect x="' + x(a) + '" y="' + (y + 23) + '" width="' + Math.max(2, x(b) - x(a)) + '" height="9" fill="var(--mind)"/><text x="' + (x(b) + 7) + '" y="' + (y + 32) + '">' + say(a) + " to " + say(b) + "</text></g>"; }).join("") + "</svg>";
  for (const g of box.querySelectorAll("g")) { g.addEventListener("pointermove", ev => { const r = rows[g.dataset.i]; show(ev, "<b>" + e(r.name) + "</b><br>" + scale(r.lo) + " gives " + say(r.atLow) + "<br>" + scale(r.hi) + " gives " + say(r.atHigh) + "<br>" + ({ counted: "counted", told: "as you told", judged: "judged, ≈" })[r.kind]); }); g.addEventListener("pointerleave", hide); }
}
const num = v => Math.abs(v) >= 1000 ? Math.round(v).toLocaleString("en-GB") : Math.abs(v) < 1 ? String(Number(v.toPrecision(2))) : String(Number(v.toPrecision(3)));
bars($("own"), D.own, v => Math.round(100 * v), num); bars($("keptBars"), D.kept, usd, num);

function narrow() {
  const rows = F.page.world?.narrow; if (!rows || !$("narrow")) return; const w = 1080, rowH = 40, x0 = 300, x1 = 780, y0 = 24, h = y0 + rows.length * rowH + 6, x = y => x0 + (x1 - x0) * (y - start) / 5;
  $("narrow").innerHTML = '<div class="wide"><svg viewBox="0 0 ' + w + " " + h + '" style="min-width:760px" role="img" aria-label="How long each place stays narrow"><defs><linearGradient id="fade"><stop offset="0" stop-color="var(--steel)"/><stop offset="1" stop-color="var(--steel)" stop-opacity="0"/></linearGradient><linearGradient id="fadeb"><stop offset="0" stop-color="var(--mind)"/><stop offset="1" stop-color="var(--mind)" stop-opacity="0"/></linearGradient></defs>' + Array.from({ length: 6 }, (_, i) => '<line x1="' + x(start + i) + '" x2="' + x(start + i) + '" y1="18" y2="' + h + '" stroke="var(--line)"/><text x="' + (x(start + i) + 4) + '" y="13">' + (i < 5 ? start + i : "") + "</text>").join("") + rows.map((r, i) => { const y = y0 + i * rowH, a = x(Math.min(r.sure, start + 5)), b = x(Math.min(r.until, start + 5)), me = r.stand && r.stand !== "no"; return '<g data-i="' + i + '"><rect x="0" y="' + y + '" width="' + w + '" height="' + rowH + '" fill="transparent"/><text class="' + (me ? "hi" : "") + '" x="' + (x0 - 14) + '" y="' + (y + 24) + '" text-anchor="end">' + e(r.name) + '</text><rect x="' + x0 + '" y="' + (y + 12) + '" width="' + Math.max(0, a - x0) + '" height="16" fill="var(--' + (me ? "mind" : "steel") + ')"/><rect x="' + a + '" y="' + (y + 12) + '" width="' + Math.max(0, b - a) + '" height="16" fill="url(#fade' + (me ? "b" : "") + ')"/><text x="' + (x1 + 16) + '" y="' + (y + 24) + '">' + e(r.how) + "</text></g>"; }).join("") + "</svg></div>";
  for (const g of $("narrow").querySelectorAll("g[data-i]")) { g.addEventListener("pointermove", ev => { const r = rows[g.dataset.i]; show(ev, "<b>" + e(r.name) + "</b><br>" + e(r.text ?? "")); }); g.addEventListener("pointerleave", hide); }
}
narrow();

function circles() {
  const c = F.page.circles; if (!c || !$("circlesFig")) return; const w = 1080, h = 380, cx = w / 2, cy = h / 2, n = c.nodes.length;
  const at = c.nodes.map((q, i) => { const a = -Math.PI / 2 + 2 * Math.PI * i / n; return { ...q, x: cx + 330 * Math.cos(a), y: cy + 138 * Math.sin(a) }; });
  $("circlesFig").innerHTML = '<svg viewBox="0 0 ' + w + " " + h + '" role="img" aria-label="Circles and who stands between them">' + at.map(q => '<line x1="' + cx + '" y1="' + cy + '" x2="' + q.x + '" y2="' + q.y + '" stroke="var(--mind)" stroke-width="' + (1 + 5 * q.close) + '" stroke-opacity="' + (.35 + .6 * q.close) + '"/>').join("") + (c.links ?? []).map(([a, b]) => { const p = at.find(q => q.id === a), r = at.find(q => q.id === b); return '<line x1="' + p.x + '" y1="' + p.y + '" x2="' + r.x + '" y2="' + r.y + '" stroke="var(--faint)" stroke-dasharray="2 6"/>'; }).join("") + at.map(q => { const s = 26 + 16 * (q.size ?? .5), pts = Array.from({ length: 6 }, (_, k) => (q.x + s * Math.cos(k * Math.PI / 3)).toFixed(1) + "," + (q.y + s * .86 * Math.sin(k * Math.PI / 3)).toFixed(1)).join(" "); const below = q.y >= cy - 1; return '<polygon points="' + pts + '" fill="#10263d" stroke="var(--mind)" stroke-opacity=".5"/><text class="hi" text-anchor="middle" x="' + q.x + '" y="' + (below ? q.y + s + 17 : q.y - s - 20) + '">' + e(q.name) + '</text><text text-anchor="middle" x="' + q.x + '" y="' + (below ? q.y + s + 34 : q.y - s - 4) + '">' + e(q.text ?? "") + "</text>"; }).join("") + '<circle cx="' + cx + '" cy="' + cy + '" r="17" fill="var(--ink)"/></svg>';
}
circles();

// what is typed in: sliders, the three open facts, the tally
const live = structuredClone({ person: F.person, world: F.world, ways: F.ways, plans: F.plans }), put = (path, v) => { let o = live; const p = path.split("."); for (const k of p.slice(0, -1)) o = o[k]; o[p.at(-1)] = { ...o[p.at(-1)], v }; };
let wait = 0; const again = () => { clearTimeout(wait); wait = setTimeout(() => { lives = compare(live, { lives: 400 }); draw(); setTimeout(() => { lives = compare(live, { lives: 2000 }); draw(); }, 60); }, 90); };
$("knobs").innerHTML = D.knobs.map((k, i) => "<label>" + e(k.name) + "<output>" + num(k.v) + '</output><input type="range" data-i="' + i + '" min="0" max="100" value="' + 100 * (k.v - k.lo) / (k.hi - k.lo) + '"></label>').join("");
for (const s of $("knobs").querySelectorAll("input")) s.oninput = () => { const k = D.knobs[s.dataset.i], v = k.lo + (k.hi - k.lo) * s.value / 100; s.previousElementSibling.textContent = num(v); put(k.path, v); again(); };
for (const f of document.querySelectorAll("[data-ask]")) f.onchange = () => { const q = F.page.unknown.list[f.dataset.ask], o = q.options[f.querySelector("input:checked").value]; for (const [p, v] of Object.entries(o.sets ?? {})) put(p, v); again(); };
const store = "own-tally"; let typed = {}; try { typed = JSON.parse(localStorage.getItem(store) ?? "{}"); } catch { }
for (const tr of document.querySelectorAll(".tally tr[data-row]")) { const r = F.page.tally.rows[tr.dataset.row], [a, y] = tr.querySelectorAll("input"); [a.value, y.value] = typed[r.id] ?? [0, 0]; const f = first => { const l = learnt(r.mean, r.weight, Number(a.value), Math.min(Number(y.value), Number(a.value))); tr.querySelector(".learnt").textContent = (100 * l.mean).toFixed(l.mean < .02 ? 1 : 0) + " of 100 (" + (100 * l.low).toFixed(l.mean < .02 ? 1 : 0) + " to " + (100 * l.high).toFixed(l.mean < .02 ? 1 : 0) + ")"; typed[r.id] = [a.value, y.value]; try { localStorage.setItem(store, JSON.stringify(typed)); } catch { } if (r.path) { put(r.path, l.mean); if (first !== true) again(); } }; a.oninput = y.oninput = f; f(true); }
draw(); if (Object.values(typed).some(([a]) => Number(a) > 0)) again();
</script></body></html>`;
writeFileSync(to, html);
console.log(`${to}: ${Math.round(html.length / 1024)} kB`);
for (const [k, x] of Object.entries(lives)) console.log(k.padEnd(14), `own feet after 12/24/60 months ${[11, 23, 59].map(t => Math.round(100 * x.free[t])).join("/")}`.padEnd(46), `kept ${[0, 2, 4].map(i => Math.round(x.end[i] / 1000) + "k").join(" / ")}`.padEnd(30), `best in ${Math.round(100 * sturdy[k].wins)} (feet) and ${Math.round(100 * sturdyMoney[k].wins)} (money) of 100 worlds`);
