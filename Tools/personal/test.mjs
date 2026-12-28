// node Tools/personal/test.mjs     does the engine do what it says?
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { decides, dice, firstYear, kept, learnt, life, plain, robust, times, walk } from "./paths.mjs";
import { half, worlds } from "./half.mjs";
import { ahead } from "./ahead.mjs";
import { execFileSync } from "node:child_process";
import { mkdtempSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";

const file = JSON.parse(readFileSync(new URL("./sample.json", import.meta.url)));
const set = (path, v, f = file) => { const c = structuredClone(f); let o = c; const p = path.split("."); for (const k of p.slice(0, -1)) o = o[k]; o[p.at(-1)] = { ...o[p.at(-1)], v }; return c; };
const go = (f, id, lives = 1500) => walk(plain(f), plain(f.plans[id]), { lives });
const tests = {
  "the same seed gives the same life": () => { const s = plain(file); assert.deepEqual(life(s, s.plans.help, 5, 60, 3).money, life(s, s.plans.help, 5, 60, 3).money); },
  "chances come out as asked": () => { const d = dice(1); let b = 0, p = 0, n = 0, m = 0; const N = 40000; for (let i = 0; i < N; i++) { b += d.beta(0.06, 20) / N; p += d.poisson(2.5) / N; n += d.normal() / N; m += d.u() / N; }
    assert(Math.abs(b - 0.06) < 0.002, b); assert(Math.abs(p - 2.5) < 0.04, p); assert(Math.abs(n) < 0.02, n); assert(Math.abs(m - 0.5) < 0.01, m); },
  "who lives on savings stands on own feet, but does not count as earning it": () => { const x = go(set("person.out", true, set("person.cash", 1e6, set("ways.help.asksPerHour", 0))), "help"); assert(x.free[59] > 0.999, x.free[59]); assert.equal(x.paid[5], 0); assert(x.paid[59] < 0.2, x.paid[59]); },
  "who asks nobody sells nothing": () => { const x = go(set("ways.help.asksPerHour", 0), "help"); assert.equal(x.from.help, 0); assert.equal(x.free[59], 0); },
  "more yes, more money": () => { assert(go(set("ways.help.yesWarm", 0.12), "help").from.help > go(set("ways.help.yesWarm", 0.03), "help").from.help * 1.1); },
  "no offers, no job": () => assert.equal(go(set("ways.job.offers", 0), "job").from.job, 0),
  "products come out as counted: 17 in 100 above 1,000 dollars a month, 5 in 100 above 10,000": () => {
    const d = dice(2), y = plain(file).ways.product, N = 60000; let a = 0, b = 0; for (let i = 0; i < N; i++) { const l = Math.exp(y.mu + y.sigma * d.normal()); a += l > 1000 ? 1 : 0; b += l > 10000 ? 1 : 0; }
    assert(Math.abs(a / N - 0.173) < 0.01, a / N); assert(Math.abs(b / N - 0.046) < 0.006, b / N); },
  "taxes take more of each further dollar": () => { const t = plain(file).world.tax; assert.equal(kept(0, t), 0); assert(kept(1000, t) / 1000 > kept(20000, t) / 20000); assert(Math.abs(kept(1500, t) - 1350) < 1e-6); },
  "a slump is there one month in seven or eight": () => { const w = plain(file).world; const share = w.slumpLasts / (w.slumpLasts + 1 / w.slumpStarts); assert(share > 0.11 && share < 0.16, share); },
  "nobody moves out without the reserve": () => { const s = plain(file); for (let n = 0; n < 200; n++) { const x = life(s, s.plans.job, n, 60, 3); if (x.left >= 0) assert(x.money[x.left] + 18000 >= 3 * s.person.costOwn - 1e-6 - 18000); } },
  "scattering costs": () => { const f = set("person.perWay", 0); assert(go(f, "scattered").end[2] >= go(file, "scattered").end[2]); },
  "what decides is sorted and moves something": () => { const [d] = decides(file, "help", [x => x.free[23]], { lives: 300 }); assert(d.length > 20); assert(d[0].moves >= d.at(-1).moves); assert(d[0].moves > 0.05); },
  "drawing the unsure numbers anew gives shares that add up to one": () => { const [r] = robust(file, [x => x.free[23]], { worlds: 20, lives: 40 }); assert(Math.abs(Object.values(r).reduce((a, x) => a + x.wins, 0) - 1) < 1e-9); },
  "who meets nobody new runs out of people to ask": () => { const late = m => { const s = plain(set("ways.help.meets", m)); s.ways.help.yesCold = 0; let a = 0; for (let n = 0; n < 400; n++) a += life(s, { rows: [{ hours: { help: 1 } }] }, n, 60, 3).net.slice(48).reduce((p, q) => p + q, 0) / 400; return a - 12 * s.person.income; }; assert(late(0) < 3000, late(0)); assert(late(0.2) > 15000, late(0.2)); },
  "helping firms full time ends where the counts put it: at most 20 in 100 take in 100,000 dollars a year": () => {
    const s = plain(file); s.world.tax = [[1e12, 0]]; s.person.income = 0; s.person.hours = 35; const y = [];
    for (let n = 0; n < 1500; n++) y.push(life(s, { rows: [{ hours: { help: 1 } }] }, n, 36, 3).net.slice(24).reduce((p, q) => p + q, 0));
    y.sort((a, b) => a - b); const high = y.filter(x => x >= 1e5).length / y.length; assert(high > 0.06 && high < 0.2, high); assert(y[750] > 25000 && y[750] < 75000, y[750]); },
  "going among people makes one known": () => { const s = plain(file), f = h => walk(s, { rows: [{ hours: h }] }, { lives: 300 }).known[59]; assert(f({ product: .5, meet: .5 }) > f({ product: 1 }) + 300); },
  "times changes only what it names": () => { const s = plain(file), t = times(s, { "ways.job.pay": 0.5 }); assert.equal(t.ways.job.pay, s.ways.job.pay / 2); t.ways.job.pay = s.ways.job.pay; assert.deepEqual(t, s); assert.throws(() => times(s, { "ways.job.nothing": 2 })); },
  "a plan may carry its own times": () => { const s = plain(file); assert(walk(s, { ...s.plans.job, times: { "ways.job.pay": 0.5 } }, { lives: 600 }).from.job < 0.6 * walk(s, s.plans.job, { lives: 600 }).from.job); },
  "the register scores what came and names what is due": () => {
    const f = mkdtempSync(tmpdir() + "/register-") + "/r.json"; writeFileSync(f, JSON.stringify({ written: "2026-01-01", questions: [{ id: "a", q: "A", by: "2026-02-01", chance: 0.8, came: true }, { id: "b", q: "B", by: "2026-02-01", chance: 0.4, came: false }, { id: "c", q: "C", by: "2026-03-01", chance: 0.5, came: null }, { id: "d", q: "D", by: "2027-01-01", chance: null, came: null }] }));
    const out = execFileSync("node", [new URL("./register.mjs", import.meta.url).pathname, f, "2026-06-01"], { encoding: "utf8" }); assert(out.includes("2 scored, 1 due, 1 open"), out); assert(out.includes("Mean squared miss 0.100"), out); },
  "what the app draws is what the engine says, and narrow places only ever open": () => { const a = ahead(file, { lives: 400, shown: 5 }), w = walk(plain(file), plain(file.plans.job), { lives: 400 }), j = a.ways.find(x => x.id === "job");
    assert(a.sample && a.dates.length === 11 && j.feet[10] === Math.round(1e5 * w.free[59]) / 1e5 && j.said[10] === Math.round(100 * w.free[59]) && j.lives.length === 5 && j.lives.every(l => l.m.length === 11 && l.f.length === 11)); assert(a.narrow.every(n => n.open.every((v, i) => v <= 1 && v >= (n.open[i - 1] ?? 0)))); },
  "a file begins in a January, for the words count whole years": () => { assert.equal(firstYear({ start: "2027-01" }), 2027); for (const start of ["2026-10", "2027", undefined]) assert.throws(() => firstYear({ start }), /January/); assert.throws(() => ahead({ ...file, start: "2026-10" }, { lives: 2, shown: 1 }), /January/); },
  "the hundred on the screen say what the numbers say": () => { const a = ahead(file, { lives: 1000 });
    for (const w of a.ways) { a.dates.forEach((d, i) => assert(Math.abs(w.lives.filter(l => l.f[i] === "1").length - w.said[i]) <= 1, `${w.id} at ${d}: ${w.lives.filter(l => l.f[i] === "1").length} bright, ${w.said[i]} said`));
      assert(Math.abs(w.lives.filter(l => l.g[10] === "1").length - 100 * w.million) <= 1, w.id + ": gold"); assert(w.lines[0].startsWith("≈" + w.said[10] + " of 100"), w.id + ": " + w.lines[0]);
      assert(w.money[0].every(v => v === a.ways[0].money[0][0]), w.id + " does not begin where the others begin"); } },
  "the app's made-up file is up to date": () => { const kept = JSON.parse(readFileSync(new URL("../../Assets/Resources/Data/personal/sample-ahead.json", import.meta.url))); assert.deepEqual(kept, JSON.parse(JSON.stringify(ahead(file)))); },
  "the six months show only lines, ideas and questions that exist, and every bar stays in its room": () => {
    const page = file.page, esc = s => String(s), html = half(page, esc, esc, file);
    for (const l of page.half.lines) assert(html.includes(l.name), l.id);
    for (const [, left, width] of html.matchAll(/left:([\d.-]+)%;width:([\d.-]+)%/g)) assert(+left >= 0 && +left + +width <= 101, `${left} + ${width}`);
    for (const r of worlds(file, page.half.worlds, 200)) assert(r.cells.length === page.half.worlds.plans.length && r.cells.every(v => v >= 0 && v <= 100), r.name);
    for (const wrong of [{ lines: [{ id: "nobody" }] }, { ideas: [{ id: "nobody" }] }, { signs: [{ id: "nobody" }] }]) assert.throws(() => half({ half: wrong }, esc, esc, file), /nobody/);
  },
  "one's own count moves the usual share, slowly at first": () => { const a = learnt(0.06, 20, 0, 0).mean, b = learnt(0.06, 20, 20, 0).mean, c = learnt(0.06, 20, 20, 5).mean; assert(Math.abs(a - 0.06) < 1e-9); assert(b < a && b > 0.02); assert(c > 0.12); },
};
let bad = 0;
for (const [name, f] of Object.entries(tests)) { try { f(); console.log("ok   ", name); } catch (e) { bad++; console.log("FAIL ", name, "\n      ", e.message.split("\n")[0]); } }
console.log(bad ? `${bad} of ${Object.keys(tests).length} failed` : `all ${Object.keys(tests).length} hold`);
process.exit(bad ? 1 : 0);
