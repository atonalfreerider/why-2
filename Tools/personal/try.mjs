import { readFileSync } from "node:fs";
import { compare, decides, robust, walk, plain } from "./paths.mjs";
const f = JSON.parse(readFileSync(process.argv[2] ?? new URL("./sample.json", import.meta.url)));
const k = x => Math.abs(x) >= 1e6 ? (x / 1e6).toFixed(1) + "m" : Math.round(x / 1e3) + "k";
let t0 = Date.now(); const c = compare(f, { lives: 3000 }); console.log("ms", Date.now() - t0);
console.log("plan".padEnd(12), "own life after 12/24/60 months | first money middle/slow | money low/mid/high at the end | with things | million | back | from");
for (const [id, x] of Object.entries(c)) console.log(id.padEnd(12), [11, 23, 59].map(t => Math.round(100 * x.free[t])).join("/").padEnd(10), "|", x.first.middle, x.first.slowTenth, "|", x.end.filter((_, i) => i % 2 === 0).map(k).join(" / ").padEnd(20), "|", x.endWithThings.filter((_, i) => i % 2 === 0).map(k).join(" / ").padEnd(22), "|", (100 * x.million).toFixed(1), "|", Math.round(100 * x.back), "|", Object.entries(x.from).filter(([, v]) => v > 500).map(([n, v]) => n + " " + k(v)).join(", "));
