#!/usr/bin/env python3
"""Builds shadow-strike-code-tour.html from the game's code and the plain-English notes.

    python docs/code-tour/build.py              analyse the code, check the notes, write the page
    python docs/code-tour/build.py --check      only report what is missing, wrong or out of date
    python docs/code-tour/build.py --accept     the explanations have been brought up to date
    python docs/code-tour/build.py --try-recipes   apply every recipe to a copy of the code and compile it
    python docs/code-tour/build.py --analysis x.json   reuse an earlier analysis

The code is read with the real C# compiler (Roslyn, shipped inside the .NET SDK), using the
response file Unity wrote the last time it compiled the project. Nothing is downloaded and
nothing under Assets/ is touched.

notes/seen.json remembers what each method looked like when it was explained. A method whose code
has changed since is reported, and its page says so, until --accept records the new code.
"""
from __future__ import annotations

import argparse
import datetime
import glob
import hashlib
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile
from collections import defaultdict
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent.parent
OUT = HERE / "shadow-strike-code-tour.html"

sys.path.insert(0, str(HERE / "content"))
sys.path.insert(0, str(HERE))
sys.dont_write_bytecode = True  # no __pycache__ folders left in the repository
SEEN = HERE / "notes" / "seen.json"

# ------------------------------------------------------------------------------------ analysis

def build_analyzer(work: Path):
    """Compiles the analyser in `work`; returns (its program, the environment to run it in)."""
    listed = subprocess.run(["dotnet", "--list-sdks"], capture_output=True, text=True).stdout.split("\n")
    versions = [line.split(" ")[0] for line in listed if line.strip()]
    if not versions:
        sys.exit("The .NET SDK is needed (dotnet --list-sdks found nothing).")
    sdk = next((v for v in versions if v.startswith("8.")), versions[-1])
    framework = f"net{sdk.split('.')[0]}.0"

    work.mkdir(parents=True, exist_ok=True)
    for name in ("Program.cs", "Analyzer.csproj"):
        shutil.copy(HERE / "analyzer" / name, work / name)
    (work / "global.json").write_text(json.dumps({"sdk": {"version": sdk, "rollForward": "disable"}}))
    env = dict(os.environ, DOTNET_CLI_TELEMETRY_OPTOUT="1", DOTNET_NOLOGO="1")
    built = subprocess.run(["dotnet", "build", "-c", "Release", "-o", "out", f"-p:TargetFramework={framework}"],
                           cwd=work, env=env, capture_output=True, text=True)
    if built.returncode:
        sys.exit("The analyser did not build:\n" + built.stdout[-3000:])
    return work / "out" / ("Analyzer.exe" if os.name == "nt" else "Analyzer"), env


def run_analyzer(work: Path) -> dict:
    responses = glob.glob(str(ROOT / "Library/Bee/artifacts/*/Assembly-CSharp-Editor.rsp"))
    if not responses:
        sys.exit("No Unity compiler response file found. Open the project in Unity once, then run this again.")
    rsp = max(responses, key=os.path.getmtime)
    exe, env = build_analyzer(work)
    out = work / "analysis.json"
    ran = subprocess.run([str(exe), str(ROOT), rsp, str(out)], capture_output=True, text=True, env=env)
    print(ran.stdout.strip())
    if ran.returncode:
        sys.exit(ran.stderr)
    return json.loads(out.read_text(encoding="utf-8"))

# ------------------------------------------------------------------------------------ notes

def parse_notes() -> dict:
    """{file: {"about": str, "types": {display: {"about": [lines], "analogy": str, "fields": {}, "members": [(key, text)]}}}}"""
    files: dict = {}
    for path in sorted((HERE / "notes").glob("*.txt")):
        current = section = entry = None
        for number, raw in enumerate(path.read_text(encoding="utf-8").split("\n"), 1):
            line = raw.rstrip()
            where = f"{path.name}:{number}"
            if line.startswith("@@ "):
                current = files.setdefault(line[3:].strip(), {"about": "", "types": {}})
                section = entry = None
            elif line.startswith("@ "):
                current["about"] = line[2:].strip()
            elif line.startswith("## "):
                section = current["types"].setdefault(line[3:].strip(), {"about": [], "analogy": "", "fields": {}, "members": []})
                entry = None
            elif section is None:
                if line.strip():
                    print(f"  ! text outside a type section at {where}: {line[:60]}")
            elif line.startswith("~ "):
                section["analogy"] = line[2:].strip()
                entry = None
            elif line.startswith("* "):
                name, _, text = line[2:].partition(": ")
                section["fields"][name.strip()] = text.strip()
                entry = ("field", name.strip())
            elif line.startswith("- "):
                key, sep, text = line[2:].partition(": ")
                if not sep:
                    print(f"  ! member note without a colon at {where}: {line[:60]}")
                section["members"].append([key.strip(), text.strip(), where])
                entry = ("member", len(section["members"]) - 1)
            elif line.startswith("  ") and entry:
                if entry[0] == "member":
                    section["members"][entry[1]][1] += "\n" + line.strip()
                else:
                    section["fields"][entry[1]] += "\n" + line.strip()
            else:
                if line.strip() or section["about"]:
                    section["about"].append(line)
                entry = None
    return files


def match_notes(data: dict, notes: dict):
    types = {t["id"]: t for t in data["types"]}
    members = {m["id"]: m for m in data["members"]}
    by_file_display = {}
    for t in data["types"]:
        for f in [t["file"]] + t["partialFiles"]:
            by_file_display[(f, t["display"])] = t["id"]

    type_about = defaultdict(list)
    type_analogy, field_notes, member_notes, file_about, problems = {}, {}, {}, {}, []
    noted_types = set()

    for file, block in notes.items():
        if not any(f["path"] == file for f in data["files"]):
            problems.append(f"notes for a file that is not there: {file}")
            continue
        file_about[file] = block["about"]
        for display, section in block["types"].items():
            tid = by_file_display.get((file, display))
            if tid is None:
                problems.append(f"{file}: no type called {display}")
                continue
            t = types[tid]
            text = "\n".join(section["about"]).strip()
            if text:
                type_about[tid].append((file, text))
                noted_types.add(tid)
            if section["analogy"]:
                type_analogy[tid] = section["analogy"]
            known_fields = {f["name"] for f in t["fields"]} | {f["name"] for f in t["events"]} | {members[i]["name"] for i in t["members"]}
            for name, note in section["fields"].items():
                if name not in known_fields:
                    problems.append(f"{file} {display}: no field called {name}")
                field_notes[(tid, name)] = note

            mine = [members[i] for i in t["members"] if members[i]["file"] == file]
            used = set()
            for key, note, where in section["members"]:
                hit = None
                if "/" in key:
                    outer, inner = key.split("/", 1)
                    for m in mine:
                        if m["kind"] == "local" and m["name"] == inner and m["id"] not in used and members[m["parent"]]["name"] in (outer, display.split(".")[-1]):
                            hit = m
                            break
                else:
                    for m in mine:
                        if m["id"] in used or m["kind"] == "local":
                            continue
                        constructs = m["kind"] == "constructor" and key in ("ctor", display.split(".")[-1])
                        if constructs or (m["kind"] != "constructor" and m["name"] == key):
                            hit = m
                            break
                if hit is None:
                    problems.append(f"{where} {display}: no method left to take the note '{key}'")
                    continue
                used.add(hit["id"])
                member_notes[hit["id"]] = note

    missing = [m for m in data["members"] if m["id"] not in member_notes]
    missing_types = [t for t in data["types"] if t["id"] not in noted_types]
    return type_about, type_analogy, field_notes, member_notes, file_about, problems, missing, missing_types

# ------------------------------------------------------------------------------------ explanations gone old

def fingerprints(data: dict) -> list:
    """For each member, in order: (a key that survives edits elsewhere, a fingerprint of its code without comments)."""
    types = {t["id"]: t for t in data["types"]}
    seen: dict = defaultdict(int)
    out = []
    for m in data["members"]:
        base = f"{m['file']}|{types[m['type']]['display']}|{m['name']}"
        seen[base] += 1
        code = re.sub(r"\s+", " ", re.sub(r"//[^\n]*", "", m["source"])).strip()
        out.append((f"{base}|{seen[base]}", hashlib.sha1(code.encode("utf-8")).hexdigest()[:10]))
    return out


def changed_since_explained(data: dict) -> set:
    """Indices of the members whose code is not what it was when the explanations were last accepted."""
    if not SEEN.exists():
        return set()
    was = json.loads(SEEN.read_text(encoding="utf-8"))
    return {i for i, (key, now) in enumerate(fingerprints(data)) if key in was and was[key] != now}


# ------------------------------------------------------------------------------------ names used by tours and links

class Names:
    def __init__(self, data):
        self.types = data["types"]
        self.members = data["members"]
        self.type_index = {t["id"]: i for i, t in enumerate(self.types)}
        self.member_index = {m["id"]: i for i, m in enumerate(self.members)}
        self.by_type_name = defaultdict(list)
        for i, t in enumerate(self.types):
            self.by_type_name[t["display"]].append(i)
            if t["name"] != t["display"]:
                self.by_type_name[t["name"]].append(i)
        self.by_member = defaultdict(list)
        for i, m in enumerate(self.members):
            t = self.types[self.type_index[m["type"]]]
            for tn in {t["display"], t["name"]}:
                self.by_member[f"{tn}.{m['name']}"].append(i)

    def type(self, name):
        hits = self.by_type_name.get(name)
        return hits[0] if hits else None

    def member(self, name):
        nth = 1
        if "#" in name:
            name, n = name.split("#")
            nth = int(n)
        hits = self.by_member.get(name)
        return hits[nth - 1] if hits and len(hits) >= nth else None

    def link(self, token):
        """[[Type]] or [[Type.Member]] -> ('t', i) or ('m', i) or None."""
        t = self.type(token)
        if t is not None:
            return ("t", t)
        m = self.member(token)
        if m is not None:
            return ("m", m)
        return None

# ------------------------------------------------------------------------------------ assembly


def assemble(data, notes_result, content, glossary):
    type_about, type_analogy, field_notes, member_notes, file_about, *_ = notes_result
    names = Names(data)
    types, members = data["types"], data["members"]
    ti, mi = names.type_index, names.member_index

    broken = []

    def check_links(text, where):
        for token in re.findall(r"\[\[([^\]]+)\]\]", text):
            if names.link(token) is None:
                broken.append(f"{where}: [[{token}]]")

    folders = []
    folder_of = {}
    for f in data["files"]:
        folder = "/".join(f["path"].split("/")[:-1])
        folder_of[f["path"]] = folder
    for key, info in content.FOLDERS.items():
        folders.append({"k": key, "title": info["title"], "about": info["about"], "icon": info.get("icon", ""), "files": []})
    findex = {f["k"]: i for i, f in enumerate(folders)}
    unknown = sorted({fo for fo in folder_of.values() if fo not in findex})
    if unknown:
        sys.exit(f"Folders without a description in content/tours.py FOLDERS: {unknown}")

    files = []
    file_index = {}
    for f in data["files"]:
        path = f["path"]
        file_index[path] = len(files)
        folders[findex[folder_of[path]]]["files"].append(len(files))
        files.append({"p": path, "f": findex[folder_of[path]], "lines": f["lines"], "about": file_about.get(path, ""), "types": []})
    for t_i, t in enumerate(types):
        files[file_index[t["file"]]]["types"].append(t_i)
        for extra in t["partialFiles"]:
            files[file_index[extra]]["types"].append(t_i)

    events, event_index = [], {}
    for t_i, t in enumerate(types):
        for e in t["events"]:
            event_index[e["id"]] = len(events)
            events.append({"n": e["name"], "t": t_i, "type": e["type"], "note": field_notes.get((t["id"], e["name"]), ""),
                           "doc": e["doc"] or "", "raisedBy": [], "heardBy": []})

    out_members = []
    for i, m in enumerate(members):
        ids = lambda lst: [mi[x] for x in lst if x in mi]
        evs = lambda lst: [event_index[x] for x in lst if x in event_index]
        o = {"n": m["name"], "t": ti[m["type"]], "k": m["kind"], "sig": m["signature"], "f": file_index[m["file"]],
             "l": m["line"], "e": m["endLine"], "note": member_notes.get(m["id"], ""), "doc": m["doc"] or "",
             "src": m["source"], "calls": ids(m["calls"]), "refs": ids(m["refs"]), "props": ids(m["props"]),
             "raises": evs(m["raises"]), "subs": evs(m["subscribes"]), "unsubs": evs(m["unsubscribes"]),
             "ext": m["externals"], "acc": m["access"], "ret": m["returns"] or ""}
        if m["isUnityMessage"]:
            o["unity"] = 1
        if m["isCoroutine"]:
            o["co"] = 1
        for flag, short in (("isStatic", "st"), ("isAbstract", "abs"), ("isVirtual", "virt")):
            if m[flag]:
                o[short] = 1
        if m["overrides_"]:
            o["ovn"] = m["overrides_"].replace("external:", "") if m["overrides_"].startswith("external:") else ""
            if m["overrides_"] in mi:
                o["ov"] = mi[m["overrides_"]]
        if m["implements_"]:
            o["impl"] = ids(m["implements_"])
        if m["menu"]:
            o["menu"] = m["menu"]
        if m["parent"]:
            o["parent"] = mi[m["parent"]]
        if m["creates"]:
            o["news"] = [ti[x] for x in m["creates"] if x in ti]
        check_links(o["note"], f"note of {m['id']}")
        out_members.append(o)

    # Which method each subscription hands to which announcement.
    named = defaultdict(list)
    for i, m in enumerate(members):
        named[(m["type"], m["name"])].append(i)
    for e in events:
        e["handlers"] = []
    for m in members:
        for event_id in m["subscribes"]:
            e = event_index.get(event_id)
            if e is None:
                continue
            for handler in re.findall(rf"\b{re.escape(events[e]['n'])}\s*\+=\s*([A-Za-z_]\w*)\s*;", m["source"]):
                for i in named.get((m["type"], handler), []):
                    if i not in events[e]["handlers"]:
                        events[e]["handlers"].append(i)
                    heard = out_members[i].setdefault("hears", [])
                    if e not in heard:
                        heard.append(e)
    # An announcement without words of its own borrows those of its Raise method.
    for e in events:
        if not e["note"]:
            for i in named.get((types[e["t"]]["id"], "Raise" + e["n"][2:]), []):
                e["note"] = out_members[i]["note"]

    # The other direction of every link.
    for i, o in enumerate(out_members):
        for c in o["calls"]:
            out_members[c].setdefault("by", []).append(i)
        for c in o["refs"]:
            out_members[c].setdefault("refBy", []).append(i)
        for c in o["props"]:
            out_members[c].setdefault("readBy", []).append(i)
        for e in o["raises"]:
            events[e]["raisedBy"].append(i)
        for e in o["subs"]:
            events[e]["heardBy"].append(i)
        if "ov" in o:
            out_members[o["ov"]].setdefault("ovBy", []).append(i)
        for base in o.get("impl", []):
            out_members[base].setdefault("implBy", []).append(i)

    out_types = []
    for t_i, t in enumerate(types):
        about = type_about.get(t["id"], [])
        text = "\n\n".join(x[1] for x in sorted(about, key=lambda x: x[0] != t["file"]))
        check_links(text, f"about {t['id']}")
        fields = []
        for f in t["fields"]:
            fields.append([f["name"], f["type"] or "", f["kind"], field_notes.get((t["id"], f["name"]), ""), f["line"],
                           f["doc"] or "", f["initializer"] or ""])
        o = {"n": t["display"], "k": t["kind"], "ns": t["ns"].replace("ShadowStrike.", ""), "f": file_index[t["file"]], "l": t["line"], "e": t["endLine"],
             "mods": t["modifiers"], "about": text, "analogy": type_analogy.get(t["id"], ""), "doc": t["doc"] or "",
             "base": t["baseName"] or "", "ifaces": t["interfaces"], "fields": fields,
             "events": [event_index[e["id"]] for e in t["events"] if e["id"] in event_index],
             "members": sorted((mi[x] for x in t["members"]), key=lambda i: data["members"][i]["file"] != t["file"]),
             "deps": [[ti[k], v] for k, v in t["deps"].items() if k in ti]}
        if t["baseId"] in ti:
            o["baseT"] = ti[t["baseId"]]
        o["ifaceT"] = [ti[x] for x in t["interfaceIds"] if x in ti]
        if t["nestedIn"] in ti:
            o["in"] = ti[t["nestedIn"]]
        if t["isMono"]:
            o["mono"] = 1
        if t["isScriptable"]:
            o["so"] = 1
        if len(t["partialFiles"]):
            o["more"] = [file_index[p] for p in t["partialFiles"]]
        out_types.append(o)
    for t_i, o in enumerate(out_types):
        for d, n in o["deps"]:
            out_types[d].setdefault("usedBy", []).append([t_i, n])
        if "baseT" in o:
            out_types[o["baseT"]].setdefault("subs", []).append(t_i)
        for i in o["ifaceT"]:
            out_types[i].setdefault("impls", []).append(t_i)

    # ---- tours, checked against the code
    tours = []
    for tour in content.TOURS:
        actors = {}
        for key, actor in tour["actors"].items():
            label, sub, col, row = actor[:4]
            target = actor[4] if len(actor) > 4 else None
            entry = {"label": label, "sub": sub, "x": col, "y": row}
            if target:
                hit = names.link(target)
                if hit is None:
                    broken.append(f"tour {tour['id']} actor {key}: {target}")
                else:
                    entry["go"] = hit
            actors[key] = entry
        steps = []
        for n, step in enumerate(tour["steps"], 1):
            code = []
            for ref in step.get("code", []):
                m = names.member(ref)
                if m is None:
                    broken.append(f"tour {tour['id']} step {n}: {ref}")
                else:
                    code.append(m)
            arrows = []
            for arrow in step.get("arrows", []):
                a, b = arrow[0], arrow[1]
                if a not in actors or b not in actors:
                    broken.append(f"tour {tour['id']} step {n}: arrow {a}->{b}")
                arrows.append([a, b, arrow[2] if len(arrow) > 2 else ""])
            check_links(step["text"], f"tour {tour['id']} step {n}")
            for k in step.get("lit", []):
                if k not in actors:
                    broken.append(f"tour {tour['id']} step {n}: lit {k}")
            steps.append({"title": step["title"], "text": step["text"], "arrows": arrows, "code": code, "lit": step.get("lit", [])})
        tours.append({"id": tour["id"], "group": tour["group"], "title": tour["title"], "icon": tour["icon"],
                      "blurb": tour["blurb"], "actors": actors, "steps": steps, "quiz": tour.get("quiz", [])})

    tour_ids = {t["id"] for t in tours}

    def topic(node):
        out = {"label": node["label"], "note": node.get("note", "")}
        if "tour" in node:
            if node["tour"] not in tour_ids:
                broken.append(f"map: no tour {node['tour']}")
            out["tour"] = node["tour"]
        if "go" in node:
            hit = names.link(node["go"])
            if hit is None:
                broken.append(f"map: {node['go']}")
            else:
                out["go"] = hit
        if "kids" in node:
            out["kids"] = [topic(k) for k in node["kids"]]
        return out

    mechanisms = [topic(n) for n in content.MECHANISMS]
    for line in content.HOME_NOTES:
        check_links(line, "home")

    import challenge
    import howto
    import recipes
    how, how_problems = howto.build(recipes, challenge.CHALLENGE, names, {f["p"]: i for i, f in enumerate(files)}, check_links)
    broken.extend(how_problems)

    stats = {"files": len(files), "types": len(out_types), "members": len(out_members),
             "lines": sum(f["lines"] for f in files), "events": len(events)}
    return {"built": datetime.date.today().isoformat(), "stats": stats, "folders": folders, "files": files, "types": out_types,
            "members": out_members, "events": events, "tours": tours, "glossary": glossary, "mech": mechanisms,
            "home": content.HOME_NOTES, "howto": how}, broken


def parse_glossary():
    entries = []
    for line in (HERE / "content" / "glossary.txt").read_text(encoding="utf-8").split("\n"):
        if not line.strip() or line.startswith("#"):
            continue
        head, _, text = line.partition(" :: ")
        parts = [p.strip() for p in head.split("|")]
        entries.append([parts[0], parts[1:], text.strip()])
    return sorted(entries, key=lambda e: e[0].lower())


def write_page(payload):
    web = HERE / "web"
    page = (web / "template.html").read_text(encoding="utf-8")
    css = (web / "style.css").read_text(encoding="utf-8")
    js = "\n".join((web / name).read_text(encoding="utf-8") for name in ("core.js", "views.js", "map.js", "tour.js", "howto.js", "app.js"))
    blob = json.dumps(payload, ensure_ascii=False, separators=(",", ":")).replace("<", "\\u003c")
    page = page.replace("/*__CSS__*/", css).replace("/*__JS__*/", js.replace("</script", "<\\/script")).replace("__DATA__", blob)
    OUT.write_text(page, encoding="utf-8", newline="\n")
    print(f"wrote {OUT.relative_to(ROOT)}  ({OUT.stat().st_size / 1e6:.1f} MB)")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--check", action="store_true", help="only check the notes")
    ap.add_argument("--analysis", help="reuse an earlier analysis.json")
    ap.add_argument("--accept", action="store_true", help="the explanations match the code as it is now")
    ap.add_argument("--try-recipes", action="store_true", help="apply every recipe to a copy of the code and compile it")
    args = ap.parse_args()

    if args.try_recipes:
        import howto
        import recipes
        sys.exit(0 if howto.try_recipes(recipes, build_analyzer) else 1)

    if args.analysis:
        data = json.loads(Path(args.analysis).read_text(encoding="utf-8"))
    else:
        with tempfile.TemporaryDirectory(prefix="code-tour-") as tmp:
            data = run_analyzer(Path(tmp))

    notes = parse_notes()
    result = match_notes(data, notes)
    problems, missing, missing_types = result[5], result[6], result[7]
    print(f"methods: {len(data['members'])}, explained: {len(data['members']) - len(missing)}, missing: {len(missing)}")
    print(f"types: {len(data['types'])}, explained: {len(data['types']) - len(missing_types)}, missing: {len(missing_types)}")
    for p in problems:
        print("  ! " + p)
    types = {t["id"]: t for t in data["types"]}
    by_file = defaultdict(list)
    for m in missing:
        by_file[m["file"]].append(f"{types[m['type']]['display']}.{m['name']}")
    for f, ms in sorted(by_file.items()):
        print(f"  missing in {f}: {', '.join(ms)}")
    if missing_types:
        print("  missing types: " + ", ".join(f"{t['file']}:{t['display']}" for t in missing_types))

    if args.accept:
        SEEN.write_text(json.dumps(dict(fingerprints(data)), indent=0, sort_keys=True), encoding="utf-8", newline="\n")
    old = changed_since_explained(data)
    if old:
        named = [f"{types[data['members'][i]['type']]['display']}.{data['members'][i]['name']}" for i in sorted(old)]
        print(f"changed since explained: {len(old)} (read their notes, then run with --accept)\n  " + ", ".join(named))

    if args.check and not (HERE / "content" / "tours.py").exists():
        return
    import tours as content  # noqa: E402  (content/tours.py)
    payload, broken = assemble(data, result, content, parse_glossary())
    for b in broken:
        print("  ! broken link: " + b)
    if args.check:
        return
    for i in old:
        payload["members"][i]["old"] = 1
    write_page(payload)


if __name__ == "__main__":
    main()
