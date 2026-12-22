{
const D = window.YEAR, $ = id => document.getElementById(id), T = { matter: 'Matter', life: 'Life', mind: 'Mind' };
const el = (tag, attrs = {}, ...kids) => { const e = document.createElement(tag); for (const k in attrs) k === 'on' ? Object.entries(attrs.on).forEach(([a, f]) => e.addEventListener(a, f)) : e.setAttribute(k, attrs[k]); e.append(...kids); return e; };
const NS = 'http://www.w3.org/2000/svg';
const S = (p, tag, attrs, text) => { const e = document.createElementNS(NS, tag); for (const k in attrs) e.setAttribute(k, attrs[k]); if (text != null) e.textContent = text; p.append(e); return e; };
const up = n => String(n).replace(/\d/g, d => '⁰¹²³⁴⁵⁶⁷⁸⁹'[d]);
const num = v => { const a = Math.abs(v); if (a >= 1e15) { const e = Math.floor(Math.log10(a)); return `${+(v / 10 ** e).toPrecision(2)} × 10${up(e)}`; } if (a >= 1e12) return +(v / 1e12).toPrecision(3) + ' trillion'; if (a >= 1e9) return +(v / 1e9).toPrecision(3) + ' billion'; if (a >= 1e6) return +(v / 1e6).toPrecision(3) + ' million'; if (a >= 1000) return Math.round(+v.toPrecision(4)).toLocaleString('en-GB'); return String(+v.toPrecision(3)); };
const tip = $('tip'), show = (e, text) => { tip.textContent = text; tip.style.display = 'block'; tip.style.left = Math.min(e.clientX + 14, innerWidth - tip.offsetWidth - 8) + 'px'; tip.style.top = Math.max(8, e.clientY - tip.offsetHeight - 12) + 'px'; }, hide = () => tip.style.display = 'none';
const byId = Object.fromEntries(D.lines.map(l => [l.id, l]));

for (const [id, text] of Object.entries(D.words)) if ($(id)) $(id).textContent = text;
D.limits.forEach(t => $('limits').append(el('p', {}, t)));

const pick = $('line');
for (const t in T) { const g = el('optgroup', { label: T[t] }); D.lines.filter(l => l.tier === t && l.years.length).forEach(l => g.append(el('option', { value: l.id }, l.name))); pick.append(g); }
let now = byId[D.first] ? D.first : D.lines[0].id;
try { const h = localStorage.getItem('year-line'); if (byId[h]) now = h; } catch { }

function fan() {
  const l = byId[now], s = $('fan'), W = s.clientWidth, H = 430, L = 62, R = W < 560 ? 16 : 150, B = 34, U = 18;
  s.replaceChildren(); s.setAttribute('viewBox', `0 0 ${W} ${H}`);
  $('keydot').style.background = `var(--${l.tier})`;
  $('lineNote').textContent = `${l.unit}. Source: ${l.source}.`;
  const y0 = Math.min(...l.years.map(p => p[0])), all = [...l.years.map(p => p[1]), ...l.past.flatMap(p => p.slice(1)), ...l.eighty].filter(Number.isFinite);
  let lo = Math.min(...all), hi = Math.max(...all);
  const log = l.kind === 'amount' && lo > 0 && hi / lo > 12, f = v => log ? Math.log10(v) : v;
  if (l.kind === 'amount' && !log) lo = Math.min(lo, hi * .0 + lo);
  const a = f(lo), b = f(hi), pad = (b - a) * .06 || 1, X = y => L + (y - y0) / (2027 - y0) * (W - L - R), Y = v => U + (1 - (f(v) - a + pad) / (b - a + 2 * pad)) * (H - U - B);
  const ticks = []; if (log) { for (let e = Math.floor(a); e <= b; e++) for (const m of (b - a > 2.2 ? [1] : [1, 3])) { const v = m * 10 ** e; if (f(v) >= a && f(v) <= b) ticks.push(v); } } else { const raw = (hi - lo) / 5, p = 10 ** Math.floor(Math.log10(raw || 1)), st = [1, 2, 5, 10].map(k => k * p).find(k => k >= raw) || 1; for (let v = Math.ceil(lo / st) * st; v <= hi + 1e-9; v += st) ticks.push(+v.toPrecision(6)); }
  ticks.forEach(v => { S(s, 'line', { x1: L, x2: W - R, y1: Y(v), y2: Y(v), stroke: 'var(--rule)' }); S(s, 'text', { x: L - 8, y: Y(v) + 4, 'text-anchor': 'end' }, num(v)); });
  const every = W < 560 ? 20 : 10; for (let y = Math.ceil(y0 / every) * every; y <= 2020; y += every) if (X(2027) - X(y) > 62) S(s, 'text', { x: X(y), y: H - 10, 'text-anchor': 'middle' }, y);
  const c = `var(--${l.tier})`;
  l.past.forEach(p => { if (p.length > 3 || p.length === 4) S(s, 'line', { x1: X(p[0]), x2: X(p[0]), y1: Y(p[2]), y2: Y(p[3]), stroke: c, 'stroke-width': Math.max(3, (W - L - R) / (2027 - y0) * .5), opacity: .28 }); });
  S(s, 'path', { d: 'M' + l.years.map(p => `${X(p[0]).toFixed(1)},${Y(p[1]).toFixed(1)}`).join('L'), fill: 'none', stroke: 'var(--ink)', 'stroke-width': 2, 'stroke-linejoin': 'round' });
  l.past.forEach(p => S(s, 'circle', { cx: X(p[0]), cy: Y(p[1]), r: W < 560 ? 2.4 : 3.4, fill: c }));
  const x = X(2027), w = 14;
  S(s, 'rect', { x: x - w / 2, width: w, y: Y(l.eighty[1]), height: Math.max(2, Y(l.eighty[0]) - Y(l.eighty[1])), fill: c, opacity: .32, rx: 3 });
  S(s, 'rect', { x: x - w / 2, width: w, y: Y(l.fifty[1]), height: Math.max(2, Y(l.fifty[0]) - Y(l.fifty[1])), fill: c, opacity: .6, rx: 3 });
  S(s, 'circle', { cx: x, cy: Y(l.middle), r: 5, fill: 'var(--ink)', stroke: 'var(--bg)', 'stroke-width': 2 });
  if (R > 100) { const t = S(s, 'text', { x: x + 16, y: Y(l.middle) - 2, style: 'font-size:22px;fill:var(--ink);font-weight:600' }, num(l.middle)); S(s, 'text', { x: x + 16, y: Y(l.middle) + 16 }, 'in 2027'); S(s, 'text', { x: x + 16, y: Y(l.middle) + 33 }, `${num(l.eighty[0])} to ${num(l.eighty[1])}`); }
  S(s, 'text', { x, y: H - 10, 'text-anchor': R > 100 ? 'middle' : 'end' }, 2027);
  const hit = S(s, 'rect', { x: L, y: 0, width: W - L - R + 14, height: H, fill: 'transparent' }), rule = S(s, 'line', { y1: U, y2: H - B, stroke: 'var(--soft)', 'stroke-width': 1, visibility: 'hidden' });
  const came = new Map(l.years), said = new Map(l.past.map(p => [p[0], p]));
  hit.addEventListener('pointermove', e => { const r = s.getBoundingClientRect(), y = Math.max(y0, Math.min(2027, Math.round(y0 + (e.clientX - r.left - L) / (W - L - R) * (2027 - y0)))), p = said.get(y); rule.setAttribute('x1', X(y)); rule.setAttribute('x2', X(y)); rule.setAttribute('visibility', 'visible'); show(e, y === 2027 ? `2027: ${num(l.middle)}, 8 of 10 between ${num(l.eighty[0])} and ${num(l.eighty[1])}` : `${y}: ${came.has(y) ? num(came.get(y)) + ' came' : 'not known yet'}${p ? `; ${num(p[1])} was forecast a year before` : ''}`); });
  hit.addEventListener('pointerleave', () => { hide(); rule.setAttribute('visibility', 'hidden'); });
}
const choose = id => { now = id; pick.value = id; try { localStorage.setItem('year-line', id); } catch { } fan(); };
pick.addEventListener('change', () => choose(pick.value));

D.big.forEach(([n, t]) => $('big').append(el('div', {}, el('b', {}, n), el('span', { class: 'soft' }, t))));
const bars = (into, rows, best) => { const top = Math.max(...rows.map(r => r[1])); rows.forEach(([n, v, own, c]) => into.append(el('span', {}, n), el('div', { class: 'bar', style: `width:${100 * v / top}%${own ? `;background:${c || 'var(--gold)'}` : ''}` }), el('span', { style: 'font-variant-numeric:tabular-nums' }, v.toFixed(2)))); };
bars($('rivals'), D.miss.all);
for (const t in T) { const box = el('div', {}, el('h3', { style: `border-color:var(--${t})` }, T[t]), el('p', { class: 'small' }, D.tierWords[t])), r = el('div', { class: 'rows', style: 'grid-template-columns:minmax(90px,130px) minmax(0,1fr) auto;font-size:14px' }); bars(r, D.miss[t].map(q => [q[0], q[1], q[2], `var(--${t})`])); box.append(r); $('tiers').append(box); }

function inside() {
  const s = $('inside'), W = s.clientWidth, H = 190, L = 34, R = 8, B = 24, U = 10, n = D.inside.length, w = (W - L - R) / n, Y = v => U + (H - U - B) * (1 - v / 100);
  s.replaceChildren(); s.setAttribute('viewBox', `0 0 ${W} ${H}`);
  D.inside.forEach(([y, v], i) => {
    const x = L + i * w; S(s, 'rect', { x: x + 1, y: Y(v), width: Math.max(1, w - 2), height: Y(0) - Y(v), rx: Math.min(3, w / 4), fill: v < 70 ? 'var(--gold)' : 'var(--hush)' });
    const hit = S(s, 'rect', { x, y: U, width: w, height: H - U - B, fill: 'transparent' }); hit.addEventListener('pointermove', e => show(e, `${y}: ${v} of 100 fell inside the range`)); hit.addEventListener('pointerleave', hide);
    if (y % (W < 560 ? 10 : 5) === 0) S(s, 'text', { x: x + w / 2, y: H - 6, 'text-anchor': 'middle' }, y);
  });
  S(s, 'line', { x1: L, x2: W - R, y1: Y(80), y2: Y(80), stroke: 'var(--ink)', 'stroke-dasharray': '3 4' });
  for (const v of [0, 80]) S(s, 'text', { x: L - 6, y: Y(v) + 4, 'text-anchor': 'end' }, v);
}
new ResizeObserver(inside).observe($('inside'));

const head = (t, cols) => t.append(el('thead', {}, el('tr', {}, ...cols.map(c => el('th', {}, c)))));
head($('pros'), ['Mean miss, points', 'Years', 'Professionals', 'Ours', 'Mean of both', 'Nothing changes', '2027: they say', '2027: ours']);
$('pros').append(el('tbody', {}, ...D.pros.map(p => el('tr', {}, ...p.map(c => el('td', {}, String(c)))))));

for (const t in T) {
  const box = el('div', {}, el('h3', { style: `border-color:var(--${t})` }, T[t]));
  D.cards.filter(c => byId[c.id]?.tier === t).forEach(c => {
    const l = byId[c.id], lo = Math.min(l.eighty[0], l.before), hi = Math.max(l.eighty[1], l.before), at = v => 3 + 94 * (v - lo) / (hi - lo || 1), k = `var(--${t})`;
    const r = el('div', { class: 'range' }, el('i', { style: `left:${at(l.eighty[0])}%;width:${at(l.eighty[1]) - at(l.eighty[0])}%;background:${k}` }), el('b', { style: `left:${at(l.fifty[0])}%;width:${Math.max(1, at(l.fifty[1]) - at(l.fifty[0]))}%;background:${k}` }), el('u', { style: `left:${at(l.before)}%` }));
    box.append(el('button', { class: 'card', on: { click: () => { choose(l.id); scrollTo({ top: 0, behavior: 'smooth' }); } } }, el('strong', {}, c.say), r, el('span', {}, `${l.name}: ${num(l.before)} in ${l.beforeYear}, 8 of 10 between ${num(l.eighty[0])} and ${num(l.eighty[1])} (${l.unit})`)));
  });
  $('cards').append(box);
}

if (D.judged.length) {
  head($('judged'), ['2027', 'The pace says', 'Professionals say', 'With causes, judged', '8 of 10 between', 'Why']);
  $('judged').append(el('tbody', {}, ...D.judged.map(j => el('tr', {}, el('td', { style: `border-left:3px solid var(--${j.tier})` }, j.name), ...[j.pace, j.pros, j.mine, j.range, j.why].map((c, i) => el('td', { class: i === 4 ? 'why' : i === 2 ? 'mine' : '', 'data-of': ['The pace', 'Professionals', 'Judged', '8 of 10 between', ''][i] }, c))))));
} else $('judgedBox').remove();

const one = v => v.toFixed(1).replace(/^-(0\.0)$/, '$1').replace('-', '−');
if (D.arrows) for (const h of [1, 5, 10]) {
  const box = el('div', {}, el('h3', { style: 'margin:0 0 6px;font-size:20px' }, h === 1 ? 'One year ahead' : `${h} years ahead`)), r = el('div', { class: 'rows', style: 'grid-template-columns:minmax(0,1fr) auto;font-size:15px' });
  D.arrows.filter(a => a.h === h).forEach(a => r.append(el('span', {}, `${T[a.source]} → ${T[a.target].toLowerCase()}`), el('span', { style: `font-variant-numeric:tabular-nums;${a.answer === 'yes' ? 'font-weight:600' : 'color:var(--soft)'}` }, `${a.value >= .05 ? '+' : ''}${one(a.value)} (${one(a.low)} to ${one(a.high)})`)));
  box.append(r); $('arrows').append(box);
}

const table = $('all'), body = el('tbody'); head(table, ['Line', 'Unit', 'Last', 'Year', '2027', '8 of 10 between', 'Mean miss', 'Note']); table.append(body);
let tier = 'all';
const rows = () => { const q = $('find').value.toLowerCase(); body.replaceChildren(...D.lines.filter(l => (tier === 'all' || l.tier === tier) && (l.name + l.unit).toLowerCase().includes(q)).map(l => el('tr', {}, el('td', { style: `border-left:3px solid var(--${l.tier})` }, l.years.length ? el('a', { href: '#fan', on: { click: e => { e.preventDefault(); choose(l.id); scrollTo({ top: 0, behavior: 'smooth' }); } } }, l.name) : l.name + ' *'), ...[l.unit, l.before == null ? '' : num(l.before), l.beforeYear, num(l.middle), `${num(l.eighty[0])} to ${num(l.eighty[1])}`, l.miss == null ? 'too short' : l.miss.toFixed(2), l.note].map(c => el('td', {}, String(c)))))); };
for (const t of ['all', 'matter', 'life', 'mind']) $('b-' + t).addEventListener('click', () => { tier = t; for (const k of ['all', 'matter', 'life', 'mind']) $('b-' + k).setAttribute('aria-pressed', k === t); rows(); });
$('find').addEventListener('input', rows); rows();
new ResizeObserver(fan).observe($('fan')); choose(now);
}
