// Writes what the app's scene "Your life" draws of the coming five years: each way with a hundred lives, and the narrow places round one mind.
//   node Tools/personal/ahead.mjs FILE.json OUT.json
// The app looks for ~/.why-personal/ahead.json and falls back to the made-up person. A file about a real person is written there and nowhere else.
import { readFileSync, writeFileSync } from "node:fs";
import { fileURLToPath } from "node:url";
import { dice, firstYear, life, plain, times, walk } from "./paths.mjs";

const usd = x => { const a = Math.abs(x) < 50 ? 0 : Math.abs(x), s = x < 0 && a ? "\u2212" : ""; return a >= 1e6 ? s + "$" + (a / 1e6).toFixed(1) + " million" : s + "$" + (a >= 950 ? Math.round(a / 1000) * 1000 : 100 * Math.round(a / 100)).toLocaleString("en-GB"); };
const words = s => String(s ?? "").replace(/\[([^\]]+)\]\([^)]+\)/g, "$1").replace(/\*\*/g, "");
// "Today" is the state before the first month; then each half year's end.
const KNOTS = [-1, 5, 11, 17, 23, 29, 35, 41, 47, 53, 59];
const of100 = v => Math.round(100 * v);

// Which of all the lives stand for them on the screen: a few that together say what all say, at every date. Lives are exchanged one by one
// until as many of them stand on their own feet, own a million at the end, and lie in each part of the money as among all.
function stand(marks, weight, want, shown) {
  const pick = Array.from({ length: shown }, (_, i) => i), used = new Set(pick), sum = want.map((_, i) => pick.reduce((a, n) => a + marks[n][i], 0));
  const miss = s => s.reduce((a, v, i) => a + weight[i] * (v - want[i]) ** 2, 0), luck = dice(1), next = new Float64Array(want.length);
  let gap = miss(sum);
  for (let k = 0; k < 60 * marks.length && marks.length > shown; k++) {
    const i = Math.floor(luck.u() * shown), n = Math.floor(luck.u() * marks.length); if (used.has(n)) continue;
    for (let j = 0; j < want.length; j++) next[j] = sum[j] - marks[pick[i]][j] + marks[n][j];
    const h = miss(next); if (h < gap) { used.delete(pick[i]); used.add(n); pick[i] = n; for (let j = 0; j < want.length; j++) sum[j] = next[j]; gap = h; }
  }
  return pick.sort((a, b) => a - b);
}

// One way: what all its lives say, and the lives that stand for them.
function lived(set, plan, { lives, shown, own }) {
  const mine = plan.times ? times(set, plan.times) : set, w = walk(set, plan, { lives }), start = { money: mine.person.cash - mine.person.debt, free: mine.person.out ? 1 : 0 };
  const all = Array.from({ length: lives }, (_, n) => life(mine, plan, n, 60, 3));
  const money = (x, t) => t < 0 ? start.money : x.money[t], free = (x, t) => t < 0 ? start.free : x.free[t], rich = (x, t) => t < 0 ? 0 : x.money[t] + x.worth[t] >= 1e6 ? 1 : 0;
  const feet = KNOTS.map(t => t < 0 ? start.free : w.free[t]), quantiles = KNOTS.map(t => t < 0 ? Array(5).fill(start.money) : w.money[t]);
  // of those who stand on their own feet at the end, the share whose last year did not bring in what such a year costs
  const saved = all.filter(x => x.free[59] && x.net.slice(48).reduce((a, b) => a + b, 0) < 12 * own).length / lives;
  const marks = all.map(x => Uint8Array.from([rich(x, 59), ...KNOTS.slice(1).flatMap((t, i) => [free(x, t), ...[0, 2, 4].map(q => x.money[t] < quantiles[i + 1][q] ? 1 : 0)])]));
  const share = Array.from(marks[0], (_, j) => marks.reduce((a, m) => a + m[j], 0) / lives), weight = share.map((_, j) => j === 0 || (j - 1) % 4 === 0 ? 30 : 1);
  const each = stand(marks, weight, share.map(v => shown * v), shown).map(n => all[n]);
  return { w, feet, quantiles, saved, lives: each.map(x => ({ m: KNOTS.map(t => Math.round(money(x, t) / 100) * 100), f: KNOTS.map(t => free(x, t) ? "1" : "0").join(""), g: KNOTS.map(t => rich(x, t) ? "1" : "0").join("") })) };
}

// What the card says at the end of a way, in whole sentences. All of it is simulated: "≈".
function said(x, last, lives) {
  const q = x.w.money[59], saved = of100(x.saved), million = x.w.million, back = of100(x.w.back);
  const sum = v => "≈" + usd(Math.abs(v)), has = (v, than) => v < 0 ? `owe ${than === "less" ? "more" : "less"} than ${sum(v)}` : `have kept ${than} than ${sum(v)}`, owns = n => typeof n === "string" || n === 1 ? "owns" : "own";
  const some = of100(million) ? "≈" + of100(million) : "Fewer than 1";
  return [`≈${of100(x.w.free[59])} of 100 such lives stand on their own feet at the end of ${last}.` + (saved > 0 ? ` Of those, ≈${saved} earned less in the last year than it costs and ${saved === 1 ? "lives" : "live"} on savings.` : ""),
    `The middle one ${q[2] < 0 ? "then owes" : "has then kept"} ${sum(q[2])}. The worst tenth ${has(q[0], "less")}, the best tenth ${has(q[4], "more")}.`,
    million > 0 ? `${some} of 100 ${owns(of100(million) || "")} a million then, what they made included.` : `Not one of ${lives.toLocaleString("en-GB")} owns a million.`,
    back > 0 ? `≈${back} of 100 moved out and then ran out of money at least once.` : "Hardly one who moved out ran out of money again."];
}

// What a narrow place is worth, worked out from the rows of page.worth for the way they are about.
function worthOf(file, set, told, lives) {
  if (!told || typeof told === "string") return words(told);
  const about = file.page.worth, id = about.plan ?? file.page.chosen, plan = plain(file.plans[id]);
  const middle = name => { const row = about.rows.find(r => r.name === name); if (!row) throw new Error("no row of page.worth is called " + name); return walk(times(set, row.times ?? {}), plan, { lives }).money[59][2]; };
  const usual = walk(set, plan, { lives }).money[59][2], with_ = middle(told.row), shut = told.closes ? middle(told.closes) : null;
  const n = v => v / usual >= 1.5 ? String(Math.round(v / usual)) : (v / usual).toFixed(1);
  const outcome = usual > 0 && with_ > 0 ? `keeps about ${n(with_)} times as much after five years` : `has kept ${usd(with_)} after five years instead of ${usd(usual)}`;
  // two short sentences: what it does, and what is left of that where the place closes
  const closed = shut === null ? "" : usual > 0 && with_ > 0 ? (shut > 0 ? ` If ${told.closing}: ${n(shut)} times.` : "") : ` If ${told.closing}: ${usd(shut)}.`;
  return `On the way \u201c${plan.name}\u201d: if ${told.if}, the middle life ${outcome}.${closed}`;
}

export function ahead(file, { lives = 4000, shown = 100 } = {}) {
  const set = plain(file), page = file.page, start = firstYear(file), own = set.person.costOwn, last = start + 4;
  const ways = Object.entries(file.plans).map(([id, p]) => {
    const x = lived(set, plain(p), { lives, shown, own });
    return { id, name: p.name, short: p.short ?? p.name, what: words(p.what), feet: x.feet.map(v => Math.round(1e5 * v) / 1e5), said: x.feet.map(of100), money: x.quantiles.map(q => q.map(v => Math.round(v / 100) * 100)), million: x.w.million,
      lives: x.lives, lines: said(x, last, lives) };
  });
  const gates = new Map((page.gates ?? []).map(g => [g.name, g])), wide = (r, y) => Math.round(100 * (0.12 + 0.88 * Math.min(1, Math.max(0, (y + 0.5 - r.sure) / Math.max(0.5, r.until - r.sure))))) / 100;
  const list = v => Array.isArray(v) ? v.map(words) : [words(v)];
  const narrow = (page.ring ?? []).map(r => {
    const g = gates.get(r.gate); if (r.gate && !g) throw new Error("no narrow place of that name: " + r.gate);
    // narrow for sure until `sure`, open to all by `until`: the year between the two is the one said
    return { name: r.name, reach: !!r.reach, sure: r.sure, until: r.until, word: r.until > last + 1 ? `narrow beyond ${last}` : `narrow until about ${Math.round((r.sure + r.until) / 2)}`, open: Array.from({ length: 5 }, (_, i) => wide(r, start + i)), tie: r.tie ?? 0, who: r.who ?? "", how: words(r.how), text: words(r.text ?? g?.scarce),
      rows: g ? [["Who pays", g.who], ["What they pay", g.price], ["Usual share", g.usual], ["What you bring", g.edge], ["What speaks against it", g.against], ["Law behind it", g.law]].filter(x => x[1]).map(([k, v]) => ({ k, v: list(v) })) : [],
      test: g?.test ? { what: words(g.test.what), cost: words(g.test.cost), stop: words(g.test.stop) } : null, worth: worthOf(file, set, r.worth, lives) };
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
