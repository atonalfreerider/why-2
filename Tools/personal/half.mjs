// The next six months for one person: what runs and what stands still, what the tested ideas say, the plan by month, the signs that would change it.
//
// Numbers come from two public files: the forecasts for 30 June 2027 (Tools/laws/now/forecasts-2027-06.json) and the graded ideas (Tools/laws/wins/data/ideas.json).
// The person's file only names them (page.half.lines, ideas, signs) and says what follows from each for this one person ("so", "then").
import { existsSync, readFileSync } from "node:fs";
import { plain, times, walk } from "./paths.mjs";

const read = path => { const f = new URL(path, import.meta.url); return existsSync(f) ? JSON.parse(readFileSync(f, "utf8")) : null; };
const TESTED = { strong: "well tested", fair: "holds in part", weak: "weak so far", fell: "tested, and it failed" };

/** 1,234 · 82 · 2.4 · 0.055: three figures at most, and no idle noughts. */
// a chance as the locked pages print it: a half goes to the even number, so 0.485 is 48 and not 49
export const of = p => { const v = +(100 * p).toFixed(6), r = Math.round(v); return v % 1 === 0.5 && r % 2 ? r - 1 : r; };
export const figure = v => { const a = Math.abs(v); if (a >= 1e9) return figure(v / 1e9) + " billion"; if (a >= 1e6) return figure(v / 1e6) + " million"; if (a >= 1000) return Number(v.toPrecision(3)).toLocaleString("en-GB"); return a >= 100 ? String(Math.round(v)) : String(Number(v.toPrecision(2))); };

/** A line of the forecasts as this person's page shows it: how many times as much, or how many of 100. */
export function row(r, now) {
  const l = now?.lines?.[r.id]; if (!l) throw new Error(`the forecasts know no line “${r.id}”`);
  const share = !r.times && /^(%|percent)/.test(l.unit) && [l.now, ...l.eighty].every(v => v >= 0 && v <= 100), by = r.by ?? 1, of = v => share ? v / 100 : Math.log2(Math.max(v / l.now, 1e-9));
  return { ...r, share, name: r.name ?? l.name, unit: r.unit ?? (share ? "of 100" : l.unit), at: { now: of(l.now), mid: of(l.middle), lo: of(l.eighty[0]), hi: of(l.eighty[1]) }, now: figure(l.now * by), mid: figure(l.middle * by), lo: figure(l.eighty[0] * by), hi: figure(l.eighty[1] * by), whole: l.whole ? figure(l.whole * by) : "", factor: l.middle / l.now };
}

/** The same plans lived in other worlds: of 100 lives, how many stand on their own feet at the end. */
export function worlds(file, w, lives) {
  const set = plain(file);
  return w.rows.map(r => ({ ...r, cells: w.plans.map(p => Math.round(100 * walk(times(set, r.times ?? {}), plain(file.plans[p]), { lives }).free.at(-1))) }));
}

export function half(page, esc, text, file) {
  const h = page.half; if (!h) return "";
  const now = read("../laws/now/forecasts-2027-06.json"), known = read("../laws/wins/data/ideas.json"), rows = (h.lines ?? []).map(r => row(r, now));
  // left and right end of a bar in per cent of its room; the scale of "times" reaches as far as the lines do, in steps of two
  const grown = rows.filter(r => !r.share), LO = Math.min(-1, ...grown.map(r => Math.floor(r.at.lo))), HI = Math.max(1, ...grown.map(r => Math.ceil(r.at.hi)));
  const place = (r, v) => Math.max(0, Math.min(100, r.share ? 100 * v : 100 * (v - LO) / (HI - LO))).toFixed(1);
  const steps = Array.from({ length: HI - LO + 1 }, (_, i) => [LO + i === 0 ? "as now" : LO + i > 0 ? 2 ** (LO + i) : { 1: "½", 2: "¼", 3: "⅛" }[-LO - i] ?? "1/" + 2 ** (-LO - i), +(100 * i / (HI - LO)).toFixed(1)]);
  const group = (rs, title, ticks) => rs.length ? `<div class="hgroup"><div class="hrow hhead"><span>${title}</span><div class="hbar">${ticks.map(([t, v]) => `<em style="left:${v}%">${t}</em>`).join("")}</div><span>by the end of June</span></div>${rs.map(r => {
    const a = +place(r, r.at.lo), b = +place(r, r.at.hi);
    return `<div class="hrow"><div><b>${esc(r.name)}</b><br><small>now ${r.now} ${esc(r.unit)}</small></div><div class="hbar">${ticks.map(([, v]) => `<u style="left:${v}%"></u>`).join("")}<i class="span" style="left:${a}%;width:${Math.max(0.8, b - a).toFixed(1)}%"></i><i class="was" style="left:${place(r, r.at.now)}%"></i><i class="mid" style="left:${place(r, r.at.mid)}%"></i></div><div><b>≈ ${r.mid}</b> <small>${r.lo} to ${r.hi}${r.whole ? `<br>${r.whole} if nothing slows it` : ""}</small></div><p class="so">${text(r.so)}</p></div>`; }).join("")}</div>` : "";
  const lines = group(grown, "How many times as much", steps) + group(rows.filter(r => r.share), "Of 100", [["0", 0], ["25", 25], ["50", 50], ["75", 75], ["100", 100]]);
  const ideas = (h.ideas ?? []).map(i => { const k = known?.find(x => x.id === i.id); if (!k) throw new Error(`no idea “${i.id}”`); return `<div class="idea ${k.grade}"><div><b>${esc(k.name)}</b><br><small>${esc(k.who.split(";")[0])}, ${k.year}</small></div><div class="grade">${TESTED[k.grade]}</div><p>${text(i.found ?? k.size ?? k.tests[0].result)} <a href="${esc(k.url)}" rel="noreferrer">Source</a></p><p class="so">${text(i.so)}</p></div>`; }).join("");
  const months = (h.months ?? []).map(m => `<li class="cut"><div class="when">${esc(m.when)}</div><div><b>${text(m.do)}</b><p>${text(m.how)}</p>${m.sign ? `<p class="stop">Done if: ${text(m.sign)}</p>` : ""}</div></li>`).join("");
  const asked = Object.fromEntries((now?.questions ?? []).map(q => [q.id, q]));
  const signs = (h.signs ?? []).map(s => { const q = s.id && asked[s.id]; if (s.id && !q) throw new Error(`no question “${s.id}”`); const p = q ? q.said : s.chance; return `<tr><td>${text(s.if ?? q.text)}</td><td class="n">${p == null ? "" : `≈ ${of(p)} of 100`}</td><td>${text(s.then)}</td></tr>`; }).join("");
  const w = h.worlds, seen = w && worlds(file, w, w.lives ?? page.lives ?? 2000);
  const other = w ? `<h3 class="hh">${esc(w.title)}</h3><p class="lead">${text(w.lead)}</p><div class="wide"><table class="other"><thead><tr><th>${esc(w.head)}</th>${w.plans.map(p => `<th class="n${p === page.chosen ? " mine" : ""}">${esc(file.plans[p].short ?? file.plans[p].name)}</th>`).join("")}</tr></thead><tbody>${seen.map(r => `<tr><td><b>${esc(r.name)}</b>${r.text ? `<br><small>${esc(r.text)}</small>` : ""}</td>${r.cells.map((v, i) => `<td class="n${w.plans[i] === page.chosen ? " mine" : ""}">${v}<i style="width:${v}%"></i></td>`).join("")}</tr>`).join("")}</tbody></table></div>${w.after ? `<p>${text(typeof w.after === "function" ? w.after(seen) : w.after)}</p>` : ""}` : "";
  const voices = h.voices ? `<h3 class="hh">${esc(h.voicesTitle ?? "Who has been right before, and what they say now")}</h3>${h.voicesLead ? `<p class="lead">${text(h.voicesLead)}</p>` : ""}<div class="ideas">${h.voices.map(v => `<div class="idea"><div><b>${esc(v.who)}</b><br><small>${esc(v.record)}</small></div><p class="two">${text(v.says)}</p></div>`).join("")}</div>${h.voicesAfter ? `<p>${text(h.voicesAfter)}</p>` : ""}` : "";
  return `${h.answer ? `<p class="answer">${text(h.answer)}</p>` : ""}${lines}${voices}${other}${h.linesNote ? `<p class="lead">${text(h.linesNote)}</p>` : ""}${ideas ? `<h3 class="hh">${esc(h.ideasTitle ?? "What has been tested")}</h3>${h.ideasLead ? `<p class="lead">${text(h.ideasLead.replace("{ideas}", known.length).replace("{strong}", known.filter(k => k.grade === "strong").length))}</p>` : ""}<div class="ideas">${ideas}</div>` : ""}${months ? `<h3 class="hh">${esc(h.monthsTitle ?? "Month by month")}</h3><ol class="steps">${months}</ol>` : ""}${signs ? `<h3 class="hh">${esc(h.signsTitle ?? "What would change the plan")}</h3>${h.signsLead ? `<p class="lead">${text(h.signsLead)}</p>` : ""}<div class="wide signs"><table><thead><tr><th>If</th><th class="n">Chance until the end of June</th><th>Then</th></tr></thead><tbody>${signs}</tbody></table></div>` : ""}`;
}

export const HALF_STYLE = `
.hgroup{margin:22px 0}.hrow{display:grid;grid-template-columns:minmax(170px,1.1fr) 2fr minmax(150px,.9fr);gap:2px 20px;align-items:center;padding:10px 0;border-bottom:1px solid var(--line)}.hrow small,.idea small{color:var(--faint);font-size:14px}.hhead{color:var(--faint);font-size:14px;border:0;padding-bottom:0}
.hbar{position:relative;height:30px}.hbar em{position:absolute;transform:translateX(-50%);font-style:normal;white-space:nowrap;bottom:0}.hbar u{position:absolute;top:0;bottom:0;width:1px;background:var(--line)}.hbar i{position:absolute}
.hbar .span{top:9px;height:12px;background:var(--steel);opacity:.55;clip-path:polygon(0 0,calc(100% - 5px) 0,100% 5px,100% 100%,5px 100%,0 calc(100% - 5px))}.hbar .mid{top:4px;height:22px;width:5px;margin-left:-2px;background:var(--ink)}.hbar .was{top:9px;height:12px;width:2px;margin-left:-1px;background:var(--faint)}
.so{grid-column:1/-1;color:var(--dim);margin:0}.hh{margin:44px 0 6px}.ideas{margin:14px 0}.idea{display:grid;grid-template-columns:minmax(190px,1.1fr) 120px 2fr;gap:4px 20px;padding:12px 0;border-bottom:1px solid var(--line)}.idea p{margin:0}.idea .grade{color:var(--ink);font-size:15px}.idea.fair .grade{color:var(--dim)}.idea.weak .grade,.idea.fell .grade{color:var(--faint)}.idea .so{grid-column:3}.idea>div:first-child:not(:last-child),.idea .grade{grid-row:span 2}.other .n{width:112px}.other th.n{white-space:normal;vertical-align:bottom}.other td:first-child{min-width:190px}.answer{font-size:21px;line-height:1.5;margin:0 0 18px;max-width:46em}
.idea .two{grid-column:2/-1}.other td{position:relative;min-width:84px;padding-bottom:13px}.other td.n,.other th.n{text-align:right}.other small{color:var(--faint);font-size:14px}.other td i{position:absolute;right:12px;bottom:7px;height:3px;background:var(--steel);opacity:.5;max-width:calc(100% - 12px)}.other .mine{color:var(--ink);font-weight:640}.other .mine i{background:var(--mind);opacity:1}
@media(max-width:860px){.hrow{grid-template-columns:1fr}.hhead span{display:none}.idea{grid-template-columns:1fr}.idea .so,.idea .two{grid-column:1}.signs th.n{white-space:normal;min-width:76px}.signs td:first-child{width:34%}}`;
