{
const $ = id => document.getElementById(id);
const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
const tiers = { matter: 'Matter', life: 'Life', mind: 'People' }, colour = t => `var(--${t})`;
const verdicts = { better: 'a law was clearly nearer', draw: 'too near to tell', worse: 'the simple guess was nearer' };
const quiet = matchMedia('(prefers-reduced-motion: reduce)').matches;
let picked = CLOCKS.findIndex(c => c.id === 'warming'), first = true;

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

// ------------------------------------------------------------------ the two shelves

const order = ['matter', 'life', 'mind'].flatMap(t => CLOCKS.map((c, i) => ({ c, i })).filter(x => x.c.tier === t).sort((a, b) => a.c.ratio - b.c.ratio));
const most = 1.42; // more than this is drawn at the upper edge, with its number

function shelves() {
  const svg = $('shelves'), W = svg.clientWidth, small = W < 640, H = small ? 340 : 420;
  svg.setAttribute('height', H);
  svg.setAttribute('viewBox', `0 0 ${W} ${H}`);
  const up = small ? 112 : 132, down = H - 44, pitch = W / order.length, wide = Math.min(24, pitch * 0.8), high = small ? 7 : 10;
  const y = r => up + (1 - Math.min(r, most)) * (down - up);
  const shelf = (at, name) => {
    let s = '';
    for (let k = 0; k < order.length; k++) s += `<rect x="${k * pitch + pitch * 0.06}" y="${at}" width="${pitch * 0.88}" height="4" fill="var(--hush)"/>`;
    return s + `<text x="2" y="${name[0] === 'a' ? at - 22 : at + 20}">${name}</text>`;
  };
  let s = shelf(up, small ? 'as before' : 'as before: the best simple guess') + shelf(down, 'what came'), told = -99;
  order.forEach(({ c, i }, k) => {
    const x = k * pitch + (pitch - wide) / 2, at = y(c.ratio) - high - 1, b = Math.min(5, wide / 4), fall = at - (up - high - 1);
    if (at > up + 6) for (let d = up + 9; d < at - 5; d += 8) s += `<rect x="${x + wide / 2 - 0.8}" y="${d}" width="1.6" height="3.4" fill="var(--hush)"/>`;
    s += `<g class="plate${i === picked ? ' on' : ''}" tabindex="0" role="button" data-i="${i}" aria-label="${esc(c.name)}: ${verdicts[c.verdict]}" style="transform:translateY(${first && !quiet ? 0 : fall}px)" data-fall="${fall}">
<rect x="${k * pitch}" y="${up - 34}" width="${pitch}" height="${high + 48}" fill="transparent"/>
<path fill="${colour(c.tier)}" d="M${x + b} ${up - 1}H${x + wide - b}L${x + wide} ${up - high + 1}H${x}Z" opacity=".72"/>
<path class="top" fill="${colour(c.tier)}" d="M${x} ${up - high + 1}H${x + wide}L${x + wide - b} ${up - high - 4}H${x + b}Z"/></g>`;
    if (c.ratio > most && x - told > 28) s += `<text x="${Math.min(W - 12, x + wide / 2)}" y="${at - 9}" text-anchor="middle">${c.ratio}</text>`, told = x;
  });
  const words = { tides: 'The harbour of San Francisco', warming: 'The warmth of the Earth', bacteria: 'Fifty thousand generations in a flask', yeast: 'Yeast in a flask', chips: 'Switches on a chip', 'people-long': 'People on Earth since 1700' };
  if (!small) for (const id in words) {
    const k = order.findIndex(o => o.c.id === id), c = order[k].c, at = y(c.ratio), below = id === 'chips', end = c.ratio > 1.2;
    s += `<text class="ink" x="${end ? W - 2 * pitch - 6 : below ? k * pitch : k * pitch + (pitch + wide) / 2 + 9}" y="${below ? at + 20 : at - 3}" text-anchor="${end ? 'end' : 'start'}">${words[id]}</text>`;
  }
  svg.innerHTML = s;
  if (first && !quiet) requestAnimationFrame(() => requestAnimationFrame(() => svg.querySelectorAll('.plate').forEach((g, k) => {
    g.style.transitionDelay = k * 28 + 'ms';
    g.style.transform = `translateY(${g.dataset.fall}px)`;
  })));
  first = false;
}
$('shelves').addEventListener('click', e => { const g = e.target.closest('.plate'); if (g) open(+g.dataset.i, true); });
$('shelves').addEventListener('keydown', e => { const g = e.target.closest('.plate'); if (g && (e.key === 'Enter' || e.key === ' ')) { e.preventDefault(); open(+g.dataset.i, true); } });
$('shelves').addEventListener('pointermove', e => {
  const g = e.target.closest('.plate');
  if (!g) return hush();
  const c = CLOCKS[+g.dataset.i];
  say(e, `${c.name}\n${c.best}: off by ${Math.round(c.ratio * 100)} where the best simple guess is off by 100`);
});
$('shelves').addEventListener('pointerleave', hush);
$('tiers').innerHTML = Object.keys(tiers).map(t => `<div><b style="color:${colour(t)}">${tiers[t]}</b>in ${TIERS[t].better} of ${TIERS[t].of} a law was clearly nearer</div>`).join('');

// ------------------------------------------------------------------ one clock

$('which').innerHTML = Object.keys(tiers).map(t => `<optgroup label="${tiers[t]}">${CLOCKS.map((c, i) => c.tier === t ? `<option value="${i}">${esc(c.name)}</option>` : '').join('')}</optgroup>`).join('');
$('which').onchange = e => open(+e.target.value);
$('prev').onclick = () => open((picked + CLOCKS.length - 1) % CLOCKS.length);
$('next').onclick = () => open((picked + 1) % CLOCKS.length);
$('run').oninput = () => plot();

function open(i, go) {
  picked = i;
  const c = CLOCKS[i];
  document.documentElement.style.setProperty('--now', colour(c.tier));
  $('which').value = i;
  document.querySelectorAll('.plate').forEach(g => g.classList.toggle('on', +g.dataset.i === i));
  $('moment').textContent = c.moment.replace(/ [^.?]*\?$/, '');
  // a law that was told part of what came is listed, but it made no forecast and is never named the nearest
  const won = c.laws.find(l => !l.given) || c.laws[0];
  $('why').innerHTML = `<b>Nearest: ${esc(won.name)}.</b> ${esc(c.why)}`;
  $('more').textContent = c.more || '';
  $('note').textContent = c.note || '';
  $('sources').innerHTML = 'Sources: ' + (c.sources || []).map(s => `${esc(s.what)}: ${/^https?:/.test(s.url || '') ? `<a href="${esc(s.url)}">${esc(s.source)}</a>` : esc(s.source)}`).join(' · ');
  const end = Math.max(1.05, Math.min(2.5, Math.max(...c.laws.map(l => l.ratio))));
  $('laws').innerHTML = c.laws.map(l => `<div class="law${l === won ? ' best' : ''}"><span>${esc(l.name)}${l.given ? '<em>, told what came: no forecast</em>' : ''}</span><small>${esc(l.miss)}</small><div class="bar"><i style="width:${Math.min(1, l.ratio / end) * 100}%"></i><u style="left:${100 / end}%"></u></div></div>`).join('');
  $('lawsNote').textContent = `How far off each was over ${c.forecasts === 1 ? 'the one forecast' : `all ${c.forecasts.toLocaleString('en-GB')} forecasts`}. The upright line is the best simple guess: ${c.simple}.`;
  const runs = c.runs || [];
  $('pull').hidden = runs.length < 2;
  $('pull').style.display = runs.length < 2 ? 'none' : '';
  $('run').max = Math.max(0, runs.length - 1);
  const asked = c.title_run ?? runs.findIndex(r => c.title.startsWith(r.clock));
  $('run').value = asked > 0 ? asked : Math.floor((runs.length - 1) / 2);
  plot();
  if (location.hash.slice(1) !== c.id && go !== undefined) history.replaceState(null, '', '#' + c.id);
  if (go) $('case').scrollIntoView({ behavior: quiet ? 'auto' : 'smooth', block: 'start' });
}

function plot() {
  const c = CLOCKS[picked], turned = c.runs && c.runs[+$('run').value];
  hush();
  $('title').textContent = turned && c.title_for ? c.title_for.replace('{clock}', turned.clock) : c.title;
  if (turned) return line(c, turned);
  $('plot').innerHTML = c.kind === 'pairs' ? pairs(c) : c.kind === 'share' ? share(c) : miss(c);
}

/** Several laws from the same moment, and what came. */
function line(c, r) {
  const box = $('plot'), W = box.clientWidth, small = W < 560, H = small ? 300 : 400, right = small ? 12 : 172, axis = r.axis || c.axis;
  $('at').textContent = r.line ? `${r.line}, ${r.clock}` : r.clock;
  const X = t => 8 + t * (W - right - 16), Y = v => 34 + (1 - v) * (H - 70), path = ps => ps.map((p, k) => `${k ? 'L' : 'M'}${X(p[0]).toFixed(1)} ${Y(p[1]).toFixed(1)}`).join('');
  const now = X(r.paths[0].at[0][0]), near = r.paths.find(p => p.law === r.nearest) || r.paths[0];
  let s = `<line x1="${now}" x2="${now}" y1="22" y2="${H - 30}" stroke="var(--hush)" stroke-width="3" stroke-dasharray="14 5"/><text class="strong" x="${Math.max(30, Math.min(W - right - 40, now))}" y="14" text-anchor="middle">${esc(r.clock)}</text>`;
  s += `<text x="8" y="${Y(1) + 4 - 12}">${esc(axis.v[1])}</text><text x="8" y="${H - 34}">${esc(axis.v[0])}</text><text x="8" y="${H - 8}">${esc(axis.t[0])}</text><text x="${W - right - 8}" y="${H - 8}" text-anchor="end">${esc(axis.t[1])}</text>`;
  s += `<path d="${path(r.known)}" fill="none" stroke="var(--ink)" stroke-width="2.4" opacity=".55"/>`;
  for (const p of r.paths) if (p !== near) s += `<path d="${path(p.at)}" fill="none" stroke="var(--hush)" stroke-width="2.2" stroke-dasharray="2 5" stroke-linecap="round"/>`;
  s += `<path d="${path(near.at)}" fill="none" stroke="var(--now)" stroke-width="3.6" stroke-dasharray="9 5"/><path d="${path(r.came)}" fill="none" stroke="var(--ink)" stroke-width="3.2"/>`;
  if (!small) {
    const ends = [...r.paths.map(p => ({ name: p.name, y: Y(p.at[p.at.length - 1][1]), from: p.at[p.at.length - 1], near: p === near })), { name: 'what came', y: Y(r.came[r.came.length - 1][1]), from: r.came[r.came.length - 1], came: true }].sort((a, b) => a.y - b.y);
    ends.forEach((e, k) => { e.at = Math.max(e.y, k ? ends[k - 1].at + 19 : 18); });
    for (let k = ends.length - 1, low = H - 40; k >= 0; k--, low = ends[k + 1].at - 19) ends[k].at = Math.min(ends[k].at, low);
    for (const e of ends) s += `<path d="M${X(e.from[0]) + 3} ${Y(e.from[1])}L${W - right + 2} ${e.at}" stroke="var(--rule)" fill="none"/><text class="${e.came ? 'strong' : e.near ? 'ink' : ''}" x="${W - right + 7}" y="${e.at + 4}">${esc(e.name)}</text>`;
  }
  box.innerHTML = `<svg height="${H}" viewBox="0 0 ${W} ${H}" role="img" aria-label="${esc(r.near)}">${s}</svg><div class="key"><span><i style="background:var(--ink)"></i>what came</span><span><i style="background:var(--now)"></i>${esc(near.name)}</span><span><i style="background:var(--hush)"></i>the other laws</span></div><p>${esc(r.near)}</p><p class="small">${esc(c.unit)}</p>`;
  const svg = box.firstChild;
  svg.onpointermove = e => {
    const b = svg.getBoundingClientRect(), x = e.clientX - b.left;
    if (x < now - 6 || x > W - right + 20) return hush();
    const k = r.came.reduce((m, p, n) => Math.abs(X(p[0]) - x) < Math.abs(X(r.came[m][0]) - x) ? n : m, 0), t = r.came[k][0];
    const said = r.paths.map(p => { const n = p.at.findIndex(q => Math.abs(q[0] - t) < 1e-4); return n < 0 ? null : `${p.name}: ${p.said[n]}`; }).filter(Boolean);
    say(e, [`came: ${r.truth[k]}`, ...said].join('\n'));
  };
  svg.onpointerleave = hush;
}

/** Things measured, each with what was said. */
const pairs = c => `<div class="key"><span><i style="background:var(--ink)"></i>measured</span><span><i style="background:var(--now)"></i>${esc(c.said_name)}</span><span><i style="background:var(--hush)"></i>${esc(c.guess_name)}</span></div>` + c.rows.map((r, k) => `${r.head && r.head !== (c.rows[k - 1] || {}).head ? `<p class="small">${esc(r.head)}</p>` : ''}<div class="pair">${esc(r.name)}<div class="axis"><u style="left:${r.g * 100}%"></u><b style="left:${r.s * 100}%"></b><i style="left:${r.m * 100}%"></i></div><span class="small">measured ${esc(r.measured)} · ${esc(c.said_name)}: ${esc(r.said)} · ${esc(c.guess_name)}: ${esc(r.guess)}</span></div>`).join('') + `<p class="small">${c.of > c.rows.length ? `${c.rows.length} of ${c.of} shown. ` : ''}${esc(c.unit || '')}</p>`;

/** Of a hundred, how many were said to be there still, and how many were. */
const share = c => `<p class="small">${esc(c.counted)} ${esc(c.after)}, of a hundred</p>` + c.groups.map(g => `<div class="pair">${esc(g.name)} <span class="small">(${g.n.toLocaleString('en-GB')} counted)</span><div class="of said"><span>said</span><i style="width:${g.said}%"></i><b>${g.said}</b></div><div class="of"><span>came</span><i style="width:${g.came}%"></i><b>${g.came}</b></div></div>`).join('');

/** How far off each law was, by how far it looked ahead. */
const miss = c => { const top = Math.max(...c.rows.flatMap(r => r.at.map(a => a[2]))); return `<p class="small">How far off, by how far ahead one asks (${esc(c.unit)})</p>` + c.rows[0].at.map((a, k) => `<div class="pair"><b>${esc(a[0])} ahead</b>${[...c.rows].sort((p, q) => p.at[k][2] - q.at[k][2]).map((r, n) => `<div class="of${n ? '' : ' said'}" style="grid-template-columns:minmax(7rem,13rem) minmax(0,1fr) 6.5rem"><span>${esc(r.name)}</span><i style="width:${r.at[k][2] / top * 100}%;${n ? 'background:var(--hush)' : ''}"></i><small>${esc(r.at[k][1])}</small></div>`).join('')}</div>`).join(''); };

// ------------------------------------------------------------------ what one more number costs

/** The same curves on the years that set them, and on the ten years after. */
function knobs() {
  const box = $('knobs'), W = Math.min(box.clientWidth, 860), small = W < 560, H = small ? 280 : 330, right = small ? 14 : 214, left = 46;
  const X = k => left + 14 + k * (W - right - left - 28) / 7, Y = v => 22 + (3 - Math.log10(v)) * (H - 66) / 3.7;
  const rows = [['later', 'the ten years after', 'var(--ink)', 3.2], ['set', 'the 20 years that set it', 'var(--hush)', 3.2]];
  let s = [1, 10, 100, 1000].map(v => `<line x1="${left}" x2="${W - right}" y1="${Y(v)}" y2="${Y(v)}" stroke="var(--rule)"/><text x="${left - 8}" y="${Y(v) + 4}" text-anchor="end">${v.toLocaleString('en-GB')}</text>`).join('');
  s += KNOBS.set.map((_, k) => `<text x="${X(k)}" y="${H - 24}" text-anchor="middle">${k + 1}</text>`).join('') + `<text x="${X(0) - 6}" y="${H - 5}">numbers that may be set</text>`;
  for (const [key, name, colour, width] of rows) {
    const at = KNOBS[key];
    s += `<path d="${at.map((v, k) => `${k ? 'L' : 'M'}${X(k).toFixed(1)} ${Y(v).toFixed(1)}`).join('')}" fill="none" stroke="${colour}" stroke-width="${width}" stroke-linejoin="round"/>`;
    s += small ? '' : `<text class="${key === 'later' ? 'strong' : 'ink'}" x="${W - right + 8}" y="${Y(at[7]) + 4}">${name}</text>`;
  }
  s += `<line id="pin" y1="16" y2="${H - 40}" stroke="var(--hush)" stroke-dasharray="3 4" visibility="hidden"/>`;
  box.innerHTML = `<svg height="${H}" viewBox="0 0 ${W} ${H}" style="max-width:${W}px" role="img" aria-label="With one number a curve misses the ten years after by ${KNOBS.later[0].toFixed(1)}, with two by ${KNOBS.later[1].toFixed(1)}, with eight by ${Math.round(KNOBS.later[7])}; the 20 years that set it by ${KNOBS.set[0].toFixed(1)}, ${KNOBS.set[1].toFixed(1)} and ${KNOBS.set[7].toFixed(1)}">${s}</svg>`
    + (small ? `<div class="key">${rows.map(r => `<span><i style="background:${r[2]}"></i>${r[1]}</span>`).join('')}</div>` : '');
  const svg = box.firstChild, pin = svg.querySelector('#pin'), n = v => v < 10 ? v.toFixed(1) : Math.round(v);
  svg.onpointermove = e => {
    const k = Math.max(0, Math.min(7, Math.round((e.clientX - svg.getBoundingClientRect().left - left - 14) / ((W - right - left - 28) / 7))));
    pin.setAttribute('x1', X(k)), pin.setAttribute('x2', X(k)), pin.setAttribute('visibility', 'visible');
    say(e, `${k + 1} ${k ? 'numbers' : 'number'} to set\nthe 20 years that set it: ${n(KNOBS.set[k])}\nthe ten years after: ${n(KNOBS.later[k])}`);
  };
  svg.onpointerleave = () => { hush(); pin.setAttribute('visibility', 'hidden'); };
}

// ------------------------------------------------------------------ the clock at today

let group = 0, date = 1, who = null;
const head = paint => `<svg viewBox="0 0 62 76" aria-hidden="true" fill="${paint}"><path d="M17 13L31 3L47 9L31 22Z"/><path d="M47 9L56 25L41 31L31 22Z" opacity=".78"/><path d="M17 13L8 29L20 37L31 22Z" opacity=".9"/><path d="M20 37L31 22L41 31L38 45L26 47Z"/><path d="M56 25L55 42L38 45L41 31Z" opacity=".62"/><path d="M8 29L5 41L11 45L13 57L26 47L20 37Z" opacity=".84"/><path d="M13 57L17 63L28 62L38 45L26 47Z" opacity=".7"/><path d="M55 42L49 55L50 72L30 74L28 62L38 45Z" opacity=".5"/></svg>`;
const heads = () => TODAY.heads.filter(h => h.group === TODAY.groups[group].id);
$('groups').innerHTML = TODAY.groups.map((g, i) => `<button data-i="${i}">${esc(g.name)}</button>`).join('');
$('groups').onclick = e => { const b = e.target.closest('button'); if (b) { group = +b.dataset.i; date = TODAY.groups[group].dates.length - 1; who = null; stays(); } };
$('dates').onclick = e => { const b = e.target.closest('button'); if (b) { date = +b.dataset.i; stays(); } };
$('heads').onclick = e => { const b = e.target.closest('button'); if (b) { who = who === b.dataset.id ? null : b.dataset.id; stays(); if (who) $('who').scrollIntoView({ block: 'nearest', behavior: quiet ? 'auto' : 'smooth' }); } };

function stays() {
  const g = TODAY.groups[group], paint = g.id === 'states' ? 'var(--steel)' : g.id === 'richest' ? 'var(--gold)' : 'var(--mind)';
  const chance = h => date ? h.chance[date - 1] : 1, list = heads();
  document.querySelectorAll('#groups button').forEach((b, i) => b.setAttribute('aria-pressed', i === group));
  $('dates').innerHTML = g.dates.map((d, i) => `<button data-i="${i}" aria-pressed="${i === date}">${esc(d.name)}</button>`).join('');
  const last = h => h.chance[h.chance.length - 1];
  $('heads').innerHTML = [...list].sort((a, b) => last(b) - last(a)).map(h => `<button data-id="${esc(h.id)}" aria-pressed="${h.id === who}"><span style="opacity:${Math.max(0.07, chance(h))};display:block">${head(paint)}</span><b>${Math.round(chance(h) * 100)}</b>${esc(h.name)}<span>${esc(h.seat.replace(/^(Leader|Chief) of /, '').replace(' of the richest', ''))}</span></button>`).join('');
  const h = list.find(x => x.id === who), sum = list.reduce((a, x) => a + chance(x), 0);
  $('who').innerHTML = h
    ? `<h3>${esc(h.name)}</h3><p>${esc([h.seat, h.office].filter(Boolean).join(', '))}. ${esc(h.since)} ${esc(h.why)}</p><p>${[...new Set(h.such)].map(esc).join(' ')}</p><p class="small">The reading model says ${h.reader.map((r, i) => `≈ ${Math.round(r * 100)} of 100 for ${esc(g.dates[i + 1].name)}`).join(', ')}. ${esc(TODAY.readerIs)}</p>`
    : `<p>${date ? `About ${Math.round(sum)} of these ${list.length} are still there ${g.dates[date].name.startsWith('end') ? 'at the ' : 'in '}${esc(g.dates[date].name)}.` : `All ${list.length} as they are today.`} Press a head to see why.</p><p class="small">${esc(g.counted)} ${esc(g.tried)}</p>`;
}

const cell = (label, html) => `<td data-l="${esc(label)}"><span>${html}</span></td>`, dash = n => String(n).replace('-', '−'), of = x => x > 0.99 ? 'over 99' : x < 0.01 ? 'under 1' : Math.round(x * 100);
function table(id, names, rows) {
  $(id).tHead.innerHTML = `<tr>${names.map(n => `<th scope="col">${esc(n)}</th>`).join('')}</tr>`;
  $(id).tBodies[0].innerHTML = rows.map(r => `<tr>${r.map((x, k) => k ? cell(names[k], x) : `<td>${x}</td>`).join('')}</tr>`).join('');
}
const said = x => x ? `${of(x.chance)}<small>reader ≈ ${of(x.reader)}</small>` : '';
const count = n => Math.round(n).toLocaleString('en-GB');
table('states', ['State', 'Grew lately, a year', 'To 2031, a year', 'Millions of people in 2031', 'Ruled by its voters in 2030, of 100'], TODAY.states.map(s => [
  esc(s.name), `${dash(s.growth.now)}%`, `<b>${dash(s.growth.middle)}%</b><small>${dash(s.growth.low)} to ${dash(s.growth.high)}</small>`, `${count(s.people.middle)}<small>today ${count(s.people.now)}</small>`, said(s.voters)]));
const when = f => { const y = f.at, m = ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December']; return `${m[Math.floor((y % 1) * 12 + 0.01)]} ${Math.floor(y)}`; };
const money = n => n >= 100 ? Math.round(n).toLocaleString('en-GB') : +n.toPrecision(2);
table('firms', ['Firm', 'Sales now', 'One year on', 'Three years on', 'Keeps of a dollar, in three years', 'Among the ten largest, end of 2031, of 100'], TODAY.firms.map(f => [
  esc(f.name) + ((f.sales || []).some(s => s.rare) || (f.keeps || {}).rare ? ' *' : ''), f.sales ? money(f.sales[0].now) : '', ...[0, 1].map(k => f.sales && f.sales[k] ? `<b>${money(f.sales[k].middle)}</b><small>${money(f.sales[k].low)} to ${money(f.sales[k].high)}</small>` : ''),
  f.keeps ? `${dash(Math.round(f.keeps.middle))} cents<small>today ${dash(Math.round(f.keeps.now))}; ${dash(Math.round(f.keeps.low))} to ${dash(Math.round(f.keeps.high))}</small>` : '', f.ten ? said(f.ten[f.ten.length - 1]) : '']));

// ------------------------------------------------------------------ begin

const fromHash = () => CLOCKS.findIndex(c => c.id === location.hash.slice(1));
addEventListener('hashchange', () => { const i = fromHash(); if (i >= 0 && i !== picked) open(i); });
let width = 0;
new ResizeObserver(() => { const w = $('shelves').clientWidth; if (w !== width) { width = w; shelves(); plot(); knobs(); } }).observe($('shelves'));
const asked = fromHash();
open(asked >= 0 ? asked : picked);
date = TODAY.groups[0].dates.length - 1;
stays();
}
