// Writes what the app's scene "Your life" draws of the coming five years: each way with a hundred lives, and the narrow places round one mind.
//   node Tools/personal/ahead.mjs FILE.json OUT.json
// The app looks for ~/.why-personal/ahead.json and falls back to the made-up person. A file about a real person is written there and nowhere else.
import { readFileSync, writeFileSync } from "node:fs";
import { fileURLToPath } from "node:url";
import { life, plain, walk } from "./paths.mjs";

const usd = x => { const a = Math.abs(x) < 50 ? 0 : Math.abs(x), s = x < 0 && a ? "\u2212" : ""; return a >= 1e6 ? s + "$" + (a / 1e6).toFixed(1) + " million" : s + "$" + (a >= 950 ? Math.round(a / 1000) * 1000 : 100 * Math.round(a / 100)).toLocaleString("en-GB"); };
const words = s => String(s ?? "").replace(/\[([^\]]+)\]\([^)]+\)/g, "$1").replace(/\*\*/g, "");
const KNOTS = [0, 5, 11, 17, 23, 29, 35, 41, 47, 53, 59];

export function ahead(file, { lives = 4000, shown = 100 } = {}) {
  const set = plain(file), page = file.page, start = Number(file.start.slice(0, 4)), own = set.person.costOwn, last = start + 4;
  const ways = Object.entries(file.plans).map(([id, p]) => {
    const w = walk(set, plain(p), { lives }), each = Array.from({ length: shown }, (_, n) => life(set, plain(p), n, 60, 3)), q = w.money[59], of100 = v => Math.round(100 * v);
    return { id, name: p.name, short: p.short ?? p.name, what: words(p.what), feet: KNOTS.map(t => Math.round(1000 * w.free[t]) / 1000), money: KNOTS.map(t => w.money[t].map(v => Math.round(v / 100) * 100)), million: w.million,
      lives: each.map(x => ({ m: KNOTS.map(t => Math.round(x.money[t] / 100) * 100), f: KNOTS.map(t => x.free[t] ? "1" : "0").join("") })),
      lines: [`${of100(w.free[59])} of 100 such lives pay their own way at the end of ${last}.`, `The middle one has then kept ${usd(q[2])}, the worst tenth less than ${usd(q[0])}, the best tenth more than ${usd(q[4])}.`,
        w.million > 0 ? `${(100 * w.million).toFixed(w.million < 0.1 ? 1 : 0)} of 100 own a million then, what they made included.` : `Not one of ${lives.toLocaleString("en-GB")} owns a million.`, `${of100(w.back)} of 100 had to go back once.`] };
  });
  const gates = new Map((page.gates ?? []).map(g => [g.name, g])), wide = (r, y) => Math.round(100 * (0.12 + 0.88 * Math.min(1, Math.max(0, (y + 0.5 - r.sure) / Math.max(0.5, r.until - r.sure))))) / 100;
  const list = v => Array.isArray(v) ? v.map(words) : [words(v)];
  const narrow = (page.ring ?? []).map(r => {
    const g = gates.get(r.gate); if (r.gate && !g) throw new Error("no narrow place of that name: " + r.gate);
    return { name: r.name, reach: !!r.reach, sure: r.sure, until: r.until, word: r.until > last + 1 ? "stays narrow" : `narrow until about ${Math.floor(r.sure + 0.5)}`, open: Array.from({ length: 5 }, (_, i) => wide(r, start + i)), tie: r.tie ?? 0, who: r.who ?? "", how: words(r.how), text: words(r.text ?? g?.scarce),
      rows: g ? [["Who pays", g.who], ["What they pay", g.price], ["Usual share", g.usual], ["What you bring", g.edge], ["What speaks against it", g.against], ["Law behind it", g.law]].filter(x => x[1]).map(([k, v]) => ({ k, v: list(v) })) : [],
      test: g?.test ? { what: words(g.test.what), cost: words(g.test.cost), stop: words(g.test.stop) } : null, worth: words(r.worth) };
  });
  return { who: file.who ?? page.title, sample: !!file.madeUp, written: page.written ?? "", start, own, chosen: page.chosen, of: lives,
    dates: KNOTS.map((t, i) => i === 0 ? "Today" : (i % 2 ? "Mid " : "End of ") + (start + Math.floor((i - 1) / 2))),
    heights: [[0, "nothing saved"], [12 * own, "a year of cost saved"], [60 * own, "five years of cost"], [1e6, "a million"]].map(([money, text]) => ({ money, text })), ways, narrow };
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  const [from, to] = process.argv.slice(2); if (!from || !to) { console.error("node Tools/personal/ahead.mjs FILE.json OUT.json"); process.exit(1); }
  const file = JSON.parse(readFileSync(from, "utf8")), out = ahead(file); writeFileSync(to, JSON.stringify(out) + "\n");
  console.log(`${to}: ${out.ways.length} ways, ${out.narrow.length} narrow places, ${Math.round(JSON.stringify(out).length / 1024)} kB`);
}
