/* The router, the tree at the side, search, the slide-in panel and the keyboard. */

const main = document.getElementById("main"), layoutEl = document.getElementById("layout");

/* ---------------------------------------------------------------- the tree at the side */
const treeOpen = new Set(["folders"]);
let treeSelected = "";

function treeNode(node) {
  const row = h("div", { class: "row", role: "treeitem", tabindex: "0", "data-id": node.id, "data-href": node.href || "" },
    h("span", { class: "twist" }, node.kids ? "\u25B8" : ""), node.icon || null, h("span", { class: "label" }, node.label), h("span", { class: "tick" }));
  const box = h("div", { class: "tnode", "data-id": node.id }, row);
  const kids = h("div", { class: "kids", role: "group" });
  if (node.kids) box.append(kids);
  const fill = () => { if (node.kids && !kids.childNodes.length) node.kids().forEach(k => kids.append(treeNode(k))); };
  const setOpen = open => {
    if (!node.kids) return;
    if (open) { fill(); treeOpen.add(node.id); } else treeOpen.delete(node.id);
    box.classList.toggle("open", open);
    row.setAttribute("aria-expanded", String(open));
    markTree();
  };
  box.setOpen = setOpen;
  row.addEventListener("click", ev => {
    const onTwist = ev.target.classList.contains("twist");
    if (node.href && !onTwist) {
      if (node.kids && !box.classList.contains("open")) setOpen(true);
      location.hash = node.href;
      layoutEl.classList.remove("show-side");
    } else setOpen(!box.classList.contains("open"));
  });
  row.addEventListener("keydown", ev => {
    if (ev.key === "Enter") { ev.preventDefault(); row.click(); }
    else if (ev.key === "ArrowRight") { ev.preventDefault(); setOpen(true); }
    else if (ev.key === "ArrowLeft") { ev.preventDefault(); setOpen(false); }
    else if (ev.key === "ArrowDown" || ev.key === "ArrowUp") {
      ev.preventDefault();
      const rows = $$("#tree .row").filter(r => r.offsetParent !== null);
      const at = rows.indexOf(row) + (ev.key === "ArrowDown" ? 1 : -1);
      if (rows[at]) rows[at].focus();
    }
  });
  if (treeOpen.has(node.id)) { fill(); box.classList.add("open"); }
  return box;
}

function sideTree() {
  const memberNode = mi => ({ id: "m" + mi, label: memberTitle(mi), href: memberHref(mi), icon: dot(memberFolder(mi)), member: mi });
  const typeNode = (ti, fi) => {
    const split = T[ti].more !== undefined, mine = split ? T[ti].members.filter(mi => M[mi].f === fi) : T[ti].members;
    return { id: "t" + ti + (split ? "@" + fi : ""), label: T[ti].n, href: typeHref(ti), icon: kindTag(T[ti].k), type: ti, kids: mine.length ? () => mine.map(memberNode) : null };
  };
  const folderNode = (d, di) => ({ id: "d" + di, label: d.k, href: "#/d/" + di, icon: dot(di), kids: () => d.files.map(fi => {
    const here = F[fi].types.filter(ti => T[ti].f === fi);
    if (here.length === 1 && F[fi].types.length === 1 && T[here[0]].more === undefined) return typeNode(here[0], fi);
    return { id: "f" + fi, label: fileName(fi), href: "#/f/" + fi, icon: h("span", { class: "kind" }, "cs"), kids: () => F[fi].types.map(ti => typeNode(ti, fi)) };
  }) });
  const tourNode = t => ({ id: "tour-" + t.id, label: t.title, href: "#/tour/" + t.id, icon: h("span", null, ICONS[t.icon] || "") });
  return [
    { id: "tours", label: "Guided tours", href: "#/tours", icon: h("span", null, "\uD83E\uDDED"), kids: () => TOURS.map(tourNode) },
    { id: "change", label: "How do I change\u2026?", href: "#/change", icon: h("span", null, "\uD83D\uDD27"), kids: () => [
      ...HOW.recipes.map(r => ({ id: "change-" + r.id, label: r.title, href: recipeHref(r.id), icon: h("span", { class: "kind" }, r.ways.length ? "\u270E" : "\u2630") })),
      { id: "dials", label: "Every number", href: "#/dials", icon: h("span", null, "\uD83C\uDF9B\uFE0F") },
      { id: "challenge", label: "Change-it challenge", href: "#/challenge", icon: h("span", null, "\uD83C\uDFAF") }] },
    { id: "folders", label: "Assets/_Game/Scripts", icon: h("span", null, "\uD83D\uDCC1"), kids: () => D.map(folderNode) }
  ];
}

function markTree() {
  const tree = document.getElementById("tree");
  for (const row of $$(".row", tree)) {
    row.classList.toggle("on", row.dataset.id === treeSelected);
    const id = row.dataset.id;
    let done = false;
    if (id[0] === "m") done = isRead(Number(id.slice(1)));
    else if (id[0] === "t" && !id.startsWith("tour")) { const ms = T[parseInt(id.slice(1), 10)].members; done = ms.length > 0 && ms.every(isRead); }
    else if (id.startsWith("tour-")) done = toursDone.has(id.slice(5));
    $(".tick", row).textContent = done ? "\u2713" : "";
  }
}

/* Opens the branches down to a page's own entry, and marks it. */
function revealInTree(route, a, b) {
  let chain = [], selected = "";
  const alone = fi => F[fi].types.length === 1 && T[F[fi].types[0]].f === fi && T[F[fi].types[0]].more === undefined;   // the file is shown as its one class
  const nodeOf = (ti, fi) => "t" + ti + (T[ti].more !== undefined ? "@" + fi : "");
  const chainToType = (ti, fi = T[ti].f) => ["folders", "d" + F[fi].f, ...(alone(fi) ? [] : ["f" + fi]), nodeOf(ti, fi)];
  if (route === "d") { chain = ["folders", "d" + a]; selected = "d" + a; }
  else if (route === "f") { chain = ["folders", "d" + F[a].f]; selected = alone(Number(a)) ? "t" + F[a].types[0] : "f" + a; }
  else if (route === "t") { chain = chainToType(Number(a)).slice(0, -1); selected = nodeOf(Number(a), T[a].f); }
  else if (route === "m") { chain = chainToType(M[a].t, M[a].f); selected = "m" + a; }
  else if (route === "tour") { chain = ["tours"]; selected = "tour-" + a; }
  else if (route === "change") { chain = ["change"]; selected = a ? "change-" + a : "change"; }
  else if (route === "dials" || route === "challenge") { chain = ["change"]; selected = route; }
  const tree = document.getElementById("tree");
  for (const id of chain) {
    const box = tree.querySelector(`.tnode[data-id="${id}"]`);
    if (box && !box.classList.contains("open")) box.setOpen(true);
  }
  treeSelected = selected;
  markTree();
  const row = tree.querySelector(`.row[data-id="${selected}"]`);
  if (row) {
    const side = document.getElementById("side"), r = row.getBoundingClientRect(), o = side.getBoundingClientRect();
    if (r.top < o.top + 30 || r.bottom > o.bottom - 30) side.scrollTop += r.top - o.top - o.height / 2;
  }
}

/* ---------------------------------------------------------------- the slide-in panel */
const drawer = document.getElementById("drawer"), drawerBody = document.getElementById("drawerBody");
function openDrawer(mi) {
  drawerBody.replaceChildren(h("h2", { style: { "margin-top": "0" } }, memberTitle(mi, true)), h("div", null, methodBody(mi, { open: true })), h("div", { class: "pager" }, gotButton(mi)));
  document.getElementById("drawerOpen").href = memberHref(mi);
  drawer.classList.remove("hidden");
  drawer.scrollTop = 0;
  decorate(drawerBody);
}
const closeDrawer = () => drawer.classList.add("hidden");
document.getElementById("drawerClose").addEventListener("click", closeDrawer);

/* ---------------------------------------------------------------- search */
const searchEl = document.getElementById("search"), searchInput = document.getElementById("searchInput"), results = document.getElementById("searchResults");
let searchIndex = null, searchAt = 0, searchHits = [];
function buildIndex() {
  const list = [];
  TOURS.forEach(t => list.push({ kind: "tour", name: t.title, text: t.blurb, href: "#/tour/" + t.id, boost: 6 }));
  HOW.recipes.forEach(r => list.push({ kind: "change", name: r.title, text: plainText(r.want), href: recipeHref(r.id), boost: 7 }));
  HOW.dials.forEach(t => t.rows.forEach(([name, value, meaning]) => list.push({ kind: "setting", name, text: meaning + " Now " + value + ".", href: "#/dials", dial: true, boost: 3 })));
  T.forEach((t, i) => list.push({ kind: t.k, name: t.n, text: plainText(t.about), href: typeHref(i), boost: 4 }));
  M.forEach((m, i) => list.push({ kind: "method", name: T[m.t].n + "." + m.n, short: m.n, text: plainText(m.note), href: memberHref(i), boost: 2 }));
  DATA.glossary.forEach(([term, alts, def]) => list.push({ kind: "word", name: term.replace(/^=(?=\w)/, ""), text: def, href: "#/glossary", word: true, boost: 1 }));
  for (const x of list) { x.lname = x.name.toLowerCase(); x.lshort = (x.short || x.name).toLowerCase(); x.ltext = x.text.toLowerCase(); }
  return list;
}
function search(q) {
  searchIndex = searchIndex || buildIndex();
  const words = q.toLowerCase().split(/\s+/).filter(Boolean);
  if (!words.length) return searchIndex.filter(x => x.kind === "tour").slice(0, 30);
  const scored = [];
  for (const x of searchIndex) {
    let score = 0, ok = true;
    for (const w of words) {
      let v = 0;
      if (x.lshort === w || x.lname === w) v = 100;
      else if (x.lshort.startsWith(w) || x.lname.startsWith(w)) v = 60;
      else if (x.lname.includes(w)) v = 35;
      else if (x.ltext.includes(w)) v = 8;
      if (!v) { ok = false; break; }
      score += v;
    }
    if (ok) scored.push([score + x.boost - x.name.length / 100, x]);
  }
  return scored.sort((a, b) => b[0] - a[0]).slice(0, 60).map(p => p[1]);
}
function paintSearch() {
  searchHits = search(searchInput.value.trim());
  searchAt = Math.min(searchAt, Math.max(0, searchHits.length - 1));
  results.replaceChildren(...(searchHits.length ? searchHits.map((x, i) => h("div", { class: "hit" + (i === searchAt ? " on" : ""), role: "option", onclick: () => go(x) },
    h("span", { class: "kind" }, x.kind), h("span", { class: "what" }, x.name), h("span", { class: "why" }, firstSentence(x.text)))) : [h("p", { class: "muted", style: { padding: "0 1.1rem" } }, "Nothing found. Try a simpler word, like \u2018storm\u2019 or \u2018jump\u2019.")]));
  const on = results.children[searchAt];
  if (on && on.scrollIntoView) on.scrollIntoView({ block: "nearest" });
}
function go(hit) {
  closeSearch();
  if (hit.word || hit.dial) { location.hash = hit.href; setTimeout(() => { const f = $(".page .filter"); if (f) { f.value = hit.name; f.dispatchEvent(new Event("input")); } }, 30); }
  else location.hash = hit.href;
}
function openSearch() { searchEl.classList.remove("hidden"); searchInput.value = ""; searchAt = 0; paintSearch(); searchInput.focus(); }
function closeSearch() { searchEl.classList.add("hidden"); }
document.getElementById("searchBtn").addEventListener("click", openSearch);
searchEl.addEventListener("click", ev => { if (ev.target === searchEl) closeSearch(); });
searchInput.addEventListener("input", () => { searchAt = 0; paintSearch(); });
searchInput.addEventListener("keydown", ev => {
  if (ev.key === "ArrowDown") { ev.preventDefault(); searchAt = Math.min(searchHits.length - 1, searchAt + 1); paintSearch(); }
  else if (ev.key === "ArrowUp") { ev.preventDefault(); searchAt = Math.max(0, searchAt - 1); paintSearch(); }
  else if (ev.key === "Enter" && searchHits[searchAt]) go(searchHits[searchAt]);
});

/* ---------------------------------------------------------------- pages */
const TAB_OF = { "": "home", tour: "tours", tours: "tours", map: "map", web: "web", events: "events", glossary: "glossary", change: "change", dials: "change", challenge: "change" };
let lastHash = null;

/* Draws the page for the address bar, or for an address handed in (the hashchange event is not one). */
function render(at) {
  const address = typeof at === "string" ? at : location.hash;
  const parts = address.replace(/^#\/?/, "").split("/");
  const [route, a, b, c] = parts;
  if (activeTour) { activeTour.stop(); activeTour = null; }
  closeDrawer();
  hideTip();
  const num = x => Number.parseInt(x, 10);
  let page;
  try {
    if (route === "tour") page = pageTour(a, b);
    else if (route === "tours") page = pageTours();
    else if (route === "map") page = pageMap();
    else if (route === "web") page = pageWeb(a === undefined ? undefined : num(a));
    else if (route === "events") page = pageEvents(a === undefined ? undefined : num(a));
    else if (route === "glossary") page = pageGlossary();
    else if (route === "change") page = a ? pageRecipe(a) : pageChange();
    else if (route === "dials") page = pageDials();
    else if (route === "challenge") page = pageChallenge();
    else if (route === "progress") page = pageProgress();
    else if (route === "d" && D[num(a)]) page = pageFolder(num(a));
    else if (route === "f" && F[num(a)]) page = pageFile(num(a));
    else if (route === "t" && T[num(a)]) page = b === "walk" ? pageWalk(num(a), num(c) || 0) : pageType(num(a));
    else if (route === "m" && M[num(a)]) page = pageMethod(num(a));
    else page = pageHome();
  } catch (err) {
    console.error(err);
    page = h("div", { class: "page" }, h("h1", null, "That page could not be drawn"), h("p", { class: "muted" }, String(err)), h("a", { class: "btn", href: "#/" }, "Back home"));
  }
  main.replaceChildren(page);
  if (route !== "map" && route !== "glossary") decorate(page);
  for (const tab of $$(".tabs a")) tab.classList.toggle("on", tab.dataset.tab === (TAB_OF[route || ""] || ""));
  requestAnimationFrame(() => { for (const el of $$(".stage:not(.tour-stage)", page)) el.scrollLeft = (el.scrollWidth - el.clientWidth) / 2; });
  revealInTree(route, a, b);
  const key = route === "tour" ? route + a : route === "t" && b === "walk" ? "walk" + a : address;
  if (key !== lastHash) window.scrollTo(0, 0);
  lastHash = key;
  const h1 = $("h1", page);
  document.title = (h1 ? h1.textContent.trim() + " \u00B7 " : "") + "Shadow Strike code tour";
}

/* ---------------------------------------------------------------- keys, theme, start */
document.addEventListener("keydown", ev => {
  const typing = ev.target.closest && ev.target.closest("input, textarea");
  if ((ev.ctrlKey || ev.metaKey) && ev.key.toLowerCase() === "k") { ev.preventDefault(); openSearch(); return; }
  if (ev.key === "Escape") {
    if (!searchEl.classList.contains("hidden")) closeSearch();
    else { closeDrawer(); hideTip(); layoutEl.classList.remove("show-side"); }
    return;
  }
  if (typing || !searchEl.classList.contains("hidden")) return;
  if (ev.key === "/") { ev.preventDefault(); openSearch(); return; }
  if (activeTour) { activeTour.key(ev); return; }
  const walk = $("[data-walk]", main);
  if (walk && (ev.key === "ArrowLeft" || ev.key === "ArrowRight")) {
    const [ti, k, n] = walk.dataset.walk.split(":").map(Number);
    const next = ev.key === "ArrowRight" ? Math.min(n - 1, k + 1) : Math.max(0, k - 1);
    location.hash = `#/t/${ti}/walk/${next}`;
  }
});

document.getElementById("menuBtn").addEventListener("click", () => {
  if (window.matchMedia("(max-width: 820px)").matches) layoutEl.classList.toggle("show-side");
  else layoutEl.classList.toggle("no-side");
});
main.addEventListener("click", () => layoutEl.classList.remove("show-side"));
document.getElementById("sideClose").addEventListener("click", () => layoutEl.classList.remove("show-side"));

const themeKey = "ssct.theme";
function applyTheme(theme) { if (theme) document.documentElement.dataset.theme = theme; }
try { applyTheme(localStorage.getItem(themeKey)); } catch { /* no storage */ }
document.getElementById("themeBtn").addEventListener("click", () => {
  const dark = document.documentElement.dataset.theme ? document.documentElement.dataset.theme === "dark" : window.matchMedia("(prefers-color-scheme: dark)").matches;
  const next = dark ? "light" : "dark";
  applyTheme(next);
  try { localStorage.setItem(themeKey, next); } catch { /* no storage */ }
});

// the side panel and the slide-in panel start where the header ends, however many rows it has
const measureTop = () => document.documentElement.style.setProperty("--top", document.getElementById("top").offsetHeight + "px");
window.addEventListener("resize", measureTop);
sideTree().forEach(n => document.getElementById("tree").append(treeNode(n)));
updateProgress();
measureTop();
window.addEventListener("hashchange", render);
render();
