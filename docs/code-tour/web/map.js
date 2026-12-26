/* The mind map (a tree that opens branch by branch) and the "who uses whom" picture. */

const mapState = { open: new Set(["root", "plays", "code"]), view: null };

function mapTree() {
  const topic = (n, id) => ({ id, label: n.label, color: "var(--accent)", note: n.note,
    href: n.tour ? "#/tour/" + n.tour : n.go ? (n.go[0] === "t" ? typeHref(n.go[1]) : memberHref(n.go[1])) : null,
    sym: n.tour ? "\u25B6" : "", kids: n.kids ? () => n.kids.map((k, i) => topic(k, id + "." + i)) : null });
  const memberNode = mi => ({ id: "m" + mi, label: memberTitle(mi), color: folderColor(memberFolder(mi)), href: memberHref(mi), done: isRead(mi), note: firstLine(M[mi].note) });
  // under a file, a class split over several files shows only that file's part (and needs its own id there)
  const typeNode = (ti, fi) => {
    const split = T[ti].more !== undefined && fi !== undefined, mine = split ? T[ti].members.filter(mi => M[mi].f === fi) : T[ti].members;
    return { id: "t" + ti + (split ? "@" + fi : ""), label: T[ti].n, color: folderColor(typeFolder(ti)), href: typeHref(ti), sym: "", note: firstLine(T[ti].about),
      kids: mine.length ? () => mine.map(memberNode) : null };
  };
  const folderNode = (d, di) => ({ id: "d" + di, label: d.k, color: folderColor(di), href: "#/d/" + di, note: firstLine(d.about),
    kids: () => d.files.map(fi => {
      const tops = F[fi].types.filter(ti => T[ti].in === undefined && T[ti].f === fi);
      if (tops.length === 1 && T[tops[0]].more === undefined && !F[fi].types.some(ti => T[ti].f !== fi)) return typeNode(tops[0]);
      return { id: "f" + fi, label: fileName(fi), color: folderColor(di), href: "#/f/" + fi, note: firstLine(F[fi].about), kids: () => F[fi].types.map(ti => typeNode(ti, fi)) };
    }) });
  return { id: "root", label: "Shadow Strike", cls: "root", color: "#fff", kids: () => [
    { id: "plays", label: "How the game works", color: "var(--accent)", kids: () => DATA.mech.map((n, i) => topic(n, "plays." + i)) },
    { id: "code", label: "The code folders", color: "var(--gold)", kids: () => D.map(folderNode) },
    { id: "change", label: "How do I change\u2026?", color: "var(--good)", href: "#/change", note: "Recipes for changing the game", kids: () => HOW.groups.map(g => ({ id: "change." + g.id, label: g.title, color: "var(--good)", kids: () => HOW.recipes.filter(r => r.group === g.id).map(r => ({ id: "change." + r.id, label: r.title, color: "var(--good)", href: recipeHref(r.id), sym: "", note: r.want })) })) },
    { id: "events", label: "The loudspeaker", color: "var(--teal)", href: "#/events", note: "Every announcement in the game" }
  ] };
}

const NODE_H = 30, COL = 252, ROW = 36;
const nodeWidth = label => Math.max(70, Math.min(228, 8 + label.length * 7.3 + 40));

function layout(root) {
  const nodes = [], edges = [];
  let y = 0;
  const walk = (n, depth, parent) => {
    const open = mapState.open.has(n.id) && n.kids;
    const rec = { n, depth, parent, x: depth * COL, y: 0, open };
    nodes.push(rec);
    if (parent) edges.push([parent, rec]);
    if (open) {
      const kids = n.kids().map(k => walk(k, depth + 1, rec));
      rec.y = kids.length ? (kids[0].y + kids[kids.length - 1].y) / 2 : (y += ROW) - ROW;
    } else { rec.y = y; y += ROW; }
    return rec;
  };
  walk(root, 0, null);
  return { nodes, edges };
}

function pageMap() {
  const svg = s("svg", { role: "tree", "aria-label": "Mind map of the project. Click a branch to open it." });
  const view = s("g"), edgeLayer = s("g"), nodeLayer = s("g");
  view.append(edgeLayer, nodeLayer);
  svg.append(view);
  const canvas = h("div", { class: "canvas" }, svg);
  const elements = new Map(), shown = new Map();
  let anim = 0, current = null;
  let vt = mapState.view || { x: 24, y: 40, k: 1 };
  const applyView = () => { view.setAttribute("transform", `translate(${vt.x} ${vt.y}) scale(${vt.k})`); mapState.view = vt; };

  function build(rec) {
    const n = rec.n, w = nodeWidth(n.label);
    const label = n.label.length > 27 ? n.label.slice(0, 26) + "\u2026" : n.label;
    const g = s("g", { class: "mm-node" + (n.cls ? " " + n.cls : ""), tabindex: "0", role: "treeitem" });
    g.append(s("title", null, n.note || n.label), s("rect", { class: "box", x: 0, y: -NODE_H / 2, width: w, height: NODE_H, rx: 9 }),
      s("circle", { cx: 13, cy: 0, r: 4.5, fill: n.color }), s("text", { x: 24, y: 4.5 }, label));
    const sym = s("text", { class: "sym", x: w - 16, y: 4.5 });
    g.append(sym);
    if (n.done) g.append(s("circle", { cx: w - 4, cy: -NODE_H / 2 + 4, r: 4, fill: "var(--good)" }));
    if (n.href && n.kids) {
      const open = s("g", { class: "open", transform: `translate(${w + 12} 0)` }, s("circle", { r: 9 }), s("text", { x: -4.5, y: 4 }, "\u2197"), s("title", null, "Open its page"));
      open.addEventListener("click", ev => { ev.stopPropagation(); location.hash = n.href; });
      g.append(open);
    }
    const act = () => { if (n.kids) toggle(n.id); else if (n.href) location.hash = n.href; };
    g.addEventListener("click", act);
    g.addEventListener("keydown", ev => {
      if (ev.key === "Enter" || ev.key === " ") { ev.preventDefault(); act(); }
      else if (ev.key === "o" && n.href) location.hash = n.href;
    });
    return { g, sym, w };
  }

  /* The view that shows a branch and everything opened under it: moved as little as possible,
     zoomed out only if the branch is too big. The zoom buttons keep the bottom strip. */
  function frameBranch(nodes, id, from) {
    const root = nodes.find(r => r.n.id === id);
    if (!root) return from;
    const inside = nodes.filter(r => { for (let p = r; p; p = p.parent) if (p === root) return true; return false; });
    const box = svg.getBoundingClientRect();
    const x0 = root.x, x1 = Math.max(...inside.map(r => r.x + nodeWidth(r.n.label) + 30));
    const y0 = Math.min(...inside.map(r => r.y)) - NODE_H, y1 = Math.max(...inside.map(r => r.y)) + NODE_H;
    const room = { x0: 20, x1: box.width - 20, y0: 16, y1: box.height - 64 };
    const k = Math.max(Math.min(from.k, .8), Math.min(from.k, (room.x1 - room.x0) / (x1 - x0), (room.y1 - room.y0) / (y1 - y0)));
    const f = k / from.k, cx = box.width / 2, cy = box.height / 2;
    const at = { k, x: cx - (cx - from.x) * f, y: cy - (cy - from.y) * f };
    const slide = (start, a, b, lo, hi) => (b > hi ? start - (b - hi) : a < lo ? start + (lo - a) : start);
    at.x = slide(at.x, at.x + x0 * k, at.x + x1 * k, room.x0, room.x1);   // too wide: the new boxes win
    at.y = (y1 - y0) * k > room.y1 - room.y0
      ? (room.y0 + room.y1) / 2 - root.y * k                             // too tall: centre what was clicked
      : slide(at.y, at.y + y0 * k, at.y + y1 * k, room.y0, room.y1);
    return at;
  }

  function update(keepId) {
    const before = keepId && shown.get(keepId);
    const next = layout(mapTree());
    current = next;
    const targets = new Map(next.nodes.map(r => [r.n.id, r]));
    for (const rec of next.nodes) {
      let el = elements.get(rec.n.id);
      if (!el) {
        el = build(rec);
        elements.set(rec.n.id, el);
        nodeLayer.append(el.g);
        const from = rec.parent && shown.get(rec.parent.n.id);
        shown.set(rec.n.id, from ? { x: from.x, y: from.y } : { x: rec.x, y: rec.y });
      }
      el.sym.textContent = rec.n.kids ? (rec.open ? "\u2212" : "+") : "";
    }
    for (const [id, el] of elements) if (!targets.has(id)) { el.g.remove(); elements.delete(id); shown.delete(id); }
    let fromView = vt, toView = vt;
    if (before) {
      const after = targets.get(keepId);
      vt = { ...vt, y: vt.y + (before.y - after.y) * vt.k };
      applyView();
      fromView = vt;
      toView = mapState.open.has(keepId) ? frameBranch(next.nodes, keepId, vt) : vt;
    }
    const start = new Map([...shown].map(([id, p]) => [id, { ...p }]));
    const t0 = performance.now(), reduce = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    cancelAnimationFrame(anim);
    const frame = now => {
      const t = reduce ? 1 : Math.min(1, (now - t0) / 320), e = 1 - Math.pow(1 - t, 3);
      if (toView !== fromView) {
        vt = { k: fromView.k + (toView.k - fromView.k) * e, x: fromView.x + (toView.x - fromView.x) * e, y: fromView.y + (toView.y - fromView.y) * e };
        applyView();
      }
      for (const rec of next.nodes) {
        const a = start.get(rec.n.id), p = { x: a.x + (rec.x - a.x) * e, y: a.y + (rec.y - a.y) * e };
        shown.set(rec.n.id, p);
        elements.get(rec.n.id).g.setAttribute("transform", `translate(${p.x} ${p.y})`);
      }
      edgeLayer.replaceChildren(...next.edges.map(([a, b]) => {
        const p = shown.get(a.n.id), q = shown.get(b.n.id), x1 = p.x + elements.get(a.n.id).w + (a.n.href && a.n.kids ? 21 : 0), c = (q.x - x1) / 2;
        return s("path", { class: "mm-edge", d: `M${x1} ${p.y} C${x1 + c} ${p.y} ${q.x - c} ${q.y} ${q.x} ${q.y}` });
      }));
      if (t < 1) anim = requestAnimationFrame(frame);
    };
    anim = requestAnimationFrame(frame);
  }

  function toggle(id) {
    if (mapState.open.has(id)) mapState.open.delete(id); else mapState.open.add(id);
    update(id);
  }

  /* drag to move, wheel to zoom */
  let drag = null;
  svg.addEventListener("pointerdown", ev => { if (ev.target.closest(".mm-node")) return; drag = { x: ev.clientX - vt.x, y: ev.clientY - vt.y }; svg.setPointerCapture(ev.pointerId); });
  svg.addEventListener("pointermove", ev => { if (!drag) return; vt = { ...vt, x: ev.clientX - drag.x, y: ev.clientY - drag.y }; applyView(); });
  svg.addEventListener("pointerup", () => drag = null);
  svg.addEventListener("pointercancel", () => drag = null);
  const zoom = (factor, cx, cy) => {
    const k = Math.max(.3, Math.min(2.2, vt.k * factor)), f = k / vt.k;
    vt = { k, x: cx - (cx - vt.x) * f, y: cy - (cy - vt.y) * f };
    applyView();
  };
  svg.addEventListener("wheel", ev => { ev.preventDefault(); const r = svg.getBoundingClientRect(); zoom(Math.exp(-ev.deltaY * .0012), ev.clientX - r.left, ev.clientY - r.top); }, { passive: false });
  const middle = () => { const r = svg.getBoundingClientRect(); return [r.width / 2, r.height / 2]; };
  const fit = (smallest = .3) => {
    const r = svg.getBoundingClientRect();
    const maxY = Math.max(...current.nodes.map(n => n.y)), maxX = Math.max(...current.nodes.map(n => n.x)) + 240;
    const k = Math.max(smallest, Math.min(1.1, Math.min((r.width - 60) / maxX, (r.height - 100) / (maxY + ROW))));
    vt = { k, x: 24, y: Math.max(30, (r.height - 48 - maxY * k) / 2) };
    applyView();
  };
  canvas.append(h("div", { class: "zoom" },
    h("button", { class: "btn", onclick: () => zoom(1.2, ...middle()) }, "+"),
    h("button", { class: "btn", onclick: () => zoom(1 / 1.2, ...middle()) }, "\u2212"),
    h("button", { class: "btn", onclick: () => fit() }, "Fit"),
    h("button", { class: "btn", onclick: () => { mapState.open = new Set(["root", "plays", "code"]); vt = { x: 24, y: 40, k: 1 }; applyView(); update(); setTimeout(() => fit(), 360); } }, "Close all")));
  applyView();
  update();
  if (!mapState.fitted) { mapState.fitted = true; setTimeout(() => fit(window.innerWidth < 600 ? .62 : .3), 380); }

  return h("div", { class: "page wide" },
    h("h1", null, "Mind map"),
    h("p", { class: "muted small" }, "Click a branch to open or close it. \u2197 opens its page. Drag the background to move, scroll to zoom."),
    canvas);
}

/* ---------------------------------------------------------------- who uses whom */
function folderLinks() {
  const sum = new Map();
  T.forEach((t, ti) => {
    for (const [other, n] of t.deps) {
      const a = typeFolder(ti), b = typeFolder(other);
      if (a !== b) sum.set(a + ">" + b, (sum.get(a + ">" + b) || 0) + n);
    }
  });
  return [...sum].map(([k, n]) => { const [a, b] = k.split(">").map(Number); return { a, b, n }; }).sort((x, y) => y.n - x.n);
}

function pageWeb(focus) {
  if (focus !== undefined && D[focus]) return pageWebFolder(focus);
  const links = folderLinks();
  const W = 900, H = 640, cx = W / 2, cy = H / 2, R = 235;
  const pos = D.map((_, i) => { const a = -Math.PI / 2 + i * 2 * Math.PI / D.length; return { x: cx + R * Math.cos(a), y: cy + R * Math.sin(a) }; });
  const sizes = D.map((_, di) => 14 + Math.sqrt(membersOfFolder(di).length) * 1.05);
  const svg = s("svg", { viewBox: `0 0 ${W} ${H}`, role: "img", "aria-label": "Folders drawn in a circle with lines showing which uses which" });
  const max = links[0] ? links[0].n : 1;
  const edges = links.map(l => {
    const p = pos[l.a], q = pos[l.b];
    const mx = (p.x + q.x) / 2 * .55 + cx * .45, my = (p.y + q.y) / 2 * .55 + cy * .45;
    const nx = q.y - p.y, ny = p.x - q.x, len = Math.hypot(nx, ny) || 1;
    const path = s("path", { class: "web-edge", d: `M${p.x} ${p.y} Q${mx + nx / len * 16} ${my + ny / len * 16} ${q.x} ${q.y}`, "stroke-width": (1 + 7 * Math.sqrt(l.n / max)).toFixed(1) },
      s("title", null, `${D[l.a].k} uses ${D[l.b].k}: ${l.n} mentions`));
    svg.append(path);
    return { ...l, path };
  });
  const info = h("div", { class: "card", "aria-live": "polite" });
  const describe = di => {
    const out = links.filter(l => l.a === di), into = links.filter(l => l.b === di);
    info.replaceChildren(
      h("h3", null, dot(di), " ", D[di].title),
      h("p", { class: "muted small" }, inline(D[di].about)),
      h("p", null, h("b", null, "It uses: "), out.length ? out.map(l => `${D[l.b].k} (${l.n})`).join(", ") : "nothing else"),
      h("p", null, h("b", null, "Used by: "), into.length ? into.map(l => `${D[l.a].k} (${l.n})`).join(", ") : "nothing else"),
      h("a", { class: "btn", href: "#/web/" + di }, "Zoom into its classes"));
  };
  const nodes = D.map((d, di) => {
    const p = pos[di], r = sizes[di];
    const node = s("g", { class: "web-node", transform: `translate(${p.x} ${p.y})`, tabindex: "0", role: "button", "aria-label": d.k },
      s("circle", { r, fill: folderColor(di) }),
      s("text", { x: 0, y: p.y > cy ? r + 18 : -r - 9, "text-anchor": "middle" }, d.k),
      s("title", null, `${d.title} \u2014 click to zoom in`));
    const on = () => {
      for (const e of edges) e.path.setAttribute("class", "web-edge " + (e.a === di ? "out" : e.b === di ? "in" : "dim"));
      nodes.forEach((n, j) => n.classList.toggle("dim", j !== di && !links.some(l => (l.a === di && l.b === j) || (l.b === di && l.a === j))));
      describe(di);
    };
    node.addEventListener("mouseenter", on);
    node.addEventListener("focus", on);
    node.addEventListener("click", () => location.hash = "#/web/" + di);
    node.addEventListener("keydown", ev => { if (ev.key === "Enter") location.hash = "#/web/" + di; });
    return node;
  });
  svg.addEventListener("mouseleave", () => { for (const e of edges) e.path.setAttribute("class", "web-edge"); nodes.forEach(n => n.classList.remove("dim")); });
  svg.append(...nodes);
  describe(0);
  return h("div", { class: "page wide" },
    h("h1", null, "Who uses whom"),
    h("p", { class: "muted" }, "Each circle is a folder (bigger = more methods). Thicker lines mean one folder mentions the other more often. Point at a circle to light up its lines; click to look inside."),
    h("div", { class: "legend" }, h("span", null, h("i", { style: { background: "var(--accent)" } }), "it uses"), h("span", null, h("i", { style: { background: "var(--teal)" } }), "used by it")),
    h("div", { class: "tour-shell" }, h("div", { class: "stage" }, svg), info),
    section("The same, as a table", h("div", { class: "card table-wrap" }, h("table", { class: "data" },
      h("thead", null, h("tr", null, h("th", null, "This folder"), h("th", null, "uses this one"), h("th", null, "Mentions"))),
      h("tbody", null, links.map(l => h("tr", null, h("td", null, dot(l.a), " ", D[l.a].k), h("td", null, dot(l.b), " ", D[l.b].k), h("td", null, l.n))))))));
}

function pageWebFolder(di) {
  const own = [...new Set(D[di].files.flatMap(fi => F[fi].types))].filter(ti => T[ti].in === undefined);
  const ownSet = new Set(own);
  const users = new Map(), used = new Map();
  T.forEach((t, ti) => {
    for (const [other, n] of t.deps) {
      if (ownSet.has(other) && typeFolder(ti) !== di) { const f = typeFolder(ti); if (!users.has(f)) users.set(f, new Map()); users.get(f).set(other, (users.get(f).get(other) || 0) + n); }
      if (ownSet.has(ti) && typeFolder(other) !== di) { const f = typeFolder(other); if (!used.has(f)) used.set(f, new Map()); used.get(f).set(ti, (used.get(f).get(ti) || 0) + n); }
    }
  });
  const rowH = 30, H = Math.max(own.length * rowH, users.size * 56, used.size * 56) + 60, W = 960, BW = 250, FW = 150;
  const svg = s("svg", { viewBox: `0 0 ${W} ${H}`, role: "img", "aria-label": `Classes in ${D[di].k} and which folders use them` });
  const y = new Map(own.map((ti, i) => [ti, 40 + i * rowH + (H - 60 - own.length * rowH) / 2]));
  const edges = [];
  const sideNodes = (map, left) => {
    const list = [...map.keys()].sort((a, b) => a - b);
    list.forEach((f, i) => {
      const fy = 40 + (H - 60) * (i + .5) / list.length;
      const x = left ? 0 : W - FW;
      for (const [ti] of map.get(f)) {
        const from = left ? [FW, fy] : [(W + BW) / 2, y.get(ti) + 11];
        const to = left ? [(W - BW) / 2, y.get(ti) + 11] : [W - FW, fy];
        const c = (to[0] - from[0]) / 2;
        const path = s("path", { class: "web-edge", "stroke-width": 1.3, d: `M${from[0]} ${from[1]} C${from[0] + c} ${from[1]} ${to[0] - c} ${to[1]} ${to[0]} ${to[1]}` });
        svg.append(path);
        edges.push({ path, ti, left, f });
      }
      const node = s("g", { class: "web-node", transform: `translate(${x} ${fy - 16})`, tabindex: "0" },
        s("rect", { width: FW, height: 32, rx: 9, fill: "var(--raised)", stroke: folderColor(f), "stroke-width": 2 }),
        s("circle", { cx: 16, cy: 16, r: 6, fill: folderColor(f) }), s("text", { x: 30, y: 21 }, D[f].k));
      node.addEventListener("click", () => location.hash = "#/web/" + f);
      node.addEventListener("mouseenter", () => highlight(e => e.f === f && e.left === left));
      node.addEventListener("mouseleave", () => highlight());
      svg.append(node);
    });
  };
  const nodes = new Map();
  const highlight = test => {
    for (const e of edges) e.path.setAttribute("class", "web-edge " + (!test ? "" : test(e) ? (e.left ? "in" : "out") : "dim"));
  };
  sideNodes(users, true);
  sideNodes(used, false);
  for (const ti of own) {
    const node = s("g", { class: "web-node", transform: `translate(${(W - BW) / 2} ${y.get(ti)})`, tabindex: "0" },
      s("rect", { width: BW, height: 23, rx: 6, fill: "var(--surface)", stroke: folderColor(di) }), s("text", { x: 10, y: 16, style: { "font-weight": "500", "font-size": "12px" } }, T[ti].n),
      s("title", null, firstLine(T[ti].about)));
    node.addEventListener("click", () => location.hash = typeHref(ti));
    node.addEventListener("keydown", ev => { if (ev.key === "Enter") location.hash = typeHref(ti); });
    node.addEventListener("mouseenter", () => highlight(e => e.ti === ti));
    node.addEventListener("mouseleave", () => highlight());
    nodes.set(ti, node);
    svg.append(node);
  }
  svg.append(s("text", { x: FW / 2, y: 18, "text-anchor": "middle", style: { fill: "var(--muted)", "font-size": "12px" } }, "Folders that use it"),
    s("text", { x: W / 2, y: 18, "text-anchor": "middle", style: { fill: "var(--muted)", "font-size": "12px" } }, D[di].k + " classes"),
    s("text", { x: W - FW / 2, y: 18, "text-anchor": "middle", style: { fill: "var(--muted)", "font-size": "12px" } }, "Folders it uses"));
  return h("div", { class: "page wide" },
    crumbs(link("#/web", "Who uses whom"), h("span", null, D[di].k)),
    h("h1", null, dot(di), " Inside ", D[di].k),
    h("p", { class: "muted" }, "Point at a class to see which folders it connects to. Click a class to open it, or a folder to look inside that one."),
    h("div", { class: "stage" }, svg));
}
