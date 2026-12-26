"""The "how do I change it" pages: finds each recipe's lines in the code, reads the current values of
every dial, and (try_recipes) applies the changes to a copy of the code to prove they compile."""
from __future__ import annotations

import difflib
import glob
import json
import os
import re
import shutil
import subprocess
import tempfile
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent.parent
SCRIPTS = ROOT / "Assets" / "_Game" / "Scripts"


def read_lines(path: Path) -> list:
    return path.read_text(encoding="utf-8-sig").split("\n")


def indent_of(line: str) -> str:
    return line[:len(line) - len(line.lstrip())]


def locate(lines: list, find: str):
    """Where a recipe's text is: (first line, line after) or a reason why it cannot be said."""
    wanted = find.split("\n")
    if len(wanted) == 1:
        hits = [i for i, line in enumerate(lines) if find in line]
    else:
        stripped = [w.strip() for w in wanted]
        hits = [i for i in range(len(lines) - len(wanted) + 1) if [x.strip() for x in lines[i:i + len(wanted)]] == stripped]
    if len(hits) != 1:
        return None, "not found" if not hits else f"found {len(hits)} times"
    return (hits[0], hits[0] + len(wanted)), ""


def changed(lines: list, span, find: str, to: str) -> list:
    """The lines that replace lines[span]."""
    first = lines[span[0]]
    pad = indent_of(first)
    if "\n" in find:
        return [pad + t if t.strip() else "" for t in to.split("\n")]
    new = first.replace(find, to.replace("\n", "\n" + pad))
    return [t.rstrip() for t in new.split("\n")]


def dedent(block: list) -> list:
    pads = [len(indent_of(x)) for x in block if x.strip()]
    cut = min(pads) if pads else 0
    return [x[cut:] for x in block]


def as_diff(before: list, after: list) -> list:
    """[sign, text] pairs: " " kept, "-" taken out, "+" put in."""
    out = []
    matcher = difflib.SequenceMatcher(None, [x.strip() for x in before], [x.strip() for x in after], autojunk=False)
    for tag, i1, i2, j1, j2 in matcher.get_opcodes():
        if tag == "equal":
            out += [[" ", x] for x in after[j1:j2]]
        else:
            out += [["-", x] for x in before[i1:i2]] + [["+", x] for x in after[j1:j2]]
    return out


# ------------------------------------------------------------------------------------ dials

def dial_values(path: Path, kind: str) -> dict:
    """{name: (value as written, line number)}; the first mention of a name wins."""
    found: dict = {}
    for number, line in enumerate(read_lines(path), 1):
        code = line.split("//")[0]
        pairs = []
        if kind == "const":
            m = re.search(r"\bconst\s+(?:float|int|bool|string)\s+(.+?);", code)
            if m:
                pairs = re.findall(r"(\w+)\s*=\s*([^,]+?)\s*(?=,\s*\w+\s*=|$)", m[1])
        elif kind == "serialized":
            m = re.search(r"\[SerializeField\].*?\bprivate\s+(?:float|int|bool)\s+(\w+)\s*=\s*(.+?);", code)
            pairs = [m.groups()] if m else []
        elif kind == "field":
            m = re.match(r"\s*public\s+(?:float|int|bool|float\[\]|int\[\])\s+(\w+)\s*=\s*(.+?);", code)
            pairs = [m.groups()] if m else []
        elif kind == "asset":
            m = re.match(r"\s*asset\.(\w+)\s*=\s*(.+?);", code)
            pairs = [m.groups()] if m else []
        for name, value in pairs:
            found.setdefault(name, (re.sub(r"(?<=\d)f\b", "", value.strip()).strip("{} "), number))
    return found


# ------------------------------------------------------------------------------------ the page's data

def build(content, challenge, names, file_index: dict, check_links) -> tuple:
    """(data for the page, problems)."""
    problems: list = []
    recipes = []
    for r in content.RECIPES:
        stale = False
        ways = []
        for way in r.get("ways", []):
            edits = []
            for e in way["edits"]:
                path = SCRIPTS / e["file"]
                if not path.exists():
                    problems.append(f"recipe {r['id']}: no file {e['file']}")
                    stale = True
                    continue
                lines = read_lines(path)
                span, why = locate(lines, e["find"])
                if span is None:
                    problems.append(f"recipe {r['id']}: in {e['file']}, {why}: {e['find'].splitlines()[0][:70]}")
                    stale = True
                    continue
                before = lines[span[0]:span[1]]
                after = changed(lines, span, e["find"], e["to"])
                both = dedent(before + after)
                edits.append({"file": e["file"], "f": file_index.get(e["file"]), "line": span[0] + 1,
                              "diff": as_diff(both[:len(before)], both[len(before):])})
            ways.append({"name": way["name"], "apply": way["apply"], "why": way["why"], "edits": edits})
        looks = []
        for look in r.get("look", []):
            lines = read_lines(SCRIPTS / look["file"])
            span, why = locate(lines, look["find"])
            if span is None:
                problems.append(f"recipe {r['id']}: in {look['file']}, {why}: {look['find'][:70]}")
                stale = True
                continue
            block = dedent(lines[span[0]:span[0] + look["lines"]])
            looks.append({"file": look["file"], "f": file_index.get(look["file"]), "line": span[0] + 1, "code": block})
        see = []
        for ref in r.get("see", []):
            found = names.member(ref)
            if found is None:
                problems.append(f"recipe {r['id']}: no method called {ref}")
            else:
                see.append(found)
        for text in [r["want"], r.get("inspector", ""), r.get("test", "")] + r.get("watch", []) + r.get("steps", []):
            check_links(text, f"recipe {r['id']}")
        entry = {k: r[k] for k in ("id", "group", "title", "want", "inspector", "watch", "test", "steps", "apply") if k in r}
        entry.update(ways=ways, look=looks, see=see)
        if stale:
            entry["stale"] = 1
        recipes.append(entry)

    dials = []
    for table in content.DIALS:
        path = SCRIPTS / table["file"]
        values = dial_values(path, table["kind"]) if path.exists() else {}
        rows = []
        for name, meaning in table["names"].items():
            if name not in values:
                problems.append(f"dial {table['file']}: no {name}")
                continue
            value, line = values[name]
            rows.append([name, value, meaning, line])
        dials.append({"title": table["title"], "file": table["file"], "f": file_index.get(table["file"]),
                      "apply": table["apply"], "rows": rows})
    groups = content.GROUPS
    unknown = sorted({r["group"] for r in content.RECIPES} - {g["id"] for g in groups})
    if unknown:
        problems.append(f"recipes: no group called {unknown}")
    known = {r["id"] for r in content.RECIPES}
    quiz = []
    for title, questions in challenge:
        out = []
        for question, options, why, recipe in questions:
            if recipe not in known:
                problems.append(f"challenge: no recipe called {recipe}")
            for text in [question, why] + options:
                check_links(text, "challenge")
            out.append({"q": question, "options": options, "answer": 0, "why": why, "recipe": recipe})
        quiz.append({"title": title, "questions": out})
    return {"groups": groups, "recipes": recipes, "dials": dials, "quiz": quiz}, problems


# ------------------------------------------------------------------------------------ do they compile?

def try_recipes(content, build_analyzer) -> bool:
    """Applies every recipe's "to" text to a copy of the code and compiles it with the real compiler."""
    responses = glob.glob(str(ROOT / "Library/Bee/artifacts/*/Assembly-CSharp-Editor.rsp"))
    rsp = Path(max(responses, key=os.path.getmtime))
    ways = [(r["id"], way["name"], way["edits"]) for r in content.RECIPES for way in r.get("ways", [])]
    ok = True
    with tempfile.TemporaryDirectory(prefix="code-tour-try-") as tmp:
        tmp = Path(tmp)
        exe, env = build_analyzer(tmp / "tool")
        # the response file's relative paths are relative to the real project, not to the copy
        absolute = []
        for line in rsp.read_text(encoding="utf-8").split("\n"):
            if line.startswith("-r:"):
                p = line[3:].strip().strip('"')
                line = f'-r:"{p if Path(p).is_absolute() else ROOT / p}"'
            absolute.append(line)
        (tmp / "copy.rsp").write_text("\n".join(absolute), encoding="utf-8")

        round_number = 0
        while ways:
            round_number += 1
            project = tmp / f"round{round_number}"
            shutil.copytree(SCRIPTS, project / "Assets" / "_Game" / "Scripts")
            later, applied = [], []
            for rid, name, edits in ways:
                originals: dict = {}
                fits = True
                for e in edits:
                    path = project / "Assets" / "_Game" / "Scripts" / e["file"]
                    lines = read_lines(path)
                    span, _ = locate(lines, e["find"])
                    if span is None:
                        fits = False
                        break
                    originals.setdefault(path, "\n".join(lines))
                    lines[span[0]:span[1]] = changed(lines, span, e["find"], e["to"])
                    path.write_text("\n".join(lines), encoding="utf-8")
                if fits:
                    applied.append(f"{rid} ({name})")
                else:
                    for path, text in originals.items():
                        path.write_text(text, encoding="utf-8")
                    later.append((rid, name, edits))
            if not applied:
                print("could not apply: " + ", ".join(f"{rid} ({name})" for rid, name, _ in later))
                return False
            ran = subprocess.run([str(exe), str(project), str(tmp / "copy.rsp"), str(tmp / "out.json")],
                                 capture_output=True, text=True, env=env)
            summary = ran.stdout.strip().split("\n")
            print(f"round {round_number}: {len(applied)} changes applied: " + (summary[0] if summary else ran.stderr[-500:]))
            if ran.returncode or "errors=0" not in summary[0] or "missingRefs=0" not in summary[0]:
                print("\n".join(summary[1:16]))
                print("  applied: " + ", ".join(applied))
                ok = False
            ways = later
    return ok
