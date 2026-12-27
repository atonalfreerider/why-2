// A register of one's own forecasts: written once, never changed, scored when the day has come.
//
//   node Tools/personal/register.mjs FILE.json            what is due, and how well the chances did
//
// The file: {written: "2026-12-27", questions: [{id, q, by: "2027-03-31", chance: 0.62, settles: "...", came: null}]}
// `came` is all that is ever filled in: true or false. A question without a chance is one the person answers for alone; it is listed, not scored.
import { readFileSync } from "node:fs";

const [, , from, day = new Date().toISOString().slice(0, 10)] = process.argv;
if (!from) { console.error("node register.mjs FILE.json [day]"); process.exit(2); }
const { written, questions } = JSON.parse(readFileSync(from, "utf8"));
const answered = q => q.came === true || q.came === false, scored = questions.filter(q => answered(q) && typeof q.chance === "number");
const due = questions.filter(q => !answered(q) && q.by <= day), open = questions.filter(q => !answered(q) && q.by > day);
const line = q => `  ${q.by}  ${typeof q.chance === "number" ? String(Math.round(100 * q.chance)).padStart(3) + " of 100" : "  yours   "}  ${q.q}`;

console.log(`${questions.length} questions, written ${written}; ${scored.length} scored, ${due.length} due, ${open.length} open`);
if (due.length) console.log("\nDue: fill in \"came\": true or false\n" + due.map(line).join("\n"));
if (open.length) console.log("\nOpen\n" + open.map(line).join("\n"));
if (scored.length) {
  const mean = f => scored.reduce((a, q) => a + f(q), 0) / scored.length, came = q => (q.came ? 1 : 0), share = mean(came);
  const own = mean(q => (q.chance - came(q)) ** 2), half = 0.25, said = mean(q => q.chance);
  console.log(`\nScored\n${scored.map(q => line(q) + (q.came ? "  came" : "  did not come")).join("\n")}`);
  console.log(`\nMean squared miss ${own.toFixed(3)}; who always says fifty gets ${half.toFixed(3)}. Said on average ${Math.round(100 * said)} of 100, came ${Math.round(100 * share)} of 100.` + (scored.length < 20 ? ` Only ${scored.length}: too few to tell skill from luck.` : ""));
}
