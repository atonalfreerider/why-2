// Walks through the next sixty months of one person's life, thousands of times for each plan.
// General: it knows nobody. Who the person is, which ways are open and which plans are compared stands in a file (sample.json is made up).
//
//   import { compare, decides, robust } from "./paths.mjs"
//
// Runs in node and, put into a page, in a browser without any network. All money in dollars of the start year, after tax, not invested.
// Each number of the file is {v: value, lo, hi, kind: "counted" | "told" | "judged", from: "..."}; `plain` turns the file into bare numbers.

// ------------------------------------------------------------------ chance

export function dice(seed) {
  let a = seed >>> 0;
  const u = () => { a = (a + 0x6d2b79f5) >>> 0; let t = a; t = Math.imul(t ^ (t >>> 15), t | 1); t ^= t + Math.imul(t ^ (t >>> 7), t | 61); return ((t ^ (t >>> 14)) >>> 0) / 4294967296; };
  const normal = () => Math.sqrt(-2 * Math.log(1 - u())) * Math.cos(2 * Math.PI * u());
  const gamma = k => {
    if (k < 1) return gamma(k + 1) * Math.pow(1 - u(), 1 / k);
    const d = k - 1 / 3, c = 1 / Math.sqrt(9 * d);
    for (;;) { const x = normal(), v = Math.pow(1 + c * x, 3); if (v > 0 && Math.log(1 - u()) < 0.5 * x * x + d - d * v + d * Math.log(v)) return d * v; }
  };
  const beta = (mean, weight) => { const a1 = gamma(Math.max(mean * weight, 1e-6)), b1 = gamma(Math.max((1 - mean) * weight, 1e-6)); return a1 / (a1 + b1); };
  const poisson = m => { if (m <= 0) return 0; if (m > 40) return Math.max(0, Math.round(m + Math.sqrt(m) * normal())); const l = Math.exp(-m); let k = 0, p = u(); while (p > l) { k++; p *= u(); } return k; };
  return { u, normal, beta, poisson };
}

/** The file's numbers without their labels: {v, lo, hi, kind, from} becomes v. */
// The year a file begins. The words count whole years from it on ("End of 2028"), so it has to begin in a January.
export function firstYear(file) { const m = /^(\d{4})-01$/.exec(file.start ?? ""); if (!m) throw new Error('"start" has to be a January, as "2027-01": the years are counted from it'); return Number(m[1]); }

export function plain(o) {
  if (Array.isArray(o)) return o.map(plain);
  if (o && typeof o === "object") return "v" in o ? o.v : Object.fromEntries(Object.entries(o).map(([k, x]) => [k, plain(x)]));
  return o;
}

const WEEKS = 4.33;

/** Taxes and dues on what comes in within a month, roughly: more on each further dollar. */
export function kept(gross, tax) {
  let left = gross, out = 0, from = 0;
  for (const [upto, share] of tax) { const part = Math.max(0, Math.min(gross, upto) - from); out += part * (1 - share); left -= part; from = upto; if (left <= 0) break; }
  return out;
}

// ------------------------------------------------------------------ one life

const holds = (tests, s) => {
  for (const [k, x] of tests) if (!(k === "job" ? s.job === x : k === "cash" ? s.cash >= x : k === "cashBelow" ? s.cash < x : k === "month" ? s.month >= x : k === "before" ? s.month < x :
    k === "steady" ? s.steady >= x : k === "steadyBelow" ? s.steady < x : k === "built" ? s.built === x : false)) return false;
  return true;
};
const WAYS = ["search", "help", "circle", "product", "stipend", "meet"];

/** The rows of a plan, made ready for quick reading: the first row whose conditions hold is what one does in a month. */
const ready = plan => plan.rows.map(r => ({ tests: Object.entries(r.when ?? {}), share: WAYS.map(k => r.hours?.[k] ?? 0), quit: r.quit, least: r.least ?? 0, ships: r.ships ?? 1, spends: r.spends ?? 0 }));

/** One life under one plan. `n` numbers the life, so that all plans meet the same luck where they can. */
export function life(set, plan, n, months, seed, rows = ready(plan)) {
  const { person: P, world: W, ways: Y } = set;
  const fate = dice(seed * 7919 + n * 104729 + 1), d = dice(seed * 6007 + n * 15485863 + 11);
  // what does not change within a life: how good the asks are, how well the things sell, what a job pays
  const yesWarm = fate.beta(Y.help.yesWarm, Y.help.weight), yesCold = fate.beta(Y.help.yesCold, Y.help.weight * 4), buys = fate.beta(Y.circle.buys, Y.circle.weight);
  const payZ = fate.normal(), skill = fate.normal(), windfallAt = fate.u() < Y.windfall.chance ? Math.floor(fate.u() * Y.windfall.within) : -1;
  const slump = new Uint8Array(months); for (let t = 0, r = fate.u() < W.slumpShare ? 1 : 0; t < months; t++) { r = r ? (fate.u() < 1 / W.slumpLasts ? 0 : 1) : (fate.u() < W.slumpStarts ? 1 : 0); slump[t] = r; }
  const ill = new Uint8Array(months); for (let t = 0, left = 0; t < months; t++) { if (left > 0) left--; else if (fate.u() < P.illStarts) left = P.illLasts; ill[t] = left > 0 ? 1 : 0; }

  let cash = P.cash, debt = P.debt, out = P.out ? 1 : 0, job = 0, back = 0, doors = P.doors, warm = Y.help.warm, due = [], monthly = [], pool = Y.circle.pool, made = 0, lastLaunch = -99, launches = 0;
  let things = [], built = 0, stipend = 0, first = -1, left = -1, lean = 0;
  const net = new Float64Array(months), money = new Float64Array(months), free = new Uint8Array(months), paid = new Uint8Array(months), worth = new Float64Array(months), known = new Float64Array(months); let year = 0;
  const from = { job: 0, help: 0, circle: 0, product: 0, stipend: 0, windfall: 0 }, h = new Float64Array(WAYS.length), state = { job: false, cash: 0, month: 0, steady: 0, built: false };

  for (let t = 0; t < months; t++) {
    const bad = slump[t], cost = out ? P.costOwn : P.costNow;
    const mean3 = t ? (net[t - 1] + (net[t - 2] ?? net[t - 1]) + (net[t - 3] ?? net[t - 1])) / 3 : 0;
    state.job = job > 0; state.cash = cash / P.costOwn; state.month = t; state.steady = mean3 / P.costOwn; state.built = things.length > 0;
    let row = rows[rows.length - 1]; for (const x of rows) if (holds(x.tests, state)) { row = x; break; }
    if (row.quit && job) job = 0;
    let hours = P.hours * WEEKS * (ill[t] ? P.illKeeps : 1);
    let gross = 0;

    // a job
    if (job) {
      hours = Math.max(0, hours - Y.job.hours * WEEKS);
      gross += job / 12; from.job += job / 12; doors += Y.job.doors / 12;
      if (d.u() < Y.job.lost * (bad ? W.slumpLoses : 1)) job = 0;
    }
    let open = 0, sum = 0;
    for (let i = 0; i < WAYS.length; i++) { h[i] = i === 0 && job ? 0 : row.share[i]; if (h[i] > 0) { open++; sum += h[i]; } }
    const usable = Math.max(0, hours - open * P.perWay);                             // each open way costs hours before anything is done on it
    for (let i = 0; i < WAYS.length; i++) h[i] = sum ? usable * h[i] / sum : 0;
    const [search, help, circle, product, other, meet] = h;

    // going among people: some of them know afterwards what one does and can be asked; this is where influence begins
    if (meet) { const met = meet * (Y.help.meets ?? 0); warm += met; doors += met; }

    if (search) {
      const rate = Y.job.offers * Math.pow(search / (20 * WEEKS), 0.7) * (bad ? W.slumpAsks : 1);
      if (d.u() < 1 - Math.exp(-rate)) { const pay = Y.job.pay * Math.exp(Y.job.spread * (0.6 * payZ + 0.8 * d.normal())); if (pay >= row.least) { job = pay; doors += 2; } }
    }

    // helping firms or people for pay: first the work that is due, then asking for new
    if (help || due.length || monthly.length) {
      let work = help || usable * 0.3, asking = 0;
      const price = Math.pow(1 - Y.help.drift, t / 12);
      for (const c of monthly) { const need = c.size / Y.help.rate; const give = Math.min(work, need); work -= give; gross += c.size * (need ? give / need : 1); from.help += c.size * (need ? give / need : 1); }
      monthly = monthly.filter(() => d.u() > Y.help.ends * (bad ? 1.5 : 1));
      for (const o of due) { const give = Math.min(work, o.hours); o.hours -= give; work -= give; }
      for (const o of due.filter(o => o.hours <= 0)) { if (d.u() > Y.help.unpaid) { gross += o.size; from.help += o.size; } doors += 1; warm += Y.help.refers; if (d.u() < Y.help.stays) monthly.push({ size: Y.help.monthly * price }); }
      due = due.filter(o => o.hours > 0);
      if (help) {
        asking = work * Y.help.asksPerHour;
        const near = Math.min(asking, warm); let far = asking - near; warm -= near;
        if (Y.help.meets) { const met = far / Y.help.asksPerHour * Y.help.meets; warm += met; doors += met; far = 0; }   // when all who know one are asked: meet new ones, not cold mails
        const n1 = d.poisson((near * yesWarm + far * yesCold) * (bad ? W.slumpAsks : 1));
        for (let i = 0; i < n1; i++) { const size = Y.help.size * Math.exp(Y.help.sizeSpread * d.normal()) * price; due.push({ size, hours: size / Y.help.rate }); }
      }
    }

    // a thing taught or sold to a narrow circle, launch by launch, until the circle is used up
    if (circle) {
      made += circle;
      if (made >= Y.circle.make && t - lastLaunch >= Y.circle.every) {
        const buyers = d.poisson(pool * buys * (bad ? W.slumpAsks : 1)), take = buyers * Y.circle.price * (1 - Y.circle.partner) * (1 - Y.circle.fees - Y.circle.refund);
        pool = Math.max(0, pool - buyers) + Y.circle.grows * Y.circle.every / 12; lastLaunch = t; launches++; gross += take; from.circle += take; doors += buyers * 0.1;
      }
    }

    // a product: months of making, then most earn next to nothing and few earn much
    if (product) {
      built += product;
      let best = 0; for (const x of things) best = Math.max(best, x.level);
      if (built >= Y.product.make && (things.length === 0 || best < Y.product.enough)) {
        built = 0;
        if (d.u() < row.ships * Y.product.seen) things.push({ born: t, level: Math.min(Y.product.cap, Math.exp(Y.product.mu + Y.product.sigma * (Y.product.alike * skill + Math.sqrt(1 - Y.product.alike ** 2) * d.normal())) * Y.product.edge) });
      }
    }
    for (const x of things) { const r = x.level * (1 - Math.exp(-(t - x.born) / Y.product.grows)) * (1 - Y.product.costs); gross += r; from.product += r; }
    things = things.filter(() => d.u() > Y.product.ends);

    // paid work of another kind that is offered now and then; and a sum that may come once
    if (other) { if (!stipend && d.u() < Y.stipend.starts) stipend = 1; }
    if (stipend) { gross += Y.stipend.pays; from.stipend += Y.stipend.pays; if (d.u() < Y.stipend.ends || !other) stipend = 0; }
    if (t === windfallAt) { gross += Y.windfall.pays; from.windfall += Y.windfall.pays; }

    if (first < 0 && gross >= P.counts) first = t;
    const usual = P.income * (job ? 0 : 1), pay = Math.min(debt, P.debtPay);
    net[t] = kept(gross, W.tax) + usual;
    cash += net[t] - cost - pay - row.spends; debt -= pay;
    if (cash < 0) lean++;
    if (!out && mean3 >= P.costOwn && cash >= P.reserve * P.costOwn) { out = 1; if (left < 0) left = t; }
    else if (out && cash < 0) { out = 0; back++; }
    free[t] = out; money[t] = cash - debt; known[t] = doors;
    year += net[t] - (t >= 12 ? net[t - 12] : 0); paid[t] = year / Math.min(12, t + 1) >= P.costOwn ? 1 : 0;      // earned in the last twelve months what a life of one's own costs; `free` also holds who lives on what was saved
    worth[t] = things.reduce((a, x) => a + 12 * Y.product.multiple * x.level * (1 - Math.exp(-(t - x.born) / Y.product.grows)) * (1 - Y.product.costs), 0);
  }
  return { net, money, free, paid, worth, known, first, left, back, lean, from };
}

// ------------------------------------------------------------------ many lives

export const at = (sorted, p) => sorted.length ? sorted[Math.min(sorted.length - 1, Math.max(0, Math.round(p * (sorted.length - 1))))] : NaN;

/** The same bare numbers with some of them multiplied: {"ways.job.hours": 0.6} is a job of three days. */
export function times(set, by) {
  const copy = structuredClone(set);
  for (const [path, x] of Object.entries(by)) { let o = copy; const p = path.split("."); for (const k of p.slice(0, -1)) o = o[k]; if (typeof o[p.at(-1)] !== "number") throw new Error("no such number: " + path); o[p.at(-1)] *= x; }
  return copy;
}

/** All lives under one plan, summed up. A plan may carry `times`: what is different in it from what all plans share. */
export function walk(set, plan, { lives = 2000, months = 60, seed = 3 } = {}) {
  if (plan.times) set = times(set, plan.times);
  const free = new Float64Array(months), paid = new Float64Array(months), cols = Array.from({ length: months }, () => []), nets = Array.from({ length: months }, () => []), known = Array.from({ length: months }, () => []);
  const first = [], left = [], end = [], ends = [], from = {}, rows = ready(plan); let back = 0, lean = 0;
  for (let n = 0; n < lives; n++) {
    const x = life(set, plan, n, months, seed, rows);
    for (let t = 0; t < months; t++) { free[t] += x.free[t] / lives; paid[t] += x.paid[t] / lives; cols[t].push(x.money[t]); nets[t].push(x.net[t]); known[t].push(x.known[t]); }
    first.push(x.first < 0 ? Infinity : x.first); left.push(x.left < 0 ? Infinity : x.left); end.push(x.money[months - 1]); ends.push(x.money[months - 1] + x.worth[months - 1]);
    back += x.back > 0 ? 1 : 0; lean += x.lean; for (const k in x.from) from[k] = (from[k] ?? 0) + x.from[k] / lives;
  }
  const up = a => a.sort((p, q) => p - q), qs = [0.1, 0.25, 0.5, 0.75, 0.9];
  return { name: plan.name, free: [...free], paid: [...paid], money: cols.map(c => { up(c); return qs.map(q => at(c, q)); }), net: nets.map(c => { up(c); return qs.map(q => at(c, q)); }), known: known.map(c => { up(c); return at(c, 0.5); }),
    first: { middle: at(up(first), 0.5), slowTenth: at(first, 0.9), within3: first.filter(x => x < 3).length / lives }, left: { middle: at(up(left), 0.5) },
    end: qs.map(q => at(up(end), q)), endWithThings: qs.map(q => at(up(ends), q)), million: ends.filter(x => x >= 1e6).length / lives, back: back / lives, lean: lean / lives, from };
}

/** Every plan of the file, with bare numbers. */
export function compare(file, how) { const set = plain(file); return Object.fromEntries(Object.entries(file.plans).map(([k, p]) => [k, walk(set, plain(p), how)])); }

/** All labelled numbers that have a range: [path, number]. */
export function ranged(o, path = []) {
  if (!o || typeof o !== "object") return [];
  if ("v" in o) return o.lo !== undefined && o.hi !== undefined && o.lo !== o.hi ? [[path, o]] : [];
  return Object.entries(o).flatMap(([k, x]) => ranged(x, [...path, k]));
}

const swap = (file, path, value) => { const copy = structuredClone(file); let o = copy; for (const k of path.slice(0, -1)) o = o[k]; o[path[path.length - 1]] = { ...o[path[path.length - 1]], v: value }; return copy; };

/** Which single number, moved from its low to its high end, changes the outcome of a plan the most; one list for each outcome asked for. */
export function decides(file, planId, outcomes, how) {
  const part = { person: file.person, world: file.world, ways: file.ways }, base = walk(plain(file), plain(file.plans[planId]), how);
  const all = ranged(part).map(([path, x]) => [path, x, ...[x.lo, x.hi].map(v => { const f = swap(file, path, v); return walk(plain(f), plain(f.plans[planId]), how); })]);
  return outcomes.map(outcome => all.map(([path, x, lo, hi]) => ({ path: path.join("."), name: x.name ?? path.join("."), kind: x.kind, lo: x.lo, hi: x.hi, v: x.v, atLow: outcome(lo), atHigh: outcome(hi), base: outcome(base), moves: Math.abs(outcome(hi) - outcome(lo)) })).sort((a, b) => b.moves - a.moves));
}

/** Draws all unsure numbers anew from their ranges, many times, and counts how often each plan is the best; one count for each outcome asked for. */
export function robust(file, outcomes, { worlds = 200, lives = 120, months = 60, seed = 5 } = {}) {
  const names = Object.keys(file.plans), many = outcomes.map(() => ({ wins: Object.fromEntries(names.map(k => [k, 0])), lots: Object.fromEntries(names.map(k => [k, []])) }));
  for (let w = 0; w < worlds; w++) {
    const r = dice(seed * 1009 + w), f = structuredClone(file);
    for (const [, x] of [...ranged(f.person), ...ranged(f.world), ...ranged(f.ways)]) {
      const s = (r.u() + r.u()) / 2, a = x.lo, b = x.hi;                              // more often in the middle than at the ends
      x.v = a > 0 && b / a > 3 ? Math.exp(Math.log(a) + s * (Math.log(b) - Math.log(a))) : a + s * (b - a);
    }
    const set = plain(f), all = names.map(k => walk(set, plain(f.plans[k]), { lives, months, seed: seed + w }));
    outcomes.forEach((outcome, i) => { const o = all.map(outcome), top = Math.max(...o), first = o.flatMap((x, j) => x === top ? [j] : []); names.forEach((k, j) => many[i].lots[k].push(o[j])); for (const j of first) many[i].wins[names[j]] += 1 / first.length; });
  }
  return many.map(({ wins, lots }) => Object.fromEntries(names.map(k => { const a = lots[k].sort((p, q) => p - q); return [k, { wins: wins[k] / worlds, low: at(a, 0.1), middle: at(a, 0.5), high: at(a, 0.9) }]; })));
}

/** What a run of asks teaches: the usual share first, moved by one's own count. `weight` says how many asks the usual share is worth. */
export function learnt(mean, weight, asked, said) { const a = mean * weight + said, b = (1 - mean) * weight + asked - said; return { mean: a / (a + b), low: Math.max(0, a / (a + b) - 1.28 * Math.sqrt(a * b / ((a + b) ** 2 * (a + b + 1)))), high: Math.min(1, a / (a + b) + 1.28 * Math.sqrt(a * b / ((a + b) ** 2 * (a + b + 1)))) }; }
