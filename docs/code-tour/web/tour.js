/* The tour player: a stage of boxes (the scripts), wires that light up step by step, then a quiz. */

const CELL_W = 250, CELL_H = 132, BOX_W = 196, BOX_H = 52;
let activeTour = null;

function stageGeometry(tour) {
  const keys = Object.keys(tour.actors);
  const maxX = Math.max(...keys.map(k => tour.actors[k].x)), maxY = Math.max(...keys.map(k => tour.actors[k].y));
  const centre = k => ({ x: tour.actors[k].x * CELL_W + CELL_W / 2, y: tour.actors[k].y * CELL_H + CELL_H / 2 + 6 });
  return { keys, W: (maxX + 1) * CELL_W, H: (maxY + 1) * CELL_H + 12, centre };
}

/* Where a line from the middle of a box leaves its edge. */
function edgeOf(c, toward, pad) {
  const dx = toward.x - c.x, dy = toward.y - c.y;
  const t = Math.min((BOX_W / 2 + pad) / Math.abs(dx || 1e-6), (BOX_H / 2 + pad) / Math.abs(dy || 1e-6));
  return { x: c.x + dx * t, y: c.y + dy * t };
}
function wirePath(geo, tour, a, b) {
  const A = geo.centre(a), B = geo.centre(b);
  const sameRow = tour.actors[a].y === tour.actors[b].y, sameCol = tour.actors[a].x === tour.actors[b].x;
  const span = Math.abs(tour.actors[a].x - tour.actors[b].x), rise = Math.abs(tour.actors[a].y - tour.actors[b].y);
  const mx = (A.x + B.x) / 2, my = (A.y + B.y) / 2;
  const dx = B.x - A.x, dy = B.y - A.y, len = Math.hypot(dx, dy) || 1;
  let bend = 22;
  if ((sameRow && span > 1) || (sameCol && rise > 1)) bend = 72;
  const ctl = { x: mx - dy / len * bend, y: my + dx / len * bend };
  if (sameRow && span > 1 && tour.actors[a].y === 0) ctl.y = my + 72;
  const from = edgeOf(A, ctl, 2), to = edgeOf(B, ctl, 6);
  const mid = { x: .25 * from.x + .5 * ctl.x + .25 * to.x, y: .25 * from.y + .5 * ctl.y + .25 * to.y };
  return { d: `M${from.x} ${from.y} Q${ctl.x} ${ctl.y} ${to.x} ${to.y}`, mid };
}

/* A place for a wire's label that covers no box and no other label: along the wire if there is room,
   otherwise just above or below it. */
function labelSpot(geo, tour, a, b, w, width, placed) {
  const boxes = geo.keys.map(k => geo.centre(k)).map(c => ({ x0: c.x - BOX_W / 2, x1: c.x + BOX_W / 2, y0: c.y - BOX_H / 2, y1: c.y + BOX_H / 2 }));
  const hits = (p, r) => p.x - width / 2 < r.x1 && p.x + width / 2 > r.x0 && p.y - 10 < r.y1 && p.y + 10 > r.y0;
  const clear = p => p.x - width / 2 > -4 && p.x + width / 2 < geo.W + 4 && p.y > 10 && p.y < geo.H - 8 &&
    !boxes.some(r => hits(p, r)) && !placed.some(q => Math.abs(q.x - p.x) < (q.width + width) / 2 + 4 && Math.abs(q.y - p.y) < 22);
  const A = geo.centre(a), B = geo.centre(b);
  const candidates = [w.mid];
  for (const off of [BOX_H / 2 + 13, BOX_H / 2 + 36, BOX_H / 2 + 58]) {
    candidates.push({ x: w.mid.x, y: Math.min(A.y, B.y) - off }, { x: w.mid.x, y: Math.max(A.y, B.y) + off });
  }
  for (const off of [22, -22, 44, -44]) candidates.push({ x: w.mid.x, y: w.mid.y + off });
  const spot = candidates.find(clear) || w.mid;
  placed.push({ x: spot.x, y: spot.y, width });
  return spot;
}

function pageTour(id, stepArg) {
  const tour = TOURS.find(t => t.id === id);
  if (!tour) return pageTours();
  const geo = stageGeometry(tour);
  const n = tour.steps.length;
  let step = Math.max(0, Math.min(n, Number(stepArg) || 0));
  let timer = 0, playing = false;

  const svg = s("svg", { viewBox: `0 0 ${geo.W} ${geo.H}`, role: "img", "aria-label": tour.title });
  const defs = s("defs", null, s("marker", { id: "head", viewBox: "0 0 10 10", refX: 8, refY: 5, markerWidth: 7, markerHeight: 7, orient: "auto" }, s("path", { d: "M0 0 L10 5 L0 10 z", fill: "var(--accent)" })),
    s("marker", { id: "headOld", viewBox: "0 0 10 10", refX: 8, refY: 5, markerWidth: 6, markerHeight: 6, orient: "auto" }, s("path", { d: "M0 0 L10 5 L0 10 z", fill: "var(--line2)" })));
  const wires = s("g"), boxes = s("g"), labels = s("g");
  svg.append(defs, wires, boxes, labels);
  const actorEls = {};
  for (const key of geo.keys) {
    const actor = tour.actors[key], c = geo.centre(key);
    const g = s("g", { class: "actor" + (actor.go ? " go" : ""), transform: `translate(${c.x} ${c.y})`, tabindex: actor.go ? "0" : null },
      s("rect", { class: "halo", x: -BOX_W / 2, y: -BOX_H / 2, width: BOX_W, height: BOX_H, rx: 12 }),
      s("rect", { x: -BOX_W / 2, y: -BOX_H / 2, width: BOX_W, height: BOX_H, rx: 12 }),
      s("text", { "text-anchor": "middle", y: actor.sub ? -3 : 5, style: actor.label.length > 24 ? { "font-size": "11.5px" } : null }, actor.label),
      actor.sub ? s("text", { class: "sub", "text-anchor": "middle", y: 14 }, actor.sub) : null);
    if (actor.go) {
      const href = actor.go[0] === "t" ? typeHref(actor.go[1]) : memberHref(actor.go[1]);
      g.append(s("title", null, "Open " + actor.label));
      g.addEventListener("click", () => location.hash = href);
      g.addEventListener("keydown", ev => { if (ev.key === "Enter") location.hash = href; });
    }
    actorEls[key] = g;
    boxes.append(g);
  }

  const narr = h("div", { class: "card narr", "aria-live": "polite" });
  const timerBar = h("div", { class: "timer" }, h("i"));
  const dots = h("div", { class: "dots" });

  function paintStage() {
    const current = tour.steps[step];
    const lit = new Set(current ? [...current.lit, ...current.arrows.flatMap(a => [a[0], a[1]])] : geo.keys);
    const seen = new Set(tour.steps.slice(0, step + 1).flatMap(x => [...x.lit, ...x.arrows.flatMap(a => [a[0], a[1]])]));
    for (const key of geo.keys) {
      actorEls[key].classList.toggle("on", Boolean(current) && lit.has(key));
      actorEls[key].classList.toggle("off", Boolean(current) && !lit.has(key) && !seen.has(key));
    }
    wires.replaceChildren();
    labels.replaceChildren();
    const previous = step > 0 && current ? tour.steps[step - 1] : null;
    for (const [a, b] of previous ? previous.arrows : [])
      wires.append(s("path", { class: "wire old", d: wirePath(geo, tour, a, b).d, "marker-end": "url(#headOld)" }));
    const placed = [];
    (current ? current.arrows : []).forEach(([a, b, label], i) => {
      const w = wirePath(geo, tour, a, b);
      wires.append(s("path", { class: "wire", d: w.d, "marker-end": "url(#head)" }));
      const packet = s("circle", { class: "packet", r: 5 });
      packet.append(s("animateMotion", { dur: "1.4s", repeatCount: "indefinite", begin: `-${i * .25}s`, path: w.d }));
      wires.append(packet);
      if (label) {
        const width = label.length * 6.8 + 14;
        const at = labelSpot(geo, tour, a, b, w, width, placed);
        labels.append(s("g", { class: "wlabel", transform: `translate(${at.x} ${at.y})` },
          s("rect", { x: -width / 2, y: -10, width, height: 20, rx: 6 }), s("text", { "text-anchor": "middle", y: 4 }, label)));
      }
    });
    // where the stage scrolls sideways (a phone), bring the lit boxes into view
    requestAnimationFrame(() => {
      const stage = svg.parentElement, keys = current ? [...lit] : [];
      if (!stage || !keys.length || stage.scrollWidth <= stage.clientWidth) return;
      const middle = keys.reduce((sum, k) => sum + geo.centre(k).x, 0) / keys.length;
      stage.scrollLeft = middle * svg.clientWidth / geo.W - stage.clientWidth / 2;
    });
  }

  function paintQuiz() {
    let right = 0, answered = 0;
    const total = tour.quiz.length;
    const next = TOURS[TOURS.indexOf(tour) + 1];
    const verdict = h("div");
    const finish = () => {
      setTourDone(tour.id);
      verdict.replaceChildren(h("h3", null, total ? `${right} of ${total} right. ` : "", "Tour finished \u2713"),
        h("div", { class: "chips" },
          next ? h("a", { class: "btn primary", href: "#/tour/" + next.id }, "Next tour: " + next.title + " \u2192") : null,
          h("a", { class: "btn", href: "#/tours" }, "All tours")));
    };
    const blocks = tour.quiz.map((q, qi) => {
      const why = h("p", { class: "muted small" });
      const opts = q.options.map((o, oi) => h("button", { class: "opt" }, inline(o)));
      opts.forEach((btn, oi) => btn.addEventListener("click", () => {
        const ok = oi === q.answer;
        opts[q.answer].classList.add("right");
        if (!ok) btn.classList.add("wrong");
        opts.forEach(b => b.disabled = true);
        why.replaceChildren(ok ? "Yes! " : "Not quite. ", ...inline(q.why));
        if (ok) right++;
        if (++answered === total) finish();
      }));
      return h("div", { class: "quiz" }, h("h3", null, `${qi + 1}. `, inline(q.q)), opts, why);
    });
    narr.replaceChildren(h("p", { class: "step-n" }, "Quick check"), ...blocks, verdict,
      h("div", { class: "controls" }, h("button", { class: "btn", onclick: () => show(n - 1) }, "\u2190 Back"), h("button", { class: "btn", onclick: () => show(0) }, "Start again")));
    if (!total) finish();
    decorate(narr);
  }

  function paintNarration() {
    const current = tour.steps[step];
    if (!current) return paintQuiz();
    const code = current.code.length ? [h("p", { class: "small muted" }, "Peek at the methods:"), h("div", { class: "chips" }, current.code.map(mi => {
      const chip = h("button", { class: "chip mono", title: firstLine(M[mi].note) }, dot(memberFolder(mi)), memberTitle(mi, true));
      chip.addEventListener("click", () => { pause(); openDrawer(mi); });
      return chip;
    }))] : null;
    narr.replaceChildren(
      h("p", { class: "step-n" }, `Step ${step + 1} of ${n}`),
      h("h3", null, current.title),
      h("div", { class: "plain" }, rich(current.text)),
      ...(code || []),
      h("div", { class: "controls" },
        h("button", { class: "btn", disabled: step === 0, onclick: () => { pause(); show(step - 1); } }, "\u2190 Back"),
        h("button", { class: "btn", onclick: () => playing ? pause() : play() }, playing ? "\u23F8 Pause" : "\u25B6 Play"),
        h("button", { class: "btn primary", onclick: () => { pause(); show(step + 1); } }, step === n - 1 ? "Quiz \u2192" : "Next \u2192")),
      timerBar);
    decorate(narr);
  }

  function paintDots() {
    dots.replaceChildren(...Array.from({ length: n + 1 }, (_, i) => h("button", {
      class: i === step ? "on" : i < step ? "past" : "", "aria-label": i < n ? `Step ${i + 1}: ${tour.steps[i].title}` : "Quiz", title: i < n ? tour.steps[i].title : "Quiz",
      onclick: () => { pause(); show(i); } })));
  }

  function duration() {
    const text = tour.steps[step] ? tour.steps[step].text : "";
    return Math.min(15000, 3500 + text.length * 40);
  }
  function schedule() {
    clearTimeout(timer);
    timerBar.classList.remove("run");
    if (!playing || step >= n) return;
    void timerBar.offsetWidth; // restart the bar
    timerBar.style.setProperty("--t", duration() + "ms");
    timerBar.classList.add("run");
    timer = setTimeout(() => show(step + 1), duration());
  }
  function play() { playing = true; if (step >= n) step = 0; show(step); }
  function pause() { playing = false; clearTimeout(timer); timerBar.classList.remove("run"); const b = $$(".controls button", narr)[1]; if (b) b.textContent = "\u25B6 Play"; }
  function show(i) {
    step = Math.max(0, Math.min(n, i));
    if (step >= n) playing = false;
    paintStage();
    paintNarration();
    paintDots();
    schedule();
    history.replaceState(null, "", `#/tour/${tour.id}/${step}`);
  }

  activeTour = {
    stop: () => { playing = false; clearTimeout(timer); },
    key: ev => {
      if (ev.key === "ArrowRight") { pause(); show(step + 1); }
      else if (ev.key === "ArrowLeft") { pause(); show(step - 1); }
      else if (ev.key === " " && !ev.target.closest("button, a")) { ev.preventDefault(); playing ? pause() : play(); }
    }
  };
  paintStage();
  paintNarration();
  paintDots();

  return h("div", { class: "page wide" },
    crumbs(link("#/tours", "Guided tours"), h("span", null, tour.group), h("span", null, tour.title)),
    h("h1", null, (ICONS[tour.icon] || "") + " " + tour.title),
    h("p", { class: "muted" }, tour.blurb),
    h("div", { class: "tour-shell" }, h("div", null, h("div", { class: "stage tour-stage" }, svg), dots,
      h("p", { class: "muted small" }, "Click a box to open that class. Keys: \u2190 \u2192 to step, space to play.")), narr));
}
