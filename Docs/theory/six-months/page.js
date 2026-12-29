{
const $ = id => document.getElementById(id);
const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
const quiet = matchMedia('(prefers-reduced-motion: reduce)').matches;
const tint = made => ({ mind: 'var(--mind)', matter: 'var(--matter)', life: 'var(--life)' }[made] || 'var(--money)');
const LINES = MONTHS.lines, ASKS = [...MONTHS.asks].sort((a, b) => a.said - b.said), today = MONTHS.today, end = MONTHS.end;
const lineOf = id => LINES.find(l => l.id === id && !l.counted), askOf = id => ASKS.find(a => a.id === id);
const link = (url, words) => /^https?:/.test(url || '') ? `<a href="${esc(url)}">${esc(words)}</a>` : esc(words);

// ------------------------------------------------------------------ a word beside the pointer

const tip = $('tip');
function say(e, text) {
  tip.textContent = text;
  tip.style.display = 'block';
  const w = tip.offsetWidth, h = tip.offsetHeight;
  tip.style.left = Math.max(6, Math.min(innerWidth - w - 6, e.clientX + 14)) + 'px';
  tip.style.top = (e.clientY - h - 14 < 6 ? e.clientY + 18 : e.clientY - h - 14) + 'px';
}
const hush = () => { tip.style.display = 'none'; };
addEventListener('scroll', hush, { passive: true });

// ------------------------------------------------------------------ numbers, written as the app writes them (MonthsNumbers.cs)

const plain = (v, most, least = 0) => v.toLocaleString('en-GB', { maximumFractionDigits: most, minimumFractionDigits: least }).replace('-', '−');
const power = n => '10' + [...String(n)].map(c => '⁰¹²³⁴⁵⁶⁷⁸⁹'[+c]).join('');
/** A number that lies just between two is rounded up from its own digits, though a computer may keep it a hair lower: 45.55 is 45.6, here as in the app. */
const own = v => v * (1 + 1e-12);
const raised = s => esc(s).replace(/10\^(\d+)/g, (m, n) => power(n));
function digits(v, n) {
  if (!v) return '0';
  v = own(v);
  let size = Math.floor(Math.log10(Math.abs(v)));
  if (+(Math.abs(v) / 10 ** size).toFixed(Math.max(0, n - 1)) >= 10) size++;
  if (size >= 12) return `${+(v / 10 ** size).toFixed(Math.max(0, n - 1))} × ${power(size)}`;
  const after = n - 1 - size;
  return after >= 0 ? plain(v, Math.min(after, 12)) : plain(Math.round(v / 10 ** -after) * 10 ** -after, 0);
}
const steps = ['thousand', 'million', 'billion', 'trillion'], tens = l => l.scale === 'log';
const cheap = l => l.now > 0 && l.now < 1 && /^dollars( |$)/.test(l.unit);
function unit(l) {
  if (l.unit === 'minutes' && l.now >= 120) return [60, 'hours'];
  if (cheap(l)) return [0.01, 'cents' + l.unit.slice(7)];
  let by = 1, word = l.unit;
  for (let i = 0; i < 3; i++) if (word.startsWith(steps[i]) && Math.abs(l.now) >= 1000 * by) word = steps[i + 1] + word.slice(steps[i].length), by *= 1000;
  return [by, word];
}
const behind = (n, u) => !u || u[0] === ',' ? n + u : `${n} ${u}`;
function count(l, v) {
  const x = v / unit(l)[0], still = tens(l) && l.eighty?.[0] > 0 && l.eighty[1] / l.eighty[0] < 1.06;
  return digits(x, still || Math.abs(x) >= 1000 && Math.abs(x) < 1e12 ? 4 : 3);
}
function rounded(l, v) {
  const by = unit(l)[0], [low, high] = l.eighty;
  v = own(v);
  if (!tens(l)) { const wide = Math.abs(high - low) / by, n = wide >= 15 ? 0 : wide >= 1.5 ? 1 : 2; return plain(+(v / by).toFixed(n), n, n); }
  const ratio = low > 0 ? high / low : 10;
  if (ratio >= 1.4) return digits(v / by, 2);
  const after = (ratio >= 1.06 ? 2 : 3) - Math.floor(Math.log10(Math.max(1e-12, l.middle / by)));
  return after > 0 && after < 10 ? plain(+(v / by).toFixed(after), after, after) : digits(v / by, ratio >= 1.06 ? 3 : 4);
}
function coarse(l, v) {
  if (v === l.now) return count(l, v);
  const text = rounded(l, v);
  return l.scale === 'share' && text.startsWith('100') ? 'nearly 100' : text;
}
const several = (n, u) => `${n} ${n === '1' ? u.slice(0, -1) : u}`;
function told(l, v) {
  if (l.unit === 'minutes') return v < 59.95 ? several(digits(v, 2), 'minutes') : several(digits(v / 60, 3), 'hours');
  if (cheap(l)) return v < 0.9995 ? several(digits(v * 100, 3), 'cents') : several(digits(v, 3), 'dollars');
  return count(l, v);
}
const nowIs = l => behind(count(l, l.now), unit(l)[1]);
const range = l => `${coarse(l, l.eighty[0])} to ${coarse(l, l.eighty[1])}`;
const times = (f, fine) => f >= 10 ? f.toFixed(0) : fine || f < 0.95 ? f.toFixed(2) : f.toFixed(1);
function factor(l) {
  const a = l.eighty[0] / l.now, m = l.middle / l.now, b = l.eighty[1] / l.now, fine = a > 0 && b / a < 1.35;
  return [`× ${times(m, fine || m < 1.095)}`, `(${times(a, fine)} to ${times(b, fine)})`];
}
/** Of a hundred, a half rounded to the even number, as in the locked pages. */
function of(p) {
  const x = +(100 * p).toFixed(2), n = x % 1 === 0.5 ? 2 * Math.round(x / 2) : Math.round(x);
  return p < 0.01 ? 'under 1' : p > 0.99 ? 'over 99' : String(n);
}
const months = ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December'];
const day = iso => { const [y, m, d] = iso.split('-'); return d ? `${+d} ${months[m - 1]} ${y}` : m ? `${months[m - 1]} ${y}` : y; };

// ------------------------------------------------------------------ solid and loose

const deep = (l, v) => tens(l) ? Math.log10(Math.max(1e-12, v)) : v;
/** Where a line may end: the value under which so many of a hundred ends lie, on the scale it is drawn on. */
function ends(l, u) {
  const at = [[0.1, l.eighty[0]], [0.25, l.half[0]], [0.5, l.middle], [0.75, l.half[1]], [0.9, l.eighty[1]]].map(([p, v]) => [p, deep(l, v)]);
  let k = 0;
  while (k < 3 && u > at[k + 1][0]) k++;
  let v = at[k][1] + (u - at[k][0]) / (at[k + 1][0] - at[k][0]) * (at[k + 1][1] - at[k][1]);
  if (l.record && l.law !== 'level') v = l.middle >= l.now ? Math.max(v, deep(l, l.now)) : Math.min(v, deep(l, l.now));
  return l.scale === 'share' ? Math.max(0, Math.min(100, v)) : v;
}
const scatter = k => { let u = 0, half = 0.5; for (let n = k + 1; n; n >>= 1, half /= 2) u += (n & 1) * half; return u; };
const chip = (x, y, w, h) => `M${(x - w).toFixed(1)} ${(y + h).toFixed(1)}L${(x - w * 0.45).toFixed(1)} ${(y - h).toFixed(1)}H${(x + w).toFixed(1)}L${(x + w * 0.45).toFixed(1)} ${(y + h).toFixed(1)}Z`;
/** The loose plates of one line, thrown from its range; drawn from the range, not single forecasts. */
const loose = (l, many, X, Y, w, h, seed = 0) => Array.from({ length: many }, (_, k) => {
  const f = (k + 0.5) / many, u = 0.04 + 0.92 * ((scatter(k) + seed * 0.618) % 1), v = deep(l, l.now) + (ends(l, u) - deep(l, l.now)) * f ** 0.8;
  return chip(X(today + (end - today) * f), Y(v), w * (0.7 + 0.5 * Math.abs(((k * 7) % 5) / 5)), h);
}).join('');

// ------------------------------------------------------------------ the fourteen, through a head

const head = `<path d="M17 13L31 3L47 9L31 22Z"/><path d="M47 9L56 25L41 31L31 22Z" opacity=".78"/><path d="M17 13L8 29L20 37L31 22Z" opacity=".9"/><path d="M20 37L31 22L41 31L38 45L26 47Z"/><path d="M56 25L55 42L38 45L41 31Z" opacity=".62"/><path d="M8 29L5 41L11 45L13 57L26 47L20 37Z" opacity=".84"/><path d="M13 57L17 63L28 62L38 45L26 47Z" opacity=".7"/><path d="M55 42L49 55L50 72L30 74L28 62L38 45Z" opacity=".5"/>`;
/** The counted road as two paths, solid and thin. Where most of a year lies between two counts, only the two counts are solid. P: [year of the count, x, y]. */
function counted(P, record) {
  const f = (...n) => n.map(v => v.toFixed(1)).join(' ');
  let solid = `M${f(P[0][1], P[0][2])}`, thin = '';
  for (let k = 1; k < P.length; k++) {
    const [t0, x0, y0] = P[k - 1], [t, x, y] = P[k];
    if (record) solid += `H${f(x)}V${f(y)}`;
    else if (t - t0 <= 0.8) solid += `L${f(x, y)}`;
    else {
      const long = Math.hypot(x - x0, y - y0), m = Math.min(9, long * 0.2) / long, a = f(x0 + (x - x0) * m, y0 + (y - y0) * m), b = f(x - (x - x0) * m, y - (y - y0) * m);
      solid += `L${a}M${b}L${f(x, y)}`, thin += `M${a}L${b}`;
    }
  }
  return [solid, thin];
}

const fourteen = LINES.filter(l => l.glance).sort((a, b) => b.middle / b.now - a.middle / a.now);
function glance() {
  const W = $('glance').clientWidth, small = W < 900, H = small ? 380 : 520, left = small ? 6 : 86, right = small ? 6 : 408, from = 2024.94;
  document.body.classList.toggle('narrow', small);
  const mid = left + (W - left - right) * 0.56, X = t => t < today ? left + (t - from) / (today - from) * (mid - left) : mid + (t - today) / (end - today) * (W - right - mid), Y = v => 34 + (1.25 - v) / 3.45 * (H - 78);
  let s = [[1, 'ten times'], [0, 'today'], [-1, 'a tenth'], [-2, 'a hundredth']].map(([v, name]) => `<line x1="${left}" x2="${W - right}" y1="${Y(v)}" y2="${Y(v)}" stroke="var(--rule)"/>${small ? '' : `<text x="0" y="${Y(v) + 4}">${name}</text>`}`).join('');
  fourteen.forEach((l, n) => {
    const all = l.points.map(p => [p[0], Math.log10(p[1] / l.now)]), k = all.findIndex(p => p[0] >= from), at = all.slice(k), last = at[at.length - 1];
    // a line that began earlier comes in at the edge, on the way between its two counts
    if (k > 0) { const [a, b] = [all[k - 1], all[k]]; at.unshift([from, a[1] + (from - a[0]) / (b[0] - a[0]) * (b[1] - a[1]), a[0]]); }
    const [road, thin] = counted(at.map(p => [p[2] ?? p[0], X(p[0]), Y(p[1])])), paint = tint(l.made);
    s += `<g class="road" data-id="${l.id}"><path d="${road}${thin}" fill="none" stroke="transparent" stroke-width="14"/><path d="${road}" fill="none" stroke="${paint}" stroke-width="${small ? 3.4 : 5}" stroke-dasharray="26 3"/>
<path d="${thin}M${X(last[0])} ${Y(last[1])}H${mid}" fill="none" stroke="${paint}" stroke-width="2" stroke-dasharray="6 4"/><path fill="${paint}" d="${loose(l, small ? 26 : 44, X, v => Y(v - Math.log10(l.now)), small ? 5 : 8, small ? 1.6 : 2.3, n)}"/></g>`;
  });
  const big = small ? 1.25 : 1.9;
  s += `<g transform="translate(${mid + 31 * big} ${Y(0) - 34 * big}) scale(${-big} ${big})"><path d="M17 13L31 3L47 9L56 25L55 42L49 55L50 72L30 74L28 62L17 63L13 57L11 45L5 41L8 29Z" fill="var(--bg)"/><g fill="var(--mind)">${head}</g></g>`;
  s += `<text x="${left}" y="${H - 6}">December 2024</text><text class="strong" x="${mid}" y="${H - 6}" text-anchor="middle">today</text><text x="${W - right}" y="${H - 6}" text-anchor="end">June 2027</text>`;
  if (small) s += `<text x="${W - 6}" y="${Y(1) - 6}" text-anchor="end">ten times</text><text x="${W - 6}" y="${Y(-2) - 6}" text-anchor="end">a hundredth</text>`;
  else fourteen.forEach((l, k) => {
    const y = 44 + k * 31, [m, r] = factor(l), at = Y(Math.log10(l.middle / l.now));
    s += `<path d="M${W - right + 4} ${at}L${W - right + 38} ${y - 4}" stroke="var(--hush)" fill="none"/><text class="ink road" data-id="${l.id}" x="${W - right + 44}" y="${y}">${esc(l.name)}<tspan class="strong" dx="7">${m}</tspan><tspan dx="6" fill="var(--soft)">${r}</tspan></text>`;
  });
  $('glance').innerHTML = `<svg height="${H}" viewBox="0 0 ${W} ${H}" role="group" aria-label="Fourteen counts, each 1 today: what was counted since December 2024, and what may come by June 2027">${s}</svg>`;
  $('glanceNames').innerHTML = fourteen.map(l => `<button class="row" data-id="${l.id}"><span>${esc(l.name)}</span><span><b>${factor(l)[0]}</b> <small>${factor(l)[1]}</small></span></button>`).join('');
}
const toLine = e => { const g = e.target.closest('[data-id]'); if (g) show(g.dataset.id, true); };
$('glance').onclick = $('glanceNames').onclick = toLine;
$('glance').onpointermove = e => { const g = e.target.closest('.road'); if (!g) return hush(); const l = lineOf(g.dataset.id); say(e, `${l.name}\n${nowIs(l)} now\n${behind(coarse(l, l.middle), unit(l)[1])} by 30 June`); };
$('glance').onpointerleave = hush;

// ------------------------------------------------------------------ all lines, a group at a time

const foretold = LINES.filter(l => !l.counted), groups = MONTHS.groups.filter(g => foretold.some(l => l.group === g));
let group = groups[0], picked = 'metr-50-nov';
$('groups').innerHTML = groups.map(g => `<button data-g="${g}">${g} <small>${foretold.filter(l => l.group === g).length}</small></button>`).join('');
$('groups').onclick = e => { const b = e.target.closest('button'); if (b) { group = b.dataset.g; show(foretold.find(l => l.group === group).id); } };
$('lines').onclick = e => { const b = e.target.closest('.row'); if (b) show(b.dataset.id, true); };

function spark(l, W, H) {
  const from = Math.max(2024.9, l.points[0][0]), past = l.points.filter(p => p[0] >= from - 0.02), all = [...past.map(p => deep(l, p[1])), deep(l, l.eighty[0]), deep(l, l.eighty[1])];
  const low = Math.min(...all), high = Math.max(...all), X = t => 2 + (t - 2024.9) / (end - 2024.9) * (W - 6), Y = v => H - 5 - (v - low) / (high - low || 1) * (H - 10);
  const [at, thin] = counted(past.map(p => [p[0], X(p[0]), Y(deep(l, p[1]))]), l.record);
  return `<svg viewBox="0 0 ${W} ${H}" aria-hidden="true"><path d="${at}" fill="none" stroke="${tint(l.made)}" stroke-width="2.4"/><path d="${thin}" fill="none" stroke="${tint(l.made)}" stroke-width="1.3" stroke-dasharray="4 3"/><path d="M${X(today)} 2V${H - 2}" stroke="var(--hush)"/><path fill="${tint(l.made)}" d="${loose(l, 18, X, Y, 3, 1.1)}"/></svg>`;
}

/** Shows one line above the list of its group. */
function show(id, go) {
  picked = id;
  const l = lineOf(id), by = '30 June';
  group = l.group;
  document.querySelectorAll('#groups button').forEach(b => b.setAttribute('aria-pressed', b.dataset.g === group));
  $('one').style.setProperty('--now', tint(l.made));
  const step = l.whole != null ? `That alone gives ${told(l, l.whole)}. Of steps as large as this about half came before, so half is said${l.scale === 'share' ? '; in tests like this one nearly all came, so it may be more.' : '.'}`
    : l.halved != null ? `Of steps a little larger than this about half came before; that would be ${told(l, l.halved)}.` : '';
  const asks = l.asks.map(askOf).filter(Boolean);
  $('one').innerHTML = `<h3>${esc(l.name)}</h3><div class="two"><div id="plot"></div><div><p>${esc(l.say)}</p>
<p class="now">${esc(nowIs(l))} now<br>${esc(behind(coarse(l, l.middle), unit(l)[1]))} by ${by}</p><p>Eight times of ten between ${esc(range(l).replace(' to ', ' and '))}.</p>
<p>${esc(MONTHS.laws[l.law])} ${esc(step)}</p>${l.beside ? `<p class="small">Others: ${esc(l.beside)}</p>` : ''}
${asks.map(a => `<p><a href="#${a.id}"><b>${of(a.said)} of 100</b></a> ${raised(a.text)}</p>`).join('')}
<p class="small">${esc(l.full)}. Last counted on ${day(l.of)}. Source: ${link(l.url, l.source)}</p></div></div>`;
  plot(l);
  const W = innerWidth < 700 ? 92 : 240;
  $('lines').innerHTML = foretold.filter(x => x.group === group).map(x => `<button class="row" data-id="${x.id}" aria-pressed="${x.id === id}"><span><b>${esc(x.name)}</b><br><small>${esc(nowIs(x))} now</small></span>${spark(x, W, 34)}<span><b>${esc(coarse(x, x.middle))}</b> <small>by ${by}, ${esc(range(x))}</small></span></button>`).join('');
  if (go) $('one').scrollIntoView({ behavior: quiet ? 'auto' : 'smooth', block: 'start' });
}

/** The scale of one line: the values at which a thin line runs across. */
function marks(l, low, high) {
  if (tens(l)) {
    const by = unit(l)[0], out = [];
    for (let p = Math.floor(low - Math.log10(by)) - 1; p <= Math.ceil(high - Math.log10(by)); p++) for (const m of high - low > 1.6 ? [1] : high - low > 0.7 ? [1, 3] : [1, 1.5, 2, 3, 5, 7]) out.push(Math.log10(m) + p + Math.log10(by));
    const inside = out.filter(v => v > low && v < high);
    if (inside.length > 1) return inside.filter((_, k) => inside.length < 7 || k % Math.ceil(inside.length / 6) === 0);
    return [low + (high - low) * 0.15, low + (high - low) * 0.5, low + (high - low) * 0.85];
  }
  const rough = (high - low) / 4, ten = 10 ** Math.floor(Math.log10(rough)), step = [1, 2, 2.5, 5, 10].map(m => m * ten).find(s => s >= rough), out = [];
  for (let v = Math.ceil(low / step) * step; v < high; v += step) out.push(+v.toPrecision(10));
  return out;
}
function plot(l) {
  const box = $('plot'), W = box.clientWidth, small = W < 560, H = small ? 300 : 390, from = Math.max(2023.6, l.points[0][0]), past = l.points.filter(p => p[0] >= from);
  const hollow = (l.past || []).filter(p => p[1] >= from), all = [...past.map(p => p[1]), l.now, ...l.eighty, ...hollow.map(p => p[2])].map(v => deep(l, v));
  let low = Math.min(...all), high = Math.max(...all);
  const room = (high - low || 1) * 0.08;
  low -= room, high += room;
  if (l.scale === 'share') low = Math.max(0, low), high = Math.min(103, high);
  const paint = tint(l.made), back = v => tens(l) ? 10 ** v : v, scale = marks(l, low, high), left = Math.max(small ? 60 : 92, 16 + 7.6 * Math.max(...scale.map(v => told(l, back(v)).length)));
  const X = t => left + (t - from) / (end - from) * (W - left - 14), Y = v => 16 + (high - v) / (high - low) * (H - 54);
  let s = scale.map(v => `<line x1="${left}" x2="${W - 14}" y1="${Y(v)}" y2="${Y(v)}" stroke="var(--rule)"/><text x="${left - 8}" y="${Y(v) + 4}" text-anchor="end">${esc(told(l, back(v)))}</text>`).join('');
  const [at, thin] = counted(past.map(p => [p[0], X(p[0]), Y(deep(l, p[1]))]), l.record);
  s += `<path d="${at}" fill="none" stroke="${paint}" stroke-width="4.5"/><path d="${thin}M${X(past[past.length - 1][0])} ${Y(deep(l, l.now))}H${X(today)}" stroke="${paint}" stroke-width="2.4" stroke-dasharray="7 5" fill="none"/>`;
  for (const p of hollow) { const x = X(p[1]), y = Y(deep(l, p[2])); s += `<path d="M${x} ${y - 6}L${x + 6} ${y}L${x} ${y + 6}L${x - 6} ${y}Z" fill="var(--bg)" stroke="var(--ink)" stroke-width="1.6"/>`; }
  s += `<path fill="${paint}" d="${loose(l, 90, X, Y, small ? 5 : 8, small ? 1.7 : 2.4)}"/><path d="M${X(today)} 8V${H - 38}" stroke="var(--ink)" stroke-width="2.4"/>`;
  s += `<path d="M${X(end) - 26} ${Y(deep(l, l.middle))}H${X(end) + 6}" stroke="var(--ink)" stroke-width="3"/>`;
  for (let y = Math.ceil(from); y < 2027; y++) if (X(today) - X(y) > 60 && X(y) - left > 8) s += `<text x="${X(y)}" y="${H - 12}" text-anchor="middle">${y}</text>`;
  s += `<text class="strong" x="${X(today)}" y="${H - 12}" text-anchor="middle">today</text><text x="${W - 4}" y="${H - 12}" text-anchor="end">${X(end) - X(today) > 92 ? 'June 2027' : X(end) - X(today) > 60 ? 'June' : ''}</text>`;
  box.innerHTML = `<svg height="${H}" viewBox="0 0 ${W} ${H}" role="img" aria-label="${esc(`${l.name}: ${nowIs(l)} now, ${coarse(l, l.middle)} by 30 June 2027 in the middle, ${range(l)}`)}">${s}</svg><p class="small">Solid: counted. Loose: thrown from our range. The short bar: the middle.${thin ? ' Thin: not counted in between.' : ''}${hollow.length ? ' Hollow: where our rule would have pointed, three to six months before.' : ''}</p>`;
  const svg = box.firstChild;
  svg.onpointermove = e => {
    const x = e.clientX - svg.getBoundingClientRect().left, near = past.reduce((m, p) => Math.abs(X(p[0]) - x) < Math.abs(X(m[0]) - x) ? p : m, past[0]);
    if (x > X(today) + 8) return say(e, `by 30 June 2027\nin the middle ${behind(coarse(l, l.middle), unit(l)[1])}\neight times of ten ${range(l)}`);
    say(e, `${months[Math.min(11, Math.floor(near[0] % 1 * 12))]} ${Math.floor(near[0])}\n${l.unit === 'minutes' || cheap(l) ? told(l, near[1]) : behind(count(l, near[1]), unit(l)[1])}`);
  };
  svg.onpointerleave = hush;
}

// ------------------------------------------------------------------ the machines that do the work of hands: counted, nothing foretold

/** How many times as much as a year before, between two counts on a scale of tens; null where no count is a year older. */
function yearly(l) {
  const P = l.points, then = P[P.length - 1][0] - 1;
  if (P[0][0] > then + 0.004) return null;
  const k = Math.max(1, P.findIndex(p => p[0] >= then)), [a, b] = [P[k - 1], P[k]], f = Math.max(0, Math.min(1, (then - a[0]) / (b[0] - a[0])));
  const x = P[P.length - 1][1] / Math.exp(Math.log(a[1]) + f * (Math.log(b[1]) - Math.log(a[1])));
  return `× ${times(x, x < 1.35)} in a year`;
}
function hands() {
  const some = LINES.filter(l => l.counted && l.group === 'Robots');
  $('hands').innerHTML = some.map(l => `<div class="hand" id="${l.id}"><b>${esc(l.name)}</b><span class="is">${esc(nowIs(l))}</span><span>${yearly(l) || ''}</span><svg data-line="${l.id}"></svg><p class="small">${esc(l.say)}</p><p class="small">Counted on ${day(l.of)}. ${link(l.url, l.source)}</p></div>`).join('');
  drawHands();
}
function drawHands() {
  const from = Math.floor(Math.min(...LINES.filter(l => l.counted && l.group === 'Robots').map(l => l.points[0][0])) + 0.01) - 0.02;
  document.querySelectorAll('#hands svg').forEach(svg => {
    const l = LINES.find(x => x.id === svg.dataset.line), W = svg.clientWidth, H = 60, values = [...l.points.map(p => deep(l, p[1])), deep(l, l.now)];
    const low = Math.min(...values), high = Math.max(...values), X = t => 2 + (t - from) / (today - from) * (W - 8), Y = v => 40 - (v - low) / (high - low || 1) * 34;
    const P = l.points.map(p => [p[0], X(p[0]), Y(deep(l, p[1]))]), last = P[P.length - 1];
    let solid = `M${P[0][1]} ${P[0][2]}`, thin = '';
    // counted once a year: only then may more than a year lie between two counts of a solid road
    const limit = P.every((p, k) => !k || p[0] - P[k - 1][0] > 0.9) ? 1.2 : 0.8;
    for (let k = 1; k < P.length; k++) if (P[k][0] - P[k - 1][0] <= limit) solid += `L${P[k][1]} ${P[k][2]}`; else thin += `M${P[k - 1][1]} ${P[k - 1][2]}L${P[k][1]} ${P[k][2]}`, solid += `M${P[k][1]} ${P[k][2]}`;
    thin += `M${last[1]} ${last[2]}H${X(today)}`;
    svg.setAttribute('viewBox', `0 0 ${W} ${H}`);
    svg.setAttribute('role', 'img');
    svg.setAttribute('aria-label', `${l.name}: ${nowIs(l)}, counted from ${Math.floor(l.points[0][0])} to today`);
    svg.innerHTML = `<path d="${solid}" fill="none" stroke="${tint(l.made)}" stroke-width="4"/><path d="${thin}" fill="none" stroke="${tint(l.made)}" stroke-width="1.6" stroke-dasharray="5 4"/><path d="M${X(today)} 2V42" stroke="var(--ink)" stroke-width="2"/><text x="${Math.min(P[0][1], W - 90)}" y="54">${Math.floor(l.points[0][0] + 0.01)}</text><text class="strong" x="${W - 2}" y="54" text-anchor="end">today</text>`;
  });
}

// ------------------------------------------------------------------ what is set for which day

const DAYS = MONTHS.dates, first = Date.UTC(2026, 11, 28), week = d => Math.max(0, Math.min(26, Math.floor((Date.parse(d.day + 'T00:00:00Z') - first) / 6048e5)));
const hangs = d => {
  const a = askOf(d.hangs), l = LINES.find(x => x.id === d.hangs);
  if (a) return `What hangs on it: <a href="#${a.id}"><b>${of(a.said)} of 100</b> ${raised(a.text)}</a>`;
  if (!l) return '';
  return `What hangs on it: ${l.counted && l.group !== 'Robots' ? esc(l.name) : `<a href="#${l.id}">${esc(l.name)}</a>`}: ${esc(nowIs(l))}${l.counted ? '' : ` now, ${esc(coarse(l, l.middle))} by 30 June`}`;
};
// the day, or the words for the time where nobody has named one
const whenOf = d => d.when ? d.when[0].toUpperCase() + d.when.slice(1) : day(d.day).replace(/ \d{4}$/, '');
function calendar() {
  const W = $('calendar').clientWidth, wide = W / 27, small = W < 700, pitch = small ? 11 : 18;
  const stacks = Array.from({ length: 27 }, () => []);
  DAYS.forEach(d => stacks[week(d)].push(d));
  const most = Math.max(...stacks.map(s => s.length)), H = most * pitch + 46, ground = H - 26, top = ground - most * pitch, at = [];
  let s = `<text class="strong" x="0" y="${top - 6}">today</text><text x="${W}" y="${top - 6}" text-anchor="end">30 June</text><path d="M1 ${ground - most * pitch}V${ground}" stroke="var(--ink)" stroke-width="3"/><path d="M${W - 1} ${ground - most * pitch}V${ground}" stroke="var(--hush)"/><path d="M0 ${ground}H${W}" stroke="var(--hush)" stroke-width="2"/>`;
  stacks.forEach((some, w) => some.forEach((d, k) => {
    const loose = d.sure === 'fixed' ? 0 : d.sure === 'announced' ? 0.4 : 1, n = DAYS.indexOf(d), turn = loose * (((n * 7) % 9) / 8 - 0.5) * 2;
    const cx = (w + 0.5) * wide + loose * (((n * 5) % 7) / 6 - 0.5) * wide * 0.3, cy = ground - 4 - (k + 0.5) * pitch;
    at.push([cx, cy, d.id]);
    s += `<path data-day="${d.id}" d="${chip(cx, cy, wide * (small ? 0.4 : 0.36), pitch * 0.32)}" fill="${tint(d.made)}" transform="rotate(${(turn * 24 + Math.sign(turn) * loose * 6).toFixed(1)} ${cx.toFixed(1)} ${cy.toFixed(1)})"/>`;
  }));
  for (const [y, m] of [[2027, 1], [2027, 2], [2027, 3], [2027, 4], [2027, 5], [2027, 6]]) {
    const x = (Date.UTC(y, m - 1, 1) - first) / 6048e5 * wide;
    s += `<path d="M${x} ${ground}v6" stroke="var(--soft)"/><text x="${x}" y="${H - 6}">${small ? months[m - 1].slice(0, 3) : months[m - 1]}</text>`;
  }
  plates = at;
  $('calendar').innerHTML = `<svg height="${H}" viewBox="0 0 ${W} ${H}" role="group" aria-label="${DAYS.length} dates, one plate each, stacked by week from today to 30 June 2027">${s}</svg>`;
}
function days() {
  let s = '', month = '';
  for (const d of DAYS) {
    const [y, m] = d.day.split('-'), name = d.day < '2027' ? 'Still in December' : `${months[m - 1]} ${y}`;
    if (name !== month) month = name, s += `<p class="month">${name}</p>`;
    s += `<div class="day" id="d-${d.id}"><time datetime="${d.day}">${esc(whenOf(d))}</time><div><b style="color:var(--ink)">${esc(d.name)}</b><small>${esc(MONTHS.sure[d.sure])}</small>${d.say ? `<p>${esc(d.say)}</p>` : ''}${hangs(d) ? `<p>${hangs(d)}</p>` : ''}<small>${link(d.url, d.source)}</small></div></div>`;
  }
  $('days').innerHTML = s;
}
// a plate is small under a finger: the one nearest to the press counts, within so far
let plates = [];
function nearest(e) {
  const svg = $('calendar').firstElementChild.getBoundingClientRect(), x = e.clientX - svg.left, y = e.clientY - svg.top;
  let best = null, least = 22;
  for (const [px, py, id] of plates) {
    const far = Math.hypot(px - x, py - y);
    if (far <= least) least = far, best = id;
  }
  return best;
}
$('calendar').onpointermove = e => { const id = nearest(e); if (!id) return hush(); const d = DAYS.find(x => x.id === id); say(e, `${whenOf(d)} ${d.day.slice(0, 4)}\n${d.name}`); };
$('calendar').onpointerleave = hush;
$('calendar').onclick = e => {
  const id = nearest(e);
  if (!id) return;
  document.querySelectorAll('.day.on').forEach(x => x.classList.remove('on'));
  const row = $('d-' + id);
  row.classList.add('on');
  row.scrollIntoView({ behavior: quiet ? 'auto' : 'smooth', block: 'center' });
};

// ------------------------------------------------------------------ yes or no

let askGroup = '', pile = -1, askOpen = '';
const pileOf = a => Math.min(9, Math.floor(a.said * 10));
$('sum').textContent = Math.round(ASKS.reduce((n, a) => n + a.said, 0));
$('askGroups').innerHTML = ['', ...MONTHS.groups.filter(g => ASKS.some(a => a.group === g))].map(g => `<button data-g="${g}">${g || 'All'}</button>`).join('');
$('askGroups').onclick = e => { const b = e.target.closest('button'); if (b) { askGroup = b.dataset.g; pile = -1; questions(); } };
$('piles').onclick = e => { const g = e.target.closest('.stack'); if (g) { pile = pile === +g.dataset.k ? -1 : +g.dataset.k; askGroup = ''; questions(); } };
$('piles').onpointermove = e => { const p = e.target.closest('[data-ask]'); if (!p) return hush(); const a = askOf(p.dataset.ask); say(e, `${of(a.said)} of 100\n${a.text}`); };
$('piles').onpointerleave = hush;
$('asks').onclick = e => { if (e.target.closest('a')) return; const b = e.target.closest('.row'); if (b) { askOpen = askOpen === b.dataset.id ? '' : b.dataset.id; questions(); } };

function piles() {
  const W = $('piles').clientWidth, small = W < 700, wide = W / 10, h = small ? 9 : 15, gap = small ? 5 : 7, most = Math.max(...Array.from({ length: 10 }, (_, k) => ASKS.filter(a => pileOf(a) === k).length)), H = most * (h + gap) + 52;
  let s = '';
  for (let k = 0; k < 10; k++) {
    const some = ASKS.filter(a => pileOf(a) === k), dim = pile >= 0 && pile !== k ? 0.3 : 1, sure = Math.abs(k - 4.5) / 4.5;
    s += `<g class="stack" data-k="${k}" opacity="${dim}" role="button" tabindex="0" aria-label="${some.length} questions between ${k * 10} and ${k * 10 + 10} of 100"><rect x="${k * wide}" y="0" width="${wide}" height="${H - 30}" fill="transparent"/>`;
    some.forEach((a, n) => { const off = (1 - sure) * wide * 0.07 * (((n * 13 + k * 5) % 7) / 3 - 1); s += `<path data-ask="${a.id}" d="${chip(k * wide + wide / 2 + off, H - 40 - n * (h + gap) - h / 2, wide * 0.4, h / 2)}" fill="${tint(a.made)}" opacity="${askGroup && a.group !== askGroup ? 0.22 : 1}"/>`; });
    s += `<rect x="${k * wide + 3}" y="${H - 34}" width="${wide - 6}" height="3" fill="var(--hush)"/></g>`;
  }
  s += `<text class="strong" x="3" y="${H - 10}">no</text><text x="${W / 2}" y="${H - 10}" text-anchor="middle">as likely as not</text><text class="strong" x="${W - 3}" y="${H - 10}" text-anchor="end">yes</text>`;
  $('piles').innerHTML = `<svg height="${H}" viewBox="0 0 ${W} ${H}" role="group" aria-label="59 questions in ten piles from no to yes">${s}</svg>`;
}
const stop = s => /[.?!]$/.test(s) ? s : s + '.', cap = s => s.charAt(0).toUpperCase() + s.slice(1), less = s => s.replace(/(^|[\s(])-(?=\d)/g, '$1−');
function questions() {
  piles();
  document.querySelectorAll('#askGroups button').forEach(b => b.setAttribute('aria-pressed', pile < 0 && b.dataset.g === askGroup));
  const some = ASKS.filter(a => (!askGroup || a.group === askGroup) && (pile < 0 || pileOf(a) === pile));
  $('asks').innerHTML = some.map(a => {
    const from = a.from && lineOf(a.from), open = a.id === askOpen, voices = [['Our rule alone', a.ours], ['Those who bet money', a.market], ['Others', a.others]].filter(v => v[1] != null);
    return `<button class="row" id="${a.id}" data-id="${a.id}" aria-expanded="${open}" aria-pressed="${open}"><b>${of(a.said)}</b><span>${raised(a.text)}</span><span class="rail" style="--now:${tint(a.made)}">${[a.market, a.others].filter(v => v != null).map(v => `<i class="an" style="left:${v * 100}%"></i>`).join('')}<i class="is" style="left:${a.said * 100}%"></i></span></button>` + (open ? `<div class="open">
<p><b>${of(a.said)} of 100</b>${voices.length > 1 ? ', all voices together' : ''}. ${voices.map(v => `${v[0]}: ${of(v[1])}.`).join(' ')} ${a.reader != null ? `The machine that read everything, not counted in: ${of(a.reader)}.` : ''}</p>
${a.who.map(w => `<p class="small">${link(w.url, w.who)}, ${day(w.said)}: ${of(w.p)} of 100. ${esc(w.how || '')}</p>`).join('')}
${from ? `<p>It hangs on: <button data-line="${from.id}">${esc(from.name)}</button> ${a.whole != null ? `Half of that line's step is counted in; with the whole of it ${of(a.whole)} of 100.` : a.halved != null ? `With half of that line's step ${of(a.halved)} of 100.` : ''}</p>` : ''}
<p class="small">Answered by ${day(a.by)}. Who tells: ${raised(stop(a.settles))} ${raised(a.odd || '')}</p></div>` : '');
  }).join('');
  $('asks').querySelectorAll('[data-line]').forEach(b => { b.onclick = e => { e.stopPropagation(); show(b.dataset.line, true); }; });
}

// ------------------------------------------------------------------ whose word came true

let record = 'good', voice = '';
const records = [['good', 'Good record'], ['mixed', 'Mixed'], ['poor', 'Poor'], ['not scored', 'Not settled yet']];
$('records').innerHTML = records.map(([k, name]) => `<button data-r="${k}">${name} <small>${VOICES.filter(v => v.grade === k).length}</small></button>`).join('');
$('records').onclick = e => { const b = e.target.closest('button'); if (b) { record = b.dataset.r; voice = ''; speakers(); } };
$('voices').onclick = e => { if (e.target.closest('a')) return; const b = e.target.closest('.row'); if (b) { voice = voice === b.dataset.id ? '' : b.dataset.id; speakers(); } };
function speakers() {
  const sameDay = v => new Set(v.says.map(s => s.said)).size === 1;
  document.querySelectorAll('#records button').forEach(b => b.setAttribute('aria-pressed', b.dataset.r === record));
  $('voices').innerHTML = VOICES.filter(v => v.grade === record).map(v => `<button class="row" data-id="${v.id}" aria-expanded="${v.id === voice}" aria-pressed="${v.id === voice}"><b>${esc(v.name)}</b><span>${esc(v.line)}</span><small>${v.says.length ? `${v.says.length} said for 2027` : ''}</small></button>` + (v.id === voice ? `<div class="open"><p>${esc(v.why)}</p>
<ul>${v.counts.map(c => `<li>${link(c.url, /^[a-z]+ /.test(c.by) ? cap(c.by) : c.by)}${c.home ? ' (counted at home)' : ''}: ${esc(c.what)}. <b>${esc(c.result)}</b>${c.says_what ? ` (${esc(c.says_what)})` : ''}.${c.against ? ` Beside it: ${esc(stop(c.against))}` : ''}</li>`).join('')}</ul>
${v.says.length ? `<p class="head">What they say for the first half of 2027${sameDay(v) ? `, on ${day(v.says[0].said)}` : ''}</p><ul>${v.says.map(s => `<li>${link(s.url, s.text)}: <b>${esc(s.number)}</b>, by ${day(s.for)}${sameDay(v) ? '' : `, said on ${day(s.said)}`}</li>`).join('')}</ul>` : ''}</div>` : '')).join('');
}

// ------------------------------------------------------------------ what is praised, and what holds

const grades = [['strong', 'var(--ink)'], ['fair', 'var(--money)'], ['weak', 'var(--hush)'], ['fell', 'none']].map(([k, paint]) => [k, cap(GRADES[k]), paint]);
const abouts = [['firm', 'Firms'], ['state', 'States'], ['person', 'Persons']];
let grade = 'strong', about = '', idea = '', sought = '';
$('abouts').innerHTML = `<button data-a="" data-g="">All 165</button>` + grades.map(g => `<button data-g="${g[0]}" data-a="">${g[1]} <small>${IDEAS.filter(i => i.grade === g[0]).length}</small></button>`).join('');
$('sieve').innerHTML = `<div style="display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:6px 18px;margin:18px 0 8px">${abouts.map(a => `<b>${a[1]}</b>`).join('')}${grades.map(g => abouts.map(a => {
  const some = IDEAS.filter(i => i.grade === g[0] && i.about === a[0]);
  return `<button data-g="${g[0]}" data-a="${a[0]}" aria-label="${a[1]}, ${g[1]}: ${some.length}" style="background:none;border-width:0 0 3px;border-radius:0;padding:8px 0 9px;text-align:left"><svg data-n="${some.length}" data-paint="${g[2]}" height="10"></svg><small>${some.length} ${g[1].toLowerCase()}</small></button>`;
}).join('')).join('')}</div>`;
function sieve() {
  document.querySelectorAll('#sieve svg').forEach(svg => {
    const W = svg.clientWidth, row = Math.floor(W / 19), n = +svg.dataset.n, H = Math.ceil(n / row) * 12 + 2, hollow = svg.dataset.paint === 'none';
    svg.setAttribute('height', H);
    svg.setAttribute('viewBox', `0 0 ${W} ${H}`);
    svg.innerHTML = `<path d="${Array.from({ length: n }, (_, k) => chip(9 + (k % row) * 19, 7 + Math.floor(k / row) * 12, 8, 3.4)).join('')}" fill="${svg.dataset.paint}" stroke="${hollow ? 'var(--matter)' : 'none'}" stroke-width="1.4"/>`;
  });
}
const sift = e => { const b = e.target.closest('button'); if (b) { grade = b.dataset.g; about = b.dataset.a; idea = ''; ideas(); } };
$('abouts').onclick = sift;
$('sieve').onclick = e => { sift(e); $('abouts').scrollIntoView({ behavior: quiet ? 'auto' : 'smooth', block: 'start' }); };
$('seek').oninput = e => { sought = e.target.value.trim().toLowerCase(); ideas(); };
$('ideas').onclick = e => { if (e.target.closest('a')) return; const b = e.target.closest('.row'); if (b) { idea = idea === b.dataset.id ? '' : b.dataset.id; ideas(); } };
function ideas() {
  document.querySelectorAll('#abouts button').forEach(b => b.setAttribute('aria-pressed', !sought && !about && b.dataset.g === grade));
  document.querySelectorAll('#sieve button').forEach(b => { const on = !sought && b.dataset.g === grade && (!about || about === b.dataset.a) || !grade && !sought; b.style.borderColor = on ? 'var(--ink)' : 'var(--rule)'; b.setAttribute('aria-pressed', on); });
  const some = IDEAS.filter(i => sought ? [i.name, ...i.known_as, ...i.sought_as, i.who, i.claim].join(' ').toLowerCase().includes(sought) : (!grade || i.grade === grade) && (!about || i.about === about));
  const named = Object.fromEntries([...grades.map(g => [g[0], g[1].toLowerCase()]), ...abouts.map(a => [a[0], a[1]])]);
  $('ideas').innerHTML = some.map(i => `<button class="row" data-id="${i.id}" aria-expanded="${i.id === idea}" aria-pressed="${i.id === idea}"><span><b>${esc(i.name)}</b><br><small>${named[i.about]}, ${named[i.grade]}</small></span><span>${esc(i.claim)}</span><span class="votes" role="img" aria-label="${i.tests.filter(t => t.for > 0).length} tests for it, ${i.tests.filter(t => t.for < 0).length} against">${[...i.tests].sort((a, b) => b.for - a.for).map(t => `<i class="${t.for > 0 ? '' : t.for < 0 ? 'no' : 'half'}"></i>`).join('')}</span></button>` + (i.id === idea ? `<div class="open">
<p>${link(i.url, i.who)}, ${esc(i.year)}${i.known_as.length ? `; known as ${esc(i.known_as.join(', '))}` : ''}. ${esc(i.against)}</p><ul>${i.tests.map(t => `<li>${t.for > 0 ? 'For' : t.for < 0 ? 'Against' : 'Neither'}: ${link(t.url, `${cap(t.who)}, ${t.year}`)}. ${esc(cap(less(stop(t.result))))}${t.cases ? ` <span class="small">(${esc(t.cases)})</span>` : ''}</li>`).join('')}</ul>
${[['What to do', i.do], ['When it holds', i.when], ['Now', i.now], ['Watch', i.watch]].filter(x => x[1]).map(x => `<p><b>${x[0]}.</b> ${esc(stop(x[1]))}</p>`).join('')}</div>` : '')).join('') || '<p>No idea with these words. Try a shorter word.</p>';
}

// ------------------------------------------------------------------ in times of change

$('practice').innerHTML = abouts.map(a => `<div><h3>${a[1]}</h3>${IDEAS.filter(i => i.about === a[0] && i.change).sort((x, y) => x.change - y.change).slice(0, 6).map(i => `<div><p>${esc(i.do)}</p><button data-id="${i.id}">${esc(i.name)}, ${grades.find(g => g[0] === i.grade)[1].toLowerCase()}</button></div>`).join('')}</div>`).join('');
$('practice').onclick = e => {
  const b = e.target.closest('button');
  if (!b) return;
  idea = b.dataset.id, grade = IDEAS.find(i => i.id === idea).grade, about = '', sought = $('seek').value = '';
  ideas();
  document.querySelector(`#ideas [data-id="${idea}"]`).scrollIntoView({ behavior: quiet ? 'auto' : 'smooth', block: 'start' });
};

// ------------------------------------------------------------------ begin

function fromHash() {
  const id = location.hash.slice(1);
  if (askOf(id)) { askOpen = id; askGroup = ''; pile = -1; questions(); $(id).scrollIntoView({ block: 'start' }); }
  else if (lineOf(id)) show(id, true);
  else if (id && $(id)) $(id).scrollIntoView({ block: 'start' });
}
addEventListener('hashchange', fromHash);
// a second press on the same link changes no address, and the browser says nothing of it
document.addEventListener('click', e => {
  const a = e.target.closest('a[href^="#"]');
  if (a && a.hash === location.hash && !e.ctrlKey && !e.metaKey && !e.shiftKey) { e.preventDefault(); fromHash(); }
});
for (const id of ['piles']) $(id).addEventListener('keydown', e => { if (e.key === 'Enter' || e.key === ' ') { const g = e.target.closest('.stack'); if (g) { e.preventDefault(); pile = pile === +g.dataset.k ? -1 : +g.dataset.k; askGroup = ''; questions(); } } });
let width = 0;
new ResizeObserver(() => { const w = $('glance').clientWidth; if (w !== width) { width = w; glance(); show(picked); drawHands(); calendar(); questions(); sieve(); } }).observe($('glance'));
glance();
show(picked);
hands();
calendar();
days();
questions();
speakers();
ideas();
sieve();
width = $('glance').clientWidth;
fromHash();
}
