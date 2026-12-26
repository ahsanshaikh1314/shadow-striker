/* Pages: home, folder, file, class, method, glossary, events, tour list, progress. */

const ICONS = { play: "\u25B6\uFE0F", speaker: "\uD83D\uDCE3", move: "\uD83D\uDD79\uFE0F", eye: "\uD83D\uDC41\uFE0F", cloud: "\u2601\uFE0F", sword: "\uD83D\uDDE1\uFE0F", heart: "\u2764\uFE0F", tree: "\uD83C\uDF33", dash: "\uD83D\uDCA8", bell: "\uD83D\uDD14", star: "\u2B50", rooms: "\uD83E\uDDF1", bolt: "\u26A1", cards: "\uD83C\uDCCF", puzzle: "\uD83E\uDDE9", crown: "\uD83D\uDC51", save: "\uD83D\uDCBE", screen: "\uD83D\uDCF1", school: "\uD83C\uDF93", map: "\uD83D\uDDFA\uFE0F", hammer: "\uD83D\uDD28", grid: "\uD83D\uDCD0", mask: "\uD83C\uDFAD" };

const crumbs = (...parts) => h("div", { class: "crumbs" }, parts.flatMap((p, i) => i ? ["\u203A", p] : [p]));
const link = (href, ...kids) => h("a", { href }, ...kids);
const badge = (text, cls, title) => h("span", { class: "badge " + (cls || ""), title }, text);
const meter = (share, color) => h("div", { class: "meter" }, h("i", { style: { width: Math.round(share * 100) + "%", "--c": color || "var(--good)" } }));
const section = (title, ...kids) => [h("h2", null, title), ...kids];
const typesIn = fi => F[fi].types;
const membersOfFolder = di => D[di].files.flatMap(fi => F[fi].types.flatMap(ti => T[ti].members.filter(mi => M[mi].f === fi)));

/* ---------------------------------------------------------------- home */
function stealthScene() {
  const g = (attrs, ...k) => s("g", attrs, ...k);
  const svg = s("svg", { viewBox: "0 0 420 300", class: "scene", role: "img", "aria-label": "Animation: a ninja sneaks up behind a guard" });
  for (let x = 20; x < 420; x += 40) svg.append(s("line", { x1: x, y1: 0, x2: x, y2: 300, stroke: "#ffffff", "stroke-opacity": .04 }));
  for (let y = 20; y < 300; y += 40) svg.append(s("line", { x1: 0, y1: y, x2: 420, y2: y, stroke: "#ffffff", "stroke-opacity": .04 }));
  svg.append(s("rect", { x: 70, y: 40, width: 46, height: 90, rx: 6, fill: "#3a3140" }), s("rect", { x: 300, y: 205, width: 80, height: 40, rx: 6, fill: "#3a3140" }));
  // steam vent
  svg.append(s("circle", { cx: 112, cy: 232, r: 30, fill: "none", stroke: "#35c2b1", "stroke-width": 2, "stroke-dasharray": "5 5" }));
  for (let i = 0; i < 4; i++) {
    const puff = s("circle", { cx: 100 + i * 8, cy: 236, r: 9, fill: "#bfeee8", opacity: 0 });
    puff.append(s("animate", { attributeName: "cy", values: "238;196", dur: "2.4s", begin: `${i * .6}s`, repeatCount: "indefinite" }),
      s("animate", { attributeName: "opacity", values: "0;.28;0", dur: "2.4s", begin: `${i * .6}s`, repeatCount: "indefinite" }));
    svg.append(puff);
  }
  // guard: cone sweeps, figure falls when struck
  const guard = g({ transform: "translate(262 140)" });
  const cone = s("path", { d: "M0 0 L140 -62 A153 153 0 0 1 140 62 Z", fill: "#ff5a4f", opacity: .17 });
  cone.append(s("animateTransform", { attributeName: "transform", type: "rotate", values: "-28;24;-28;-6;-6;-28", keyTimes: "0;.28;.52;.66;.86;1", dur: "9s", repeatCount: "indefinite" }),
    s("animate", { attributeName: "opacity", values: ".17;.17;0;0;.17", keyTimes: "0;.68;.7;.96;1", dur: "9s", repeatCount: "indefinite" }));
  const body = g({},
    s("circle", { r: 16, fill: "#b9483f" }), s("path", { d: "M9 -7 L25 0 L9 7 Z", fill: "#ffd6c9" }));
  body.append(s("animate", { attributeName: "opacity", values: "1;1;.15;.15;1", keyTimes: "0;.68;.74;.95;1", dur: "9s", repeatCount: "indefinite" }));
  const ring = s("circle", { r: 24, fill: "none", stroke: "#ff3b3b", "stroke-width": 3, opacity: 0 });
  ring.append(s("animate", { attributeName: "opacity", values: "0;0;1;0;0", keyTimes: "0;.6;.66;.72;1", dur: "9s", repeatCount: "indefinite" }));
  guard.append(cone, ring, body);
  svg.append(guard);
  // ninja: hides in the steam, creeps behind, strikes
  const ninja = g({}, s("circle", { r: 13, fill: "#1f9d8f", stroke: "#baf3ea", "stroke-width": 2 }), s("rect", { x: -13, y: -4, width: 26, height: 7, fill: "#0d2b29" }), s("circle", { cx: 4, cy: -.5, r: 2, fill: "#baf3ea" }));
  ninja.append(s("animateMotion", { dur: "9s", repeatCount: "indefinite", keyPoints: "0;0;.34;.34;.86;1;0", keyTimes: "0;.1;.3;.44;.66;.92;1", calcMode: "linear",
    path: "M40 270 L112 232 C150 215 170 165 236 142 C290 190 360 260 380 280" }));
  ninja.append(s("animate", { attributeName: "opacity", values: "1;1;.4;.4;1;1", keyTimes: "0;.29;.31;.43;.45;1", dur: "9s", repeatCount: "indefinite" }));
  svg.append(ninja);
  const slash = s("path", { d: "M232 118 Q290 132 262 176", fill: "none", stroke: "#9ff7ea", "stroke-width": 6, "stroke-linecap": "round", opacity: 0 });
  slash.append(s("animate", { attributeName: "opacity", values: "0;0;1;0;0", keyTimes: "0;.655;.685;.73;1", dur: "9s", repeatCount: "indefinite" }));
  svg.append(slash);
  return svg;
}

function countUp(el, to) {
  if (window.matchMedia("(prefers-reduced-motion: reduce)").matches) { el.textContent = to.toLocaleString(); return; }
  const start = performance.now();
  const step = now => {
    const t = Math.min(1, (now - start) / 900);
    el.textContent = Math.round(to * (1 - Math.pow(1 - t, 3))).toLocaleString();
    if (t < 1) requestAnimationFrame(step);
  };
  requestAnimationFrame(step);
}

function pageHome() {
  const stat = (n, label) => { const b = h("b", null, "0"); countUp(b, n); return h("div", { class: "stat" }, b, h("span", null, label)); };
  const next = TOURS.find(t => !toursDone.has(t.id)) || TOURS[0];
  const intro = h("div", null,
    h("h1", null, "Shadow Strike, ", h("em", null, "explained")),
    h("div", { class: "plain" }, DATA.home.map(line => h("p", null, inline(line)))),
    h("div", { class: "chips" },
      h("a", { class: "btn primary", href: "#/tour/" + next.id }, toursDone.size ? "Continue: " + next.title : "Start the first tour"),
      h("a", { class: "btn", href: "#/map" }, "Open the mind map")));
  const paths = [
    ["#/tours", "\uD83E\uDDED", "Follow a guided tour", `${TOURS.length} animated walk-throughs with quizzes: moving, sneaking, cards, bosses and more.`],
    ["#/change", "\uD83D\uDD27", "How do I change\u2026?", `${HOW.recipes.length} step-by-step recipes (speed, damage, the storm\u2026) and every number you can tune.`],
    ["#/map", "\uD83C\uDF33", "Explore the mind map", "A tree you open branch by branch: game mechanisms on one side, code folders on the other."],
    ["#/web", "\uD83D\uDD78\uFE0F", "See who uses whom", "How the folders and classes connect to each other."],
    ["#/events", "\uD83D\uDCE3", "The loudspeaker", "Every announcement: who shouts it and who is listening."],
    ["#/t/" + typeByName.get("GameManager"), "\uD83D\uDD0D", "Read a class", "Start with GameManager, the referee, and use \u2018Walk me through\u2019."],
    ["#/glossary", "\uD83D\uDCD6", "Words you might not know", `${DATA.glossary.length} short definitions of C# and Unity words.`]
  ];
  const progress = D.map((d, di) => {
    const list = membersOfFolder(di), n = readCount(list);
    return h("div", { class: "pline" }, h("a", { href: "#/d/" + di }, dot(di), " ", d.k), meter(list.length ? n / list.length : 0, folderColor(di)), h("span", { class: "muted small" }, `${n} / ${list.length}`));
  });
  return h("div", { class: "page" },
    h("section", { class: "hero" }, intro, stealthScene()),
    h("div", { class: "stats" }, stat(DATA.stats.files, "code files"), stat(DATA.stats.types, "classes and types"), stat(DATA.stats.members, "methods explained"), stat(DATA.stats.events, "announcements"), stat(TOURS.length, "guided tours")),
    section("Pick a way in", h("div", { class: "grid" }, paths.map(([href, icon, title, text]) => h("a", { class: "card", href }, h("div", { class: "tour-icon" }, icon), h("h3", null, title), h("p", { class: "muted small" }, text))))),
    section("The folders", h("div", { class: "grid" }, D.map((d, di) => h("a", { class: "card stripe", href: "#/d/" + di, style: { "--c": folderColor(di) } }, h("h3", null, d.title), h("p", { class: "muted small" }, inline(d.about)), h("p", { class: "small" }, `${d.files.length} files \u00B7 ${membersOfFolder(di).length} methods`))))),
    section("Your progress", h("div", { class: "card" }, progress, h("p", { class: "muted small" }, "Press \u2018Mark as got it\u2019 on a method to fill these. Saved on this computer only."))),
    h("p", { class: "muted small" }, `Made from the code on ${DATA.built}. If the code changes, run python docs/code-tour/build.py to refresh this page.`));
}

/* ---------------------------------------------------------------- folder and file */
function pageFolder(di) {
  const d = D[di];
  return h("div", { class: "page" },
    crumbs(link("#/", "Home"), h("span", null, d.k)),
    h("h1", null, dot(di), " ", d.title),
    h("div", { class: "plain" }, h("p", null, inline(d.about))),
    h("div", { class: "grid" }, d.files.map(fi => {
      const file = F[fi];
      return h("div", { class: "card stripe", style: { "--c": folderColor(di) } },
        h("h3", null, link("#/f/" + fi, fileName(fi))),
        h("p", { class: "muted small" }, inline(file.about)),
        h("div", { class: "chips" }, typesIn(fi).filter(ti => T[ti].in === undefined).map(ti => typeChip(ti))));
    })));
}

function pageFile(fi) {
  const file = F[fi];
  return h("div", { class: "page" },
    crumbs(link("#/", "Home"), link("#/d/" + file.f, D[file.f].k), h("span", null, fileName(fi))),
    h("h1", null, fileName(fi)),
    h("p", { class: "muted small" }, `Assets/_Game/Scripts/${file.p} \u00B7 ${file.lines} lines`),
    h("div", { class: "plain" }, h("p", null, inline(file.about))),
    h("div", { class: "grid" }, typesIn(fi).map(ti => {
      const t = T[ti];
      const mine = t.members.filter(mi => M[mi].f === fi);
      return h("a", { class: "card", href: typeHref(ti) }, h("h3", null, kindTag(t.k), " ", t.n), h("p", { class: "muted small" }, firstSentence(t.about)), h("p", { class: "small" }, `${mine.length} methods \u00B7 line ${t.f === fi ? t.l : 1}`));
    })));
}

/* ---------------------------------------------------------------- class page */
function friendsDiagram(ti) {
  const t = T[ti];
  const top = list => (list || []).slice().sort((a, b) => b[1] - a[1]);
  const usedBy = top(t.usedBy), uses = top(t.deps);
  if (!usedBy.length && !uses.length) return h("p", { class: "muted" }, "It does not talk to the other classes much.");
  const MAX = 8, rows = Math.max(Math.min(usedBy.length, MAX), Math.min(uses.length, MAX), 1);
  const rowH = 34, W = 820, H = rows * rowH + 44, BW = 230;
  const svg = s("svg", { viewBox: `0 0 ${W} ${H}`, role: "img", "aria-label": `Classes that use ${t.n}, and classes it uses` });
  const mid = H / 2 + 8;
  const box = (x, y, w, label, target, hub) => {
    const node = s("g", { class: "node" + (hub ? " hub" : ""), transform: `translate(${x} ${y})`, tabindex: hub ? null : "0" },
      s("rect", { width: w, height: 26, rx: 7 }), s("text", { x: 9, y: 17 }, label.length > 32 ? label.slice(0, 31) + "\u2026" : label));
    if (!hub) {
      node.prepend(s("title", null, firstLine(T[target].about)));
      node.addEventListener("click", () => location.hash = typeHref(target));
      node.addEventListener("keydown", e => { if (e.key === "Enter") location.hash = typeHref(target); });
      node.append(s("circle", { cx: w - 12, cy: 13, r: 4, fill: folderColor(typeFolder(target)) }));
    }
    return node;
  };
  svg.append(s("text", { x: BW / 2, y: 14, "text-anchor": "middle", style: { fill: "var(--muted)" } }, `Used by (${usedBy.length})`),
    s("text", { x: W - BW / 2, y: 14, "text-anchor": "middle", style: { fill: "var(--muted)" } }, `Uses (${uses.length})`));
  const hubX = (W - 190) / 2;
  const column = (list, left) => list.slice(0, MAX).forEach(([other], i) => {
    const y = 24 + i * rowH + (rows - Math.min(list.length, MAX)) * rowH / 2;
    const x = left ? 0 : W - BW;
    const from = left ? [BW, y + 13] : [hubX + 190, mid - 1];
    const to = left ? [hubX, mid - 1] : [W - BW, y + 13];
    const c = (to[0] - from[0]) / 2;
    svg.append(s("path", { class: "edge", d: `M${from[0]} ${from[1]} C${from[0] + c} ${from[1]} ${to[0] - c} ${to[1]} ${to[0]} ${to[1]}` }));
    svg.append(box(x, y, BW, T[other].n, other));
  });
  column(usedBy, true);
  column(uses, false);
  svg.append(box(hubX, mid - 14, 190, t.n, ti, true));
  const more = [];
  if (usedBy.length > MAX) more.push(h("p", { class: "small" }, "Also used by: ", h("span", { class: "chips" }, usedBy.slice(MAX).map(([o]) => typeChip(o)))));
  if (uses.length > MAX) more.push(h("p", { class: "small" }, "Also uses: ", h("span", { class: "chips" }, uses.slice(MAX).map(([o]) => typeChip(o)))));
  // on a phone the picture would be unreadable, so the same two lists are shown as buttons
  const lists = (title, list) => (list.length ? [h("h4", null, `${title} (${list.length})`), h("div", { class: "chips" }, list.map(([o]) => typeChip(o)))] : null);
  return h("div", { class: "card friends" },
    h("div", { class: "wide-only" }, svg, more, h("p", { class: "muted small" }, "Lines move from the class that uses toward the class being used.")),
    h("div", { class: "narrow-only" }, lists("Used by", usedBy), lists("Uses", uses)));
}

function familyBlock(ti) {
  const t = T[ti];
  const chain = [];
  for (let i = t.baseT; i !== undefined; i = T[i].baseT) chain.unshift(i);
  const rows = [];
  const parts = [];
  if (chain.length) parts.push(...chain.flatMap(i => [typeChip(i), h("span", { class: "arrow-r" }, "\u2192")]));
  else if (t.base && t.base !== "object") parts.push(h("span", { class: "chip mono" }, t.base), h("span", { class: "arrow-r" }, "\u2192"));
  if (parts.length) rows.push(h("div", { class: "family" }, "Grows from:", parts, h("b", null, t.n)));
  if (t.subs && t.subs.length) rows.push(h("div", { class: "family" }, "Children:", t.subs.map(i => typeChip(i))));
  if (t.ifaces.length) rows.push(h("div", { class: "family" }, "Keeps the promises:", t.ifaces.map(n => typeByName.has(n) ? typeChip(typeByName.get(n)) : h("span", { class: "chip mono" }, n))));
  if (t.impls && t.impls.length) rows.push(h("div", { class: "family" }, "Kept by:", t.impls.map(i => typeChip(i))));
  if (t.in !== undefined) rows.push(h("div", { class: "family" }, "Lives inside:", typeChip(t.in)));
  return rows.length ? rows : null;
}

function fieldsBlock(t) {
  const rows = t.fields.filter(f => f[2] !== "enum");
  if (t.k === "enum") return h("div", { class: "chips" }, t.fields.map(f => h("span", { class: "chip mono", title: f[5] }, f[0])));
  if (!rows.length) return null;
  const table = h("table", { class: "data" },
    h("thead", null, h("tr", null, h("th", null, "Name"), h("th", null, "Kind of thing"), h("th", null, "What it remembers"))),
    h("tbody", null, rows.map(f => h("tr", null,
      h("td", null, h("code", null, f[0])),
      h("td", null, h("span", { class: "muted small" }, (f[2] === "field" ? "" : f[2] + " ") + f[1])),
      h("td", null, f[3] ? inline(f[3]) : f[5] ? h("span", { class: "muted" }, f[5]) : h("span", { class: "muted small" }, f[6] ? "starts as " + f[6] : ""))))));
  const wrap = h("div", { class: "card table-wrap" }, table);
  if (rows.length <= 10) return wrap;
  return h("details", null, h("summary", null, `Show all ${rows.length} things it remembers`), wrap);
}

function methodCard(mi) {
  const m = M[mi];
  const body = h("div", { class: "mbody" });
  const tick = h("span", { class: "got" }, isRead(mi) ? "\u2713" : "");
  const head = h("button", { class: "mhead", "aria-expanded": "false" }, h("span", { class: "mname" }, memberTitle(mi)), h("span", { class: "mline" }, firstSentence(m.note)), tick);
  const card = h("div", { class: "mcard", "data-name": (m.n + " " + m.note).toLowerCase() }, head, body);
  head.addEventListener("click", () => {
    const open = card.classList.toggle("open");
    head.setAttribute("aria-expanded", String(open));
    if (open && !body.childNodes.length) {
      append(body, [...methodBody(mi, { compact: true }), h("div", { class: "pager" }, gotButton(mi), h("a", { class: "btn", href: memberHref(mi) }, "Open on its own page"))]);
      decorate(body);
    }
    if (!open) tick.textContent = isRead(mi) ? "\u2713" : "";
  });
  return card;
}

function pageType(ti) {
  const t = T[ti];
  const fi = t.f, di = F[fi].f;
  const methods = t.members;
  const badges = [t.mods && badge(t.mods), t.mono && badge("Unity script", "", "Attached to a thing in the game; Unity calls its special methods"),
    t.so && badge("data file", "", "Saved as a file that many things can share")];
  const filter = h("input", { class: "filter", type: "search", placeholder: "Filter these methods\u2026", "aria-label": "Filter methods" });
  const list = h("div", { class: "mlist" }, methods.map(methodCard));
  filter.addEventListener("input", () => {
    const q = filter.value.trim().toLowerCase();
    for (const card of list.children) card.classList.toggle("hidden", q && !card.dataset.name.includes(q));
  });
  const events = t.events.length ? section("Announcements it can make", h("div", { class: "chips" }, t.events.map(e => h("a", { class: "chip mono", href: "#/events/" + e }, E[e].n)))) : null;
  const n = readCount(methods);
  return h("div", { class: "page" },
    crumbs(link("#/", "Home"), link("#/d/" + di, D[di].k), link("#/f/" + fi, fileName(fi)), h("span", null, t.n)),
    h("div", { class: "head-row" }, h("h1", null, t.n), h("span", null, badge(t.k), badges)),
    h("p", { class: "muted small" }, `In ${F[fi].p}, line ${t.l}${t.more ? " (also continued in " + t.more.map(x => F[x].p).join(", ") + ")" : ""}`),
    t.analogy && h("div", { class: "analogy" }, h("b", null, "Picture it: "), inline(t.analogy.replace(/^Think of it like /, ""))),
    h("div", { class: "plain" }, rich(t.about)),
    t.doc && h("details", null, h("summary", { class: "muted small" }, "What the programmer wrote above it"), h("p", { class: "muted" }, t.doc)),
    familyBlock(ti) && section("Family", h("div", { class: "card" }, familyBlock(ti))),
    section("Who it works with", friendsDiagram(ti)),
    fieldsBlock(t) && section(t.k === "enum" ? "The choices" : "What it remembers", fieldsBlock(t)),
    events,
    methods.length ? section(`What it can do (${methods.length})`,
      h("div", { class: "chips" },
        h("a", { class: "btn primary", href: `#/t/${ti}/walk/0` }, "\u25B6 Walk me through them one at a time"),
        h("span", { class: "muted small" }, `${n} of ${methods.length} understood`)),
      h("p", null, filter), list) : null);
}

function pageWalk(ti, k) {
  const t = T[ti], methods = t.members;
  k = Math.max(0, Math.min(methods.length - 1, k));
  const mi = methods[k];
  const go = n => location.hash = `#/t/${ti}/walk/${n}`;
  const nav = () => h("div", { class: "pager" },
    h("button", { class: "btn", disabled: k === 0, onclick: () => go(k - 1) }, "\u2190 Back"),
    h("button", { class: "btn primary", onclick: () => { setRead(mi, true); markTree(); if (k < methods.length - 1) go(k + 1); else location.hash = typeHref(ti); } }, k < methods.length - 1 ? "Got it, next \u2192" : "Got it, finish \u2713"),
    h("button", { class: "btn", disabled: k === methods.length - 1, onclick: () => go(k + 1) }, "Skip \u2192"));
  return h("div", { class: "page", "data-walk": `${ti}:${k}:${methods.length}` },
    crumbs(link("#/", "Home"), link(typeHref(ti), t.n), h("span", null, "Walk-through")),
    h("p", { class: "step-n" }, `${t.n} \u00B7 method ${k + 1} of ${methods.length}`), meter((k + 1) / methods.length, folderColor(F[t.f].f)),
    h("h1", { style: { "margin-top": ".8rem" } }, memberTitle(mi)),
    nav(),
    methodBody(mi, { compact: false, open: true }),
    nav(),
    h("p", { class: "muted small" }, "Tip: use \u2190 and \u2192 on the keyboard."));
}

/* ---------------------------------------------------------------- method */
const UNITY = {
  Awake: "Unity calls it once, when the object is first created.", Start: "Unity calls it once, just before the first frame.",
  Update: "Unity calls it on **every frame** (about 30 times a second).", FixedUpdate: "Unity calls it at a steady **physics beat**.",
  LateUpdate: "Unity calls it every frame, **after** all the Updates.", OnEnable: "Unity calls it whenever the object is switched **on**.",
  OnDisable: "Unity calls it whenever the object is switched **off**.", OnDestroy: "Unity calls it when the object is destroyed.",
  OnTriggerEnter: "Unity calls it when something **enters** its trigger area.", OnTriggerExit: "Unity calls it when something **leaves** its trigger area.",
  OnApplicationPause: "Unity calls it when the app goes to the background or comes back.", OnApplicationFocus: "Unity calls it when the app gains or loses focus.",
  OnApplicationQuit: "Unity calls it when the app is closing.", OnPointerDown: "Unity calls it when a finger or mouse **presses** on this screen item.",
  OnPointerUp: "Unity calls it when the finger or mouse **lifts**.", OnPointerClick: "Unity calls it on a tap or click.", OnDrag: "Unity calls it while a finger **drags**."
};
const TYPE_WORDS = { int: "a whole number", float: "a decimal number", bool: "yes or no (true / false)", string: "some text", void: "nothing", Vector3: "a position or direction (x, y, z)", Vector2: "a 2D direction (x, y)", Quaternion: "a rotation", Color: "a colour", Color32: "a colour", GameObject: "a thing in the game", Transform: "a place in the world (position, rotation, size)", Material: "a material (a look)", Mesh: "a 3D shape", Texture2D: "a picture", Sprite: "a UI picture", AudioClip: "a sound", IEnumerator: "a coroutine (can pause and continue)", object: "any object" };

function typeWords(type) {
  type = type.trim();
  if (TYPE_WORDS[type]) return TYPE_WORDS[type];
  let m;
  if ((m = type.match(/^(?:List|IReadOnlyList|IList|HashSet|Queue|Stack|IEnumerable)<(.+)>$/))) return ["a list of ", nameType(m[1])];
  if ((m = type.match(/^(.+)\[\]$/))) return ["a row of ", nameType(m[1])];
  if (type.match(/^(IReadOnly)?Dictionary</)) return "a lookup table";
  if (type.match(/^(System\.)?(Action|Func|Predicate)/)) return "a piece of code to run later";
  if (type.endsWith("?")) return [typeWords(type.slice(0, -1)), " (or nothing)"];
  if (type.startsWith("(")) return "a little bundle of values";
  return ["a ", nameType(type)];
}
function nameType(name) {
  const clean = name.trim();
  return typeByName.has(clean) ? h("a", { class: "ref", href: typeHref(typeByName.get(clean)) }, clean) : h("code", null, clean);
}
function splitTop(text) {
  const out = [];
  let depth = 0, last = 0;
  for (let i = 0; i < text.length; i++) {
    const c = text[i];
    if ("<([{".includes(c)) depth++;
    else if (">)]}".includes(c)) depth--;
    else if (c === "," && depth === 0) { out.push(text.slice(last, i)); last = i + 1; }
  }
  out.push(text.slice(last));
  return out.map(x => x.trim()).filter(Boolean);
}
const MODIFIERS = ["public", "private", "protected", "internal", "static", "virtual", "override", "abstract", "sealed", "async", "readonly", "new", "extern", "unsafe", "partial"];

function decodeSignature(mi) {
  const m = M[mi], sig = m.sig, name = m.k === "constructor" ? T[m.t].n.split(".").pop() : m.n;
  let head = sig, params = null;
  if (m.k !== "property") {
    const re = new RegExp("(^|[\\s.])" + escapeRe(name) + "\\s*(<[^()]*>)?\\s*\\(", "g");
    let found = null, x;
    while ((x = re.exec(sig))) found = x;
    if (found) {
      head = sig.slice(0, found.index + found[1].length);
      const open = found.index + found[0].length - 1;
      let depth = 0, end = open;
      for (; end < sig.length; end++) { if (sig[end] === "(") depth++; else if (sig[end] === ")" && --depth === 0) break; }
      params = splitTop(sig.slice(open + 1, end));
    }
  } else head = sig.slice(0, sig.lastIndexOf(" ") + 1);
  const words = head.trim().split(/\s+/).filter(Boolean);
  const mods = [];
  while (words.length && MODIFIERS.includes(words[0])) mods.push(words.shift());
  const type = words.join(" ");
  const items = mods.map(w => [h("code", null, w), ": ", KEYWORD_HELP[w] || ""]);
  if (m.k === "constructor") items.push(["It is a ", h("strong", null, "setup method"), " (constructor): it runs when a new one is made."]);
  else if (m.k === "property") items.push(["It is a ", h("strong", null, "property"), ": read it like a value. It gives ", typeWords(type), "."]);
  else if (type === "void") items.push([h("code", null, "void"), ": it does a job and hands nothing back."]);
  else if (type === "IEnumerator") items.push([h("code", null, "IEnumerator"), ": it is a coroutine, so it can pause and carry on later."]);
  else if (type) items.push(["Hands back ", typeWords(type), "."]);
  if (params && params.length) {
    items.push(["It needs ", params.length === 1 ? "one thing" : params.length + " things", " handed to it:"]);
    for (const p of params) {
      const def = p.split("=");
      const parts = def[0].trim().split(/\s+/);
      const mode = ["this", "ref", "out", "in", "params"].includes(parts[0]) ? parts.shift() : null;
      const pname = parts.pop(), ptype = parts.join(" ");
      items.push({ sub: [h("code", null, pname), ": ", typeWords(ptype), mode === "out" ? " (filled in for you)" : mode === "ref" ? " (changes stick)" : "", def[1] ? [" (default ", h("code", null, def[1].trim()), ")"] : ""] });
    }
  } else if (params) items.push(["It needs nothing handed to it."]);
  const ul = h("ul");
  let sub = null;
  for (const it of items) {
    if (it.sub) { if (!sub) ul.lastChild.append(sub = h("ul")); sub.append(h("li", null, it.sub)); }
    else ul.append(h("li", null, it));
  }
  return ul;
}

const chipsOf = (list, max = 12) => {
  const shown = list.slice(0, max).map(i => memberChip(i, true));
  if (list.length > max) {
    const rest = h("button", { class: "chip" }, `+${list.length - max} more`);
    rest.addEventListener("click", () => rest.replaceWith(...list.slice(max).map(i => memberChip(i, true))));
    shown.push(rest);
  }
  return h("div", { class: "chips" }, shown);
};

function whenItRuns(mi) {
  const m = M[mi], t = T[m.t];
  const out = [];
  if (m.menu) out.push(h("p", null, "You run it from Unity's menu: ", h("code", null, m.menu), "."));
  if (m.unity) out.push(h("p", null, inline(UNITY[m.n] || "Unity runs it **by itself** as the game or the editor starts up.")));
  if (m.k === "constructor" && m.st) out.push(h("p", null, "It runs by itself the first time the class is used."));
  if (m.hears && m.hears.length) out.push(h("div", null, h("p", null, "It runs when this is announced:"), h("div", { class: "chips" }, m.hears.map(e => h("a", { class: "chip mono", href: "#/events/" + e }, E[e].n)))));
  if (m.by) out.push(h("p", null, m.k === "constructor" ? "Objects are made by:" : "It is called by:"), chipsOf(m.by));
  if (m.refBy) out.push(h("p", null, "It is handed over to be run later (a callback) by:"), chipsOf(m.refBy));
  if (m.readBy) out.push(h("p", null, "Its value is read by:"), chipsOf(m.readBy));
  const inherited = [];
  if (m.ov !== undefined) inherited.push(m.ov);
  if (m.impl) inherited.push(...m.impl);
  if (inherited.length) out.push(h("p", null, "It fills in ", inherited.map(i => memberChip(i, true)), ", so code that calls that one may really be running this."));
  if (m.ovBy) out.push(h("p", null, "Child classes replace it with their own:"), chipsOf(m.ovBy));
  if (m.implBy) out.push(h("p", null, "Classes that keep this promise:"), chipsOf(m.implBy));
  if (!out.length) out.push(h("p", { class: "muted" }, m.k === "local" ? ["A helper used only inside ", memberChip(m.parent, true), "."] : "No other code here calls it by name. It may be wired to a button, used by Unity, or a spare."));
  return out;
}

function flowDiagram(mi) {
  const m = M[mi];
  const callersOf = x => [...new Set([...(M[x].by || []), ...(M[x].refBy || [])])].filter(y => y !== mi);
  const parentsOf = x => [M[x].ov, ...(M[x].impl || [])].filter(p => p !== undefined);
  const own = callersOf(mi);
  // A method that replaces a parent's is also reached through whoever calls the parent's.
  let parent, through = [];
  const queue = parentsOf(mi);
  for (let k = 0; k < queue.length && !through.length; k++) {
    parent = queue[k];
    through = callersOf(parent).filter(x => !own.includes(x));
    queue.push(...parentsOf(parent));
  }
  const quiet = (...text) => h("span", { class: "muted small", style: { "text-align": "center" } }, text);
  const chip = i => memberChip(i, M[i].t !== m.t);
  const some = (list, max) => {
    const shown = list.slice(0, max).map(chip);
    if (list.length > max) {
      const rest = h("button", { class: "chip" }, `+${list.length - max} more`);
      rest.addEventListener("click", () => rest.replaceWith(...list.slice(max).map(chip)));
      shown.push(rest);
    }
    return shown;
  };
  const callers = [m.unity ? quiet("Unity, by itself") : null, ...some(own, 6), through.length ? [quiet("through ", memberChip(parent, true)), ...some(through, 6)] : null].flat().filter(Boolean);
  const callees = some([...new Set([...m.calls, ...m.refs])], 8);
  const col = (title, list, empty) => h("div", { class: "col" }, h("h4", null, title), list.length ? list : quiet(empty));
  return h("div", { class: "flowbox" },
    col("Who calls it", callers, "nobody directly"), h("div", { class: "pipe" }),
    h("div", { class: "col mid" }, h("h4", null, "This one"), h("span", { class: "chip mono" }, dot(memberFolder(mi)), memberTitle(mi))),
    h("div", { class: "pipe" }),
    col("What it calls", callees, "no other method of ours"));
}

function methodBody(mi, opts = {}) {
  const m = M[mi];
  const eventChips = list => h("div", { class: "chips" }, list.map(e => h("a", { class: "chip mono", href: "#/events/" + e }, E[e].n)));
  const parts = [
    h("div", { class: "analogy plain" }, h("b", null, "In plain words: "), rich(m.note)),
    m.old && h("p", { class: "small" }, badge("careful", "warn"), " This method's code has changed since that explanation was written."),
    m.doc && h("p", { class: "muted small" }, h("b", null, "The programmer's own comment: "), m.doc),
    flowDiagram(mi),
    h("div", { class: "facts" },
      h("div", { class: "card" }, h("h4", null, "Reading its first line"), h("p", null, h("code", { class: "no-gloss" }, m.sig)), decodeSignature(mi)),
      h("div", { class: "card" }, h("h4", null, "When does it run?"), whenItRuns(mi),
        m.raises.length ? [h("p", null, "It announces:"), eventChips(m.raises)] : null,
        m.subs.length ? [h("p", null, "It signs up to hear:"), eventChips(m.subs)] : null,
        m.unsubs.length ? [h("p", null, "It stops listening to:"), eventChips(m.unsubs)] : null)),
    m.props.length ? h("p", { class: "small" }, "It also reads: ", h("span", { class: "chips" }, m.props.slice(0, 16).map(i => memberChip(i, true)))) : null,
    h("details", { class: "code", open: opts.open || null },
      h("summary", null, `The real code (${F[m.f].p}, lines ${m.l}\u2013${m.e})`), codeBlock(mi)),
  ];
  return parts.filter(Boolean);
}

function pageMethod(mi) {
  const m = M[mi], t = T[m.t], fi = m.f;
  const list = t.members, at = list.indexOf(mi);
  return h("div", { class: "page" },
    crumbs(link("#/", "Home"), link("#/d/" + F[fi].f, D[F[fi].f].k), link("#/f/" + fi, fileName(fi)), link(typeHref(m.t), t.n), h("span", null, m.n)),
    h("div", { class: "head-row" }, h("h1", null, memberTitle(mi)), h("span", null, badge(m.k === "local" ? "helper inside a method" : m.k), m.acc && badge(m.acc), m.st && badge("static"), m.co && badge("coroutine")), gotButton(mi)),
    h("p", { class: "muted small" }, "Part of ", h("a", { class: "ref", href: typeHref(m.t) }, t.n), ": ", firstSentence(t.about)),
    methodBody(mi, { open: true }),
    h("div", { class: "pager" },
      at > 0 ? h("a", { class: "btn", href: memberHref(list[at - 1]) }, "\u2190 " + memberTitle(list[at - 1])) : null,
      at < list.length - 1 ? h("a", { class: "btn", href: memberHref(list[at + 1]) }, memberTitle(list[at + 1]) + " \u2192") : null));
}

/* ---------------------------------------------------------------- tours, glossary, progress */
function pageTours() {
  const groups = [...new Set(TOURS.map(t => t.group))];
  return h("div", { class: "page" },
    h("h1", null, "Guided tours"),
    h("p", { class: "muted" }, "Each tour follows one thing that happens in the game, step by step, with the scripts involved lighting up. A short quiz waits at the end."),
    meter(toursDone.size / TOURS.length),
    h("p", { class: "muted small" }, `${toursDone.size} of ${TOURS.length} finished`),
    groups.map(g => section(g, h("div", { class: "grid" }, TOURS.filter(t => t.group === g).map(t =>
      h("a", { class: "card tour-card", href: "#/tour/" + t.id },
        h("div", { class: "tour-icon" }, ICONS[t.icon] || "\u2022"),
        h("h3", null, t.title, toursDone.has(t.id) ? h("span", { class: "got" }, " \u2713") : null),
        h("p", { class: "muted small" }, t.blurb),
        h("p", { class: "small" }, `${t.steps.length} steps`)))))));
}

function pageGlossary() {
  const box = h("div", { class: "grid" });
  const filter = h("input", { class: "filter", type: "search", placeholder: "Filter words\u2026", "aria-label": "Filter words" });
  const paint = () => {
    const q = filter.value.trim().toLowerCase();
    box.replaceChildren(...DATA.glossary.filter(([term, alts, def]) => !q || (term + " " + alts.join(" ") + " " + def).toLowerCase().includes(q))
      .map(([term, alts, def]) => h("div", { class: "card" }, h("h3", { class: "no-gloss" }, term.replace(/^=(?=\w)/, "")), h("p", { class: "no-gloss" }, def), alts.length ? h("p", { class: "muted small no-gloss" }, "Also: " + alts.map(a => a.replace(/^=(?=\w)/, "")).join(", ")) : null)));
  };
  filter.addEventListener("input", paint);
  paint();
  return h("div", { class: "page" }, h("h1", null, "Words you might not know"), h("p", null, filter), box);
}

function pageProgress() {
  return h("div", { class: "page" },
    h("h1", null, "Your progress"),
    h("p", { class: "muted" }, "Saved in this browser only."),
    D.map((d, di) => {
      const list = membersOfFolder(di), n = readCount(list);
      return h("div", { class: "card", style: { "margin-bottom": ".7rem" } },
        h("div", { class: "pline" }, link("#/d/" + di, dot(di), " ", d.k), meter(list.length ? n / list.length : 0, folderColor(di)), h("span", { class: "muted small" }, `${n} / ${list.length}`)),
        h("div", { class: "chips" }, d.files.flatMap(fi => typesIn(fi)).filter((v, i, a) => a.indexOf(v) === i).map(ti => {
          const ms = T[ti].members, k = readCount(ms);
          return ms.length ? typeChip(ti, h("span", { class: "muted small" }, ` ${k}/${ms.length}`)) : null;
        })));
    }),
    h("h2", null, "Start over"),
    h("button", { class: "btn", onclick: () => { if (confirm("Forget which methods and tours you have finished?")) { read.clear(); toursDone.clear(); store.set("ssct.read", []); store.set("ssct.tours", []); updateProgress(); markTree(); render(); } } }, "Forget my progress"));
}

/* ---------------------------------------------------------------- loudspeaker */
function broadcast(e) {
  const ev = E[e];
  const raisers = ev.raisedBy, hearers = ev.handlers.length ? ev.handlers : ev.heardBy;
  const rows = Math.max(raisers.length, hearers.length, 1);
  const rowH = 36, W = 900, H = Math.max(rows * rowH + 40, 170), BW = 300, mid = H / 2 + 8;
  const svg = s("svg", { viewBox: `0 0 ${W} ${H}`, role: "img", "aria-label": `Who announces ${ev.n} and who listens` });
  svg.append(s("text", { x: 0, y: 14, style: { fill: "var(--muted)" } }, "Who shouts it"), s("text", { x: W, y: 14, "text-anchor": "end", style: { fill: "var(--muted)" } }, "Who listens"));
  const side = (list, left) => list.forEach((mi, i) => {
    const y = 24 + i * rowH + (rows - list.length) * rowH / 2;
    const x = left ? 0 : W - BW;
    const from = left ? [BW, y + 14] : [W / 2 + 40, mid];
    const to = left ? [W / 2 - 40, mid] : [W - BW, y + 14];
    const c = (to[0] - from[0]) / 2;
    const d = `M${from[0]} ${from[1]} C${from[0] + c} ${from[1]} ${to[0] - c} ${to[1]} ${to[0]} ${to[1]}`;
    svg.append(s("path", { class: "wire", d }));
    const packet = s("circle", { class: "packet", r: 4 });
    // A negative start: a dot that waits to begin would sit in the picture's corner until then.
    packet.append(s("animateMotion", { dur: "1.6s", repeatCount: "indefinite", begin: `-${(i * .23 + (left ? 0 : .8)) % 1.6}s`, path: d }));
    svg.append(packet);
    const label = memberTitle(mi, true);
    const node = s("g", { class: "box", transform: `translate(${x} ${y})`, tabindex: 0 }, s("rect", { width: BW, height: 28, rx: 7 }),
      s("text", { x: 9, y: 18 }, label.length > 40 ? label.slice(0, 39) + "\u2026" : label), s("title", null, firstLine(M[mi].note)));
    node.addEventListener("click", () => location.hash = memberHref(mi));
    node.addEventListener("keydown", k => { if (k.key === "Enter") location.hash = memberHref(mi); });
    svg.append(node);
  });
  side(raisers, true);
  side(hearers, false);
  svg.append(s("circle", { class: "ring", cx: W / 2, cy: mid, r: 34 }), s("circle", { cx: W / 2, cy: mid, r: 34, fill: "var(--raised)", stroke: "var(--accent)", "stroke-width": 2 }),
    s("text", { x: W / 2, y: mid + 7, "text-anchor": "middle", style: { "font-size": "24px" } }, "\uD83D\uDCE3"));
  return svg;
}

/* The same announcement as two lists, for a narrow screen. */
function broadcastList(e) {
  const ev = E[e], hearers = ev.handlers.length ? ev.handlers : ev.heardBy;
  const side = (title, list) => [h("h4", null, title), list.length ? h("div", { class: "chips" }, list.map(i => memberChip(i, true))) : h("p", { class: "muted small" }, "nobody")];
  return h("div", { class: "narrow-only" }, side("Who shouts it", ev.raisedBy), h("div", { class: "megaphone", "aria-hidden": "true" }, "\uD83D\uDCE3"), side("Who listens", hearers));
}

function pageEvents(selected) {
  if (selected === undefined || !E[selected]) selected = E.findIndex(e => e.n === "OnGuardKilled");
  const ev = E[selected];
  const owners = [...new Set(E.map(e => e.t))];
  return h("div", { class: "page" },
    h("h1", null, "The loudspeaker"),
    h("p", { class: "muted" }, "An event is an announcement. One script shouts it and any script that signed up hears it. Pick one to see the wires."),
    h("div", { class: "card speaker" },
      h("h3", null, h("code", { class: "no-gloss" }, ev.n), " ", h("a", { class: "ref", href: typeHref(ev.t) }, T[ev.t].n)),
      ev.note ? h("div", { class: "plain" }, h("p", null, inline(ev.note))) : null,
      ev.doc ? h("p", { class: "muted small" }, ev.doc) : null,
      h("p", { class: "muted small" }, "Carries: ", h("code", { class: "no-gloss" }, ev.type)),
      h("div", { class: "wide-only" }, broadcast(selected)),
      broadcastList(selected),
      !ev.raisedBy.length ? h("p", { class: "muted small" }, "Nothing announces this one at the moment.") : null,
      !ev.heardBy.length ? h("p", { class: "muted small" }, "Nobody is listening at the moment.") : null),
    owners.map(ti => section(T[ti].n, h("div", { class: "ev-list" }, E.map((e, i) => [e, i]).filter(([e]) => e.t === ti).map(([e, i]) =>
      h("button", { class: "chip mono" + (i === selected ? " on" : ""), onclick: () => location.hash = "#/events/" + i }, e.n, h("span", { class: "muted small" }, ` ${e.handlers.length || e.heardBy.length} hear`)))))));
}
