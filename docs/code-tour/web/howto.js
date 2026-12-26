/* "Change it": how to change a thing, where every number lives, and a quiz on both. */

const HOW = DATA.howto;
const APPLY = {
  code: { label: "Code only", cls: "ok", then: "Save the file, let Unity finish compiling, then press Play." },
  rebuild: { label: "Needs a rebuild", cls: "warn", then: "Save the file, then run **Shadow Strike > Build Everything (Full Setup)** in Unity. It takes a few minutes and rewrites the generated files." }
};
const recipeHref = id => "#/change/" + id;
const applyBadge = a => badge(APPLY[a].label, APPLY[a].cls);
const applyOf = r => r.apply || r.ways[0].apply;
const fileRef = (f, path, line) => h("a", { class: "ref", href: f === undefined || f === null ? "#/change" : "#/f/" + f }, "Assets/_Game/Scripts/" + path + (line ? ", line " + line : ""));

/* ---------------------------------------------------------------- quiz questions */
const shuffled = list => {
  const a = list.slice();
  for (let i = a.length - 1; i > 0; i--) { const j = Math.floor(Math.random() * (i + 1)); [a[i], a[j]] = [a[j], a[i]]; }
  return a;
};

/* One question. The choices are shown in a new order every time, so their places give nothing away. */
function quizBlock(q, number, answered) {
  const order = shuffled(q.options.map((_, i) => i));
  const why = h("p", { class: "muted small" });
  const opts = order.map(i => h("button", { class: "opt", "data-right": i === q.answer ? "1" : null }, inline(q.options[i])));
  opts.forEach((btn, k) => btn.addEventListener("click", () => {
    const ok = order[k] === q.answer;
    opts[order.indexOf(q.answer)].classList.add("right");
    if (!ok) btn.classList.add("wrong");
    opts.forEach(b => b.disabled = true);
    why.replaceChildren(ok ? "Yes! " : "Not quite. ", ...inline(q.why), q.recipe ? h("span", null, " ", h("a", { class: "ref", href: recipeHref(q.recipe) }, "See the recipe")) : "");
    decorate(why);
    answered(ok);
  }));
  return h("div", { class: "quiz" }, h("h3", null, `${number}. `, inline(q.q)), opts, why);
}

/* ---------------------------------------------------------------- the code of a change */
function codeLine(sign, number, text) {
  const line = h("span", { class: "ln" + (sign === "+" ? " add" : sign === "-" ? " del" : ""), "data-n": number === null ? "" : String(number) });
  line.append(h("span", { class: "sign", "aria-hidden": "true" }, sign));
  for (const [cls, part] of tokenize(text)) line.append(cls ? h("span", { class: cls }, part) : document.createTextNode(part));
  return line;
}
function diffBlock(edit) {
  const pre = h("pre", { class: "src diff" });
  let n = edit.line;
  for (const [sign, text] of edit.diff) pre.append(codeLine(sign, sign === "+" ? null : n++, text));
  return pre;
}
function lookBlock(look) {
  const pre = h("pre", { class: "src diff" });
  look.code.forEach((text, i) => pre.append(codeLine(" ", look.line + i, text)));
  return pre;
}

/* ---------------------------------------------------------------- the pages */
function pageChange() {
  const way = (icon, title, text, apply) => h("div", { class: "card" }, h("div", { class: "tour-icon" }, icon), h("h3", null, title), h("p", { class: "small" }, inline(text)), apply ? applyBadge(apply) : null);
  return h("div", { class: "page" },
    h("h1", null, "How do I change\u2026?"),
    h("div", { class: "plain" },
      h("p", null, inline("Each recipe shows the exact line to find, what to turn it into, and what to do next. The lines are read from the code when this page is built.")),
      h("p", null, inline("First, one idea that saves hours. Much of this game is **generated**: builder scripts in `Editor/` write the prefabs, scenes and settings files. So there are three places a change can live."))),
    h("div", { class: "pipeline", "aria-label": "Builder code writes generated files, which the game reads" },
      h("div", { class: "card" }, h("b", null, "Code"), h("span", { class: "small muted" }, "your .cs files")), h("div", { class: "pipe" }),
      h("div", { class: "card" }, h("b", null, "Build Everything"), h("span", { class: "small muted" }, "copies numbers out")), h("div", { class: "pipe" }),
      h("div", { class: "card" }, h("b", null, "Generated files"), h("span", { class: "small muted" }, "prefabs, scenes, settings")), h("div", { class: "pipe" }),
      h("div", { class: "card" }, h("b", null, "The game"), h("span", { class: "small muted" }, "reads both"))),
    h("div", { class: "grid" },
      way("\uD83D\uDCDD", "Plain code", "A rule or a `const` that the game reads straight from the script. " + APPLY.code.then, "code"),
      way("\uD83C\uDFED", "A number that was copied", "A value on a prefab, scene or settings file. Changing the script is not enough: the old copy stays until it is built again.", "rebuild"),
      way("\u270F\uFE0F", "Typed into Unity's Inspector", "Works at once, which is handy for trying numbers. The next build **writes over it**, so it is never the place for a change you want to keep.")),
    HOW.groups.map(g => section([g.icon, " ", g.title], h("div", { class: "grid" }, HOW.recipes.filter(r => r.group === g.id).map(r =>
      h("a", { class: "card recipe-card", href: recipeHref(r.id) }, h("h3", null, r.title), h("p", { class: "muted small" }, inline(r.want)), applyBadge(applyOf(r))))))),
    section("More", h("div", { class: "grid" },
      h("a", { class: "card", href: "#/dials" }, h("div", { class: "tour-icon" }, "\uD83C\uDF9B\uFE0F"), h("h3", null, "Every number, and where it lives"), h("p", { class: "muted small" }, `${HOW.dials.reduce((n, t) => n + t.rows.length, 0)} settings with their values right now.`)),
      h("a", { class: "card", href: "#/challenge" }, h("div", { class: "tour-icon" }, "\uD83C\uDFAF"), h("h3", null, "The change-it challenge"), h("p", { class: "muted small" }, "What would you change to\u2026? Questions with tempting wrong answers.")))));
}

function pageRecipe(id) {
  const at = HOW.recipes.findIndex(r => r.id === id);
  if (at < 0) return pageChange();
  const r = HOW.recipes[at], group = HOW.groups.find(g => g.id === r.group);
  const ways = r.ways.map((w, k) => h("div", { class: "card way" },
    h("h3", null, r.ways.length > 1 ? `Way ${k + 1}: ` : "", w.name, " ", applyBadge(w.apply)),
    h("p", null, inline(w.why)),
    h("ol", { class: "steps" },
      w.edits.map(e => h("li", null, h("p", null, "Open ", fileRef(e.f, e.file, e.line), !e.diff.some(d => d[0] === "-") ? ". Add the green line(s):" : !e.diff.some(d => d[0] === "+") ? ". Take out the red line(s):" : ". Change the red line(s) into the green one(s):"), diffBlock(e))),
      h("li", null, h("p", null, inline(APPLY[w.apply].then))))));
  const steps = r.steps ? h("div", { class: "card way" }, h("h3", null, "Steps ", applyBadge(r.apply)), h("ol", { class: "steps" }, r.steps.map(x => h("li", null, h("p", null, inline(x))))),
    r.look.map(l => [h("p", { class: "small muted" }, "What it looks like, in ", fileRef(l.f, l.file, l.line), ":"), lookBlock(l)])) : null;
  const near = k => HOW.recipes[at + k];
  return h("div", { class: "page" },
    crumbs(link("#/change", "Change it"), h("span", null, group.title), h("span", null, r.title)),
    h("h1", null, r.title),
    h("div", { class: "analogy plain" }, h("b", null, "You want: "), inline(r.want)),
    r.stale ? h("p", null, badge("careful", "warn"), " The code has moved since this recipe was written. Check the lines before following it.") : null,
    ways, steps,
    r.inspector ? h("div", { class: "card" }, h("h4", null, "Just to try it in Unity"), h("p", null, inline(r.inspector))) : null,
    r.watch ? h("div", { class: "card watch" }, h("h4", null, "Watch out"), h("ul", null, r.watch.map(x => h("li", null, inline(x))))) : null,
    r.test ? h("p", null, h("b", null, "Check it worked: "), inline(r.test)) : null,
    r.see.length ? h("div", null, h("p", { class: "small muted" }, "The methods behind it:"), h("div", { class: "chips" }, r.see.map(i => memberChip(i, true)))) : null,
    h("div", { class: "pager" },
      near(-1) ? h("a", { class: "btn", href: recipeHref(near(-1).id) }, "\u2190 " + near(-1).title) : null,
      near(1) ? h("a", { class: "btn", href: recipeHref(near(1).id) }, near(1).title + " \u2192") : null));
}

function pageDials() {
  const rows = [];
  const tables = HOW.dials.map(t => {
    const body = h("tbody", null, t.rows.map(([name, value, meaning, line]) => {
      const tr = h("tr", null, h("td", null, h("code", { class: "no-gloss" }, name)), h("td", null, h("code", { class: "no-gloss" }, value)), h("td", null, meaning));
      rows.push({ tr, text: (name + " " + meaning + " " + t.title + " " + t.file).toLowerCase() });
      return tr;
    }));
    const box = h("section", null, h("h2", null, t.title, " ", applyBadge(t.apply)),
      h("p", { class: "small" }, "In ", fileRef(t.f, t.file), t.apply === "rebuild" ? ". Change it there, then Build Everything." : ". Change it there and press Play."),
      h("div", { class: "card table-wrap" }, h("table", { class: "data" }, h("thead", null, h("tr", null, h("th", null, "Name in the code"), h("th", null, "Now"), h("th", null, "What it does"))), body)));
    return { box, body };
  });
  const none = h("p", { class: "muted hidden" }, "Nothing matches. Try a simpler word, like \u2018storm\u2019 or \u2018health\u2019.");
  const filter = h("input", { class: "filter", type: "search", placeholder: "Filter: storm, health, speed\u2026", "aria-label": "Filter settings" });
  filter.addEventListener("input", () => {
    const words = filter.value.trim().toLowerCase().split(/\s+/).filter(Boolean);
    for (const r of rows) r.tr.classList.toggle("hidden", !words.every(w => r.text.includes(w)));
    for (const t of tables) t.box.classList.toggle("hidden", !$$("tr:not(.hidden)", t.body).length);
    none.classList.toggle("hidden", rows.some(r => !r.tr.classList.contains("hidden")));
  });
  return h("div", { class: "page" },
    crumbs(link("#/change", "Change it"), h("span", null, "Every number")),
    h("h1", null, "Every number, and where it lives"),
    h("p", { class: "muted" }, inline("The values are read from the code when this page is built. A card's numbers are inside its own class in `Endless/Cards/`, and a boss's attacks inside its own script in `Endless/Bosses/`.")),
    h("p", null, filter), none, tables.map(t => t.box));
}

function pageChallenge() {
  const score = h("p", { class: "score", "aria-live": "polite" });
  const total = HOW.quiz.reduce((n, g) => n + g.questions.length, 0);
  let right = 0, answered = 0, number = 0;
  const tell = ok => {
    if (ok) right++;
    answered++;
    score.textContent = answered < total ? `${right} right out of ${answered} answered (${total} in all).` : `Done: ${right} of ${total} right.`;
  };
  score.textContent = `${total} questions.`;
  return h("div", { class: "page" },
    crumbs(link("#/change", "Change it"), h("span", null, "Challenge")),
    h("h1", null, "The change-it challenge"),
    h("p", { class: "muted" }, "You want something to be different. What would you change? Several answers will sound right; only one works."),
    score,
    HOW.quiz.map(g => section(g.title, h("div", { class: "card" }, g.questions.map(q => quizBlock(q, ++number, tell))))),
    h("div", { class: "chips" }, h("button", { class: "btn primary", onclick: () => { render(); window.scrollTo(0, 0); } }, "Start again with a new order")));
}
