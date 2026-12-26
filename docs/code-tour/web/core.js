"use strict";
/* Shared helpers: the data, building elements, formatting text, colouring code, tooltips and progress. */

const DATA = JSON.parse(document.getElementById("data").textContent);
const T = DATA.types, M = DATA.members, F = DATA.files, D = DATA.folders, E = DATA.events, TOURS = DATA.tours;

const $ = (sel, root = document) => root.querySelector(sel);
const $$ = (sel, root = document) => Array.from(root.querySelectorAll(sel));

function append(el, kids) {
  for (const k of kids.flat(Infinity)) {
    if (k === null || k === undefined || k === false) continue;
    el.append(k instanceof Node ? k : document.createTextNode(String(k)));
  }
  return el;
}
function setAttrs(el, attrs) {
  for (const [k, v] of Object.entries(attrs || {})) {
    if (v === null || v === undefined || v === false) continue;
    if (k.startsWith("on") && typeof v === "function") el.addEventListener(k.slice(2), v);
    else if (k === "style" && typeof v === "object") for (const [p, x] of Object.entries(v)) el.style.setProperty(p, x);
    else el.setAttribute(k, v === true ? "" : v);
  }
}
function h(tag, attrs, ...kids) {
  const el = document.createElement(tag);
  setAttrs(el, attrs);
  return append(el, kids);
}
function s(tag, attrs, ...kids) {
  const el = document.createElementNS("http://www.w3.org/2000/svg", tag);
  setAttrs(el, attrs);
  return append(el, kids);
}

/* ---------------------------------------------------------------- names, colours, links */
const typeByName = new Map(), memberByName = new Map();
T.forEach((t, i) => {
  for (const n of [t.n, t.n.split(".").pop()]) if (!typeByName.has(n)) typeByName.set(n, i);
});
M.forEach((m, i) => {
  const tn = T[m.t].n;
  for (const n of [tn, tn.split(".").pop()]) if (!memberByName.has(n + "." + m.n)) memberByName.set(n + "." + m.n, i);
});

const folderKey = fi => D[fi].k.split("/")[0];
const folderColor = fi => `var(--f-${folderKey(fi)})`;
const typeFolder = ti => F[T[ti].f].f;
const memberFolder = mi => F[M[mi].f].f;
const fileName = fi => F[fi].p.split("/").pop();
const dot = fi => h("span", { class: "dot", style: { "--c": folderColor(fi) }, "aria-hidden": "true" });

function memberTitle(mi, withType) {
  const m = M[mi];
  let name = m.n;
  if (m.k === "constructor") name = (T[m.t].n.split(".").pop()) + " (setup)";
  else if (m.k === "local") name = M[m.parent].n + " \u2192 " + m.n + "()";
  else if (m.k === "method" || m.k === "operator") name = m.n + "()";
  return withType ? T[m.t].n + "." + name : name;
}
const typeHref = ti => "#/t/" + ti;
const memberHref = mi => "#/m/" + mi;
const typeChip = (ti, extra) => h("a", { class: "chip", href: typeHref(ti), title: firstLine(T[ti].about) }, dot(typeFolder(ti)), T[ti].n, extra);
const memberChip = (mi, withType) => h("a", { class: "chip mono", href: memberHref(mi), title: firstLine(M[mi].note) }, dot(memberFolder(mi)), memberTitle(mi, withType));
const kindTag = k => h("span", { class: "kind" }, { class: "C", struct: "S", enum: "E", interface: "I", delegate: "D" }[k] || "?");

function firstLine(text) {
  return plainText((text || "").split("\n").find(l => l.trim()) || "");
}
function plainText(text) {
  return (text || "").replace(/\\\*/g, "\u0001").replace(/\[\[([^\]]+)\]\]/g, "$1").replace(/\*\*([^*]+)\*\*/g, "$1").replace(/\*([^*]+)\*/g, "$1").replace(/`/g, "").replace(/\u0001/g, "*");
}
function firstSentence(text) {
  const t = plainText((text || "").split("\n")[0] || "");
  const m = t.match(/^.*?[.!?](\s|$)/);
  return m && m[0].length > 30 ? m[0].trim() : t;
}

/* ---------------------------------------------------------------- the little markup used in the notes */
function resolveRef(token) {
  if (typeByName.has(token)) return { href: typeHref(typeByName.get(token)), label: token, ti: typeByName.get(token) };
  if (memberByName.has(token)) return { href: memberHref(memberByName.get(token)), label: token + "()", mi: memberByName.get(token) };
  return null;
}
const INLINE = /(\[\[[^\]]+\]\]|`[^`]+`|\*\*.+?\*\*|\*(?=\S)[^*\n]*?\S\*(?![A-Za-z0-9]))/g;
function inline(text) {
  const out = [];
  const src = text.replace(/\\\*/g, "\u0001");
  let last = 0;
  for (const m of src.matchAll(INLINE)) {
    if (m.index > last) out.push(src.slice(last, m.index).replace(/\u0001/g, "*"));
    const tok = m[0];
    if (tok.startsWith("[[")) {
      const ref = resolveRef(tok.slice(2, -2));
      out.push(ref ? h("a", { class: "ref", href: ref.href }, ref.label) : tok.slice(2, -2));
    } else if (tok.startsWith("`")) out.push(h("code", null, tok.slice(1, -1).replace(/\u0001/g, "*")));
    else if (tok.startsWith("**")) out.push(h("strong", null, inline(tok.slice(2, -2))));
    else out.push(h("em", null, inline(tok.slice(1, -1))));
    last = m.index + tok.length;
  }
  if (last < src.length) out.push(src.slice(last).replace(/\u0001/g, "*"));
  return out;
}
/* Paragraphs, with numbered or dashed lines gathered into lists. */
function rich(text) {
  const box = document.createDocumentFragment();
  let list = null;
  for (const raw of (text || "").split("\n")) {
    const line = raw.trim();
    if (!line) { list = null; continue; }
    const num = line.match(/^\d+\.\s+(.*)/), bul = line.match(/^[-\u2022]\s+(.*)/);
    if (num || bul) {
      const tag = num ? "OL" : "UL";
      if (!list || list.tagName !== tag) box.append(list = h(tag.toLowerCase()));
      list.append(h("li", null, inline((num || bul)[1])));
    } else {
      list = null;
      box.append(h("p", null, inline(line)));
    }
  }
  return box;
}

/* ---------------------------------------------------------------- glossary underlines and tooltips */
const glossByWord = new Map();
const exactWords = [], looseWords = [];
for (const [term, alts, def] of DATA.glossary) {
  for (const raw of [term, ...alts]) {
    const exact = /^=\w/.test(raw), word = exact ? raw.slice(1) : raw;   // "=Word" is case-sensitive; "=>" is just "=>"
    if (!word) continue;
    const entry = { term: term.replace(/^=(?=\w)/, ""), def };
    glossByWord.set(exact ? word : word.toLowerCase(), entry);
    (exact ? exactWords : looseWords).push(word);
  }
}
const escapeRe = s => s.replace(/[.*+?^${}()|[\]\\]/g, "\\$&");
const wordRe = (words, flags) => new RegExp("(?<![\\w.])(" + words.sort((a, b) => b.length - a.length).map(escapeRe).join("|") + ")(?![\\w*])", flags);
const looseRe = wordRe(looseWords.slice(), "gi"), exactRe = wordRe(exactWords.slice(), "g");
const glossEntry = word => glossByWord.get(word) || glossByWord.get(word.toLowerCase());

function decorate(root) {
  const seen = new Set();
  const nodes = [];
  const walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT, {
    acceptNode: n => n.parentElement.closest("a, code, pre, button, input, svg, h1, h2, .no-gloss, .term") ? NodeFilter.FILTER_REJECT : NodeFilter.FILTER_ACCEPT
  });
  while (walker.nextNode()) nodes.push(walker.currentNode);
  for (const node of nodes) {
    const text = node.nodeValue;
    const found = [];
    for (const re of [exactRe, looseRe]) {
      re.lastIndex = 0;
      for (const m of text.matchAll(re)) {
        const entry = glossEntry(m[0]);
        if (entry && !seen.has(entry.term) && !found.some(f => m.index < f.end && m.index + m[0].length > f.start)) {
          seen.add(entry.term);
          found.push({ start: m.index, end: m.index + m[0].length, entry, word: m[0] });
        }
      }
    }
    if (!found.length) continue;
    found.sort((a, b) => a.start - b.start);
    const frag = document.createDocumentFragment();
    let last = 0;
    for (const f of found) {
      frag.append(text.slice(last, f.start), h("span", { class: "term", tabindex: "0", "data-word": f.word }, f.word));
      last = f.end;
    }
    frag.append(text.slice(last));
    node.replaceWith(frag);
  }
  for (const code of $$("code", root)) {
    const entry = glossByWord.get(code.textContent) || glossByWord.get(code.textContent.toLowerCase());
    if (entry && !code.closest("a")) { code.classList.add("term"); code.dataset.word = code.textContent; code.tabIndex = 0; }
  }
}

const tip = document.getElementById("tip");
function showTip(el, title, text) {
  tip.replaceChildren(h("b", null, title), text);
  tip.classList.remove("hidden");
  const r = el.getBoundingClientRect(), w = tip.offsetWidth, hgt = tip.offsetHeight;
  tip.style.left = Math.max(8, Math.min(window.innerWidth - w - 8, r.left)) + "px";
  tip.style.top = (r.bottom + hgt + 8 > window.innerHeight ? r.top - hgt - 8 : r.bottom + 8) + "px";
}
const hideTip = () => tip.classList.add("hidden");
function tipFor(target) {
  const term = target.closest && target.closest("[data-word]");
  if (term) { const e = glossEntry(term.dataset.word); if (e) return [term, e.term, e.def]; }
  const kw = target.closest && target.closest(".kw[data-kw]");
  if (kw && KEYWORD_HELP[kw.dataset.kw]) return [kw, kw.dataset.kw, KEYWORD_HELP[kw.dataset.kw]];
  return null;
}
document.addEventListener("mouseover", ev => { const t = tipFor(ev.target); if (t) showTip(...t); });
document.addEventListener("mouseout", ev => { if (tipFor(ev.target)) hideTip(); });
document.addEventListener("focusin", ev => { const t = tipFor(ev.target); if (t) showTip(...t); });
document.addEventListener("focusout", hideTip);
document.addEventListener("click", ev => { const t = tipFor(ev.target); if (t) showTip(...t); else hideTip(); });
window.addEventListener("scroll", hideTip, { passive: true });

/* ---------------------------------------------------------------- C# colouring */
const KEYWORDS = new Set(("abstract as base bool break byte case catch char checked class const continue decimal default delegate do double else enum event explicit extern false finally fixed float for foreach goto if implicit in int interface internal is lock long namespace new null object operator out override params private protected public readonly ref return sbyte sealed short sizeof stackalloc static string struct switch this throw true try typeof uint ulong unchecked unsafe ushort using virtual void volatile while var get set yield partial where nameof when async await").split(" "));
const KEYWORD_HELP = {
  public: "Anyone in the code may use this.", private: "Only this class may use this.", protected: "Only this class and its children may use this.",
  internal: "Only code in the same package may use this.", static: "Shared by the whole game, not one object.", void: "Does a job and hands nothing back.",
  if: "Only do this when the condition is true.", else: "Otherwise, do this.", for: "Repeat, counting.", foreach: "Do this once for each item in a list.",
  while: "Keep repeating as long as this is true.", return: "Stop here and hand back a value.", new: "Build a brand-new object.", null: "Nothing: no object.",
  this: "The very object running this code.", base: "The parent class's version.", override: "Replaces the parent's version.", virtual: "A child may replace this.",
  abstract: "A blank that child classes must fill in.", yield: "Pause here and continue later.", var: "A variable whose type C# works out itself.",
  out: "Hands a second answer back through this box.", ref: "Passes the box itself, so changes stick.", in: "Read-only input, or 'each item in'.",
  switch: "Choose between many cases.", case: "One choice inside a switch.", break: "Leave the loop or switch.", continue: "Skip to the next round of the loop.",
  bool: "True or false.", int: "A whole number.", float: "A decimal number.", string: "Text.", enum: "A list of named choices.", struct: "A small value bundle.",
  class: "A blueprint for objects.", interface: "A promise of methods.", event: "An announcement others can listen to.", readonly: "Cannot be changed after setup.",
  const: "A value that never changes.", sealed: "No class may inherit from this.", is: "Checks what kind of thing it is.", as: "Tries to treat it as another type (null if not).",
  using: "Tidies up automatically when the block ends.", try: "Try this...", catch: "...and handle it if it fails.", finally: "Always do this at the end.",
  typeof: "Asks for the description of a type.", nameof: "The name of something as text.", when: "Only if this extra condition holds.", true: "Yes.", false: "No.",
  get: "Runs when someone reads the property.", set: "Runs when someone writes the property."
};

function skipString(src, i) {
  let interp = false, verbatim = false;
  while (src[i] === "$" || src[i] === "@") { if (src[i] === "$") interp = true; else verbatim = true; i++; }
  i++; // opening quote
  let depth = 0;
  while (i < src.length) {
    const c = src[i];
    if (depth === 0) {
      if (verbatim && c === '"' && src[i + 1] === '"') { i += 2; continue; }
      if (!verbatim && c === "\\") { i += 2; continue; }
      if (c === '"') return i + 1;
      if (interp && c === "{") { if (src[i + 1] === "{") { i += 2; continue; } depth = 1; }
    } else {
      if (c === '"' || ((c === "$" || c === "@") && (src[i + 1] === '"' || src[i + 2] === '"'))) { i = skipString(src, i); continue; }
      if (c === "{") depth++;
      else if (c === "}") depth--;
    }
    i++;
  }
  return i;
}
function tokenize(src) {
  const out = [];
  let i = 0;
  while (i < src.length) {
    const c = src[i], n = src[i + 1];
    let j = i, cls = "";
    if (c === "/" && n === "/") { j = src.indexOf("\n", i); if (j < 0) j = src.length; cls = "co"; }
    else if (c === "/" && n === "*") { j = src.indexOf("*/", i + 2); j = j < 0 ? src.length : j + 2; cls = "co"; }
    else if (c === '"' || ((c === "$" || c === "@") && (n === '"' || src[i + 2] === '"'))) { j = skipString(src, i); cls = "st"; }
    else if (c === "'") { const m = /^'(\\.|[^'\\])'/.exec(src.slice(i, i + 4)); j = i + (m ? m[0].length : 1); cls = m ? "st" : ""; }
    else if (/[0-9]/.test(c)) { j = i + /^[0-9][0-9_.]*[fFdDmMuUlL]?/.exec(src.slice(i))[0].length; cls = "nu"; }
    else if (/[A-Za-z_]/.test(c)) {
      j = i + /^[A-Za-z_]\w*/.exec(src.slice(i))[0].length;
      const word = src.slice(i, j);
      if (KEYWORDS.has(word)) cls = "kw";
      else {
        const after = /^\s*(<[\w, .\[\]<>]*>)?\s*\(/.test(src.slice(j, j + 40));
        cls = typeByName.has(word) ? "ty" : after ? "fn" : /^[A-Z]/.test(word) ? "ty" : "";
      }
    } else if (/\s/.test(c)) { j = i + /^\s+/.exec(src.slice(i))[0].length; }
    else j = i + 1;
    out.push([cls, src.slice(i, j)]);
    i = j;
  }
  return out;
}
/* The source of one member as numbered, coloured lines. Calls it makes are links. */
function codeBlock(mi) {
  const m = M[mi];
  const targets = new Map();
  for (const c of [...m.calls, ...m.refs, ...m.props]) if (!targets.has(M[c].n)) targets.set(M[c].n, c);
  const pre = h("pre", { class: "src" });
  let line = h("span", { class: "ln", "data-n": m.l });
  let n = m.l;
  pre.append(line);
  for (const [cls, text] of tokenize(m.src)) {
    const parts = text.split("\n");
    parts.forEach((part, k) => {
      if (k > 0) { pre.append(line = h("span", { class: "ln", "data-n": ++n })); }
      if (!part) return;
      let el;
      const callee = (cls === "fn" || cls === "ty" || cls === "") && targets.get(part);
      if (callee !== undefined && callee !== false && part !== m.n) el = h("a", { class: (cls || "fn") + " jump", href: memberHref(callee), title: firstLine(M[callee].note) }, part);
      else if (cls === "ty" && typeByName.has(part) && typeByName.get(part) !== m.t) el = h("a", { class: "ty jump", href: typeHref(typeByName.get(part)), title: firstLine(T[typeByName.get(part)].about) }, part);
      else if (cls === "kw") el = h("span", { class: "kw", "data-kw": part }, part);
      else if (cls) el = h("span", { class: cls }, part);
      else el = document.createTextNode(part);
      line.append(el);
    });
  }
  return pre;
}

/* ---------------------------------------------------------------- progress, kept on this computer */
const store = {
  get(key) { try { return JSON.parse(localStorage.getItem(key) || "[]"); } catch { return []; } },
  set(key, list) { try { localStorage.setItem(key, JSON.stringify(list)); } catch { /* private window: progress is just not kept */ } }
};
const KEYS = (() => {
  const count = new Map();
  return M.map(m => {
    const base = T[m.t].n + "." + m.n;
    const n = (count.get(base) || 0) + 1;
    count.set(base, n);
    return base + "#" + n;
  });
})();
const read = new Set(store.get("ssct.read"));
const toursDone = new Set(store.get("ssct.tours"));
const isRead = mi => read.has(KEYS[mi]);
function setRead(mi, yes) {
  if (yes) read.add(KEYS[mi]); else read.delete(KEYS[mi]);
  store.set("ssct.read", [...read]);
  updateProgress();
}
function setTourDone(id) { toursDone.add(id); store.set("ssct.tours", [...toursDone]); }
const readCount = list => list.reduce((n, mi) => n + (isRead(mi) ? 1 : 0), 0);

function updateProgress() {
  const n = readCount(M.map((_, i) => i)), share = n / M.length;
  const chip = document.getElementById("progressChip");
  const r = 11, len = 2 * Math.PI * r;
  chip.replaceChildren(
    s("svg", { viewBox: "0 0 28 28", "aria-hidden": "true" },
      s("circle", { cx: 14, cy: 14, r, fill: "none", stroke: "var(--line2)", "stroke-width": 3 }),
      s("circle", { cx: 14, cy: 14, r, fill: "none", stroke: "var(--good)", "stroke-width": 3, "stroke-dasharray": `${len * share} ${len}`, transform: "rotate(-90 14 14)" })),
    h("span", null, `${n} / ${M.length} understood`));
}
function gotButton(mi) {
  const btn = h("button", { class: "btn" });
  const paint = () => { const on = isRead(mi); btn.classList.toggle("on", on); btn.textContent = on ? "\u2713 Got it" : "Mark as got it"; };
  btn.addEventListener("click", ev => { ev.stopPropagation(); setRead(mi, !isRead(mi)); paint(); markTree(); });
  paint();
  return btn;
}
