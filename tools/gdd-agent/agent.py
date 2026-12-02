#!/usr/bin/env python3
"""Goal-oriented coding agent for Doom Scroller (class assignment 05).

Reads the GDD, scans the codebase, finds features the GDD requires that the code lacks,
scores them, writes the code for the highest-priority buildable gap one file at a time,
re-scans after every write, and stops when every buildable requirement is met.

    python3 tools/gdd-agent/agent.py --plan          # scan + gaps + priorities, no writes
    python3 tools/gdd-agent/agent.py                 # run the loop (writes code)
    python3 tools/gdd-agent/agent.py --max-iters 5 --model sonnet
    python3 tools/gdd-agent/agent.py --via-crew      # hand the top pick to the crew instead

--via-crew: instead of writing code itself, the agent turns its top pick into a request
for the producer (tools/crew/run_crew.py), which writes a task spec and stops for Miles'
approval on the crew dashboard; the normal crew flow (build -> QA -> Miles merges) does
the rest. The feature -> spec link is kept in handoffs.json; while that spec is open the
feature shows as "with crew" and isn't picked again. One hand-off per run.

Code generation goes through Claude Code's headless mode (`claude -p`, see
tools/content-pipeline/llm.py), so it runs on the existing Claude Code login. Every run
writes a log to tools/gdd-agent/runs/<timestamp>/.
"""
from __future__ import annotations

import argparse
import datetime as dt
import json
import re
import subprocess
import sys
from dataclasses import dataclass, field
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
HERE = Path(__file__).resolve().parent
GDD = ROOT / "docs" / "gdd" / "GDD.md"
FEATURES = HERE / "features.json"
CONVENTIONS = ROOT / ".claude" / "rules" / "unity-conventions.md"
sys.path.insert(0, str(ROOT / "tools" / "content-pipeline"))

HANDOFFS = HERE / "handoffs.json"  # feature id -> crew spec it was handed to (committed)
CREW_STATE = ROOT / "tools" / "crew" / ".crew-state.json"
RUN_CREW = ROOT / "tools" / "crew" / "run_crew.py"
STATUS = HERE / ".status.json"  # live progress for the crew dashboard (git-ignored)


def status(**fields) -> None:
    """Merge fields into the live status file the dashboard reads."""
    import os
    try:
        cur = json.loads(STATUS.read_text()) if STATUS.exists() else {}
    except (OSError, json.JSONDecodeError):
        cur = {}
    cur.update(fields, pid=os.getpid(), updated=dt.datetime.now().isoformat(timespec="seconds"))
    STATUS.write_text(json.dumps(cur, indent=2))


TYPE_RE = re.compile(r"\b(?:class|struct|interface|enum|record)\s+([A-Z][A-Za-z0-9_]*)")


# ---------- 1. Read the GDD ----------

def read_gdd() -> dict[str, str]:
    """Heading -> section text (until the next heading of the same or higher level)."""
    lines = GDD.read_text().splitlines()
    sections: dict[str, str] = {}
    heads = [(i, len(m.group(1)), m.group(2).strip())
             for i, l in enumerate(lines) if (m := re.match(r"(#{1,6})\s+(.*)", l))]
    for n, (i, level, title) in enumerate(heads):
        end = next((j for j, lv, _ in heads[n + 1:] if lv <= level), len(lines))
        sections[title] = "\n".join(lines[i:end]).strip()
    return sections


def must_list_order(sections: dict[str, str]) -> dict[int, str]:
    """The numbered 'Must, in build order' items from the GDD's Semester scope."""
    text = sections.get("Semester scope", "")
    return {int(m.group(1)): m.group(2).strip() for m in re.finditer(r"^(\d+)\.\s+(.+)$", text, re.M)}


# ---------- 2. Scan the codebase ----------

@dataclass
class Scan:
    types: dict[str, set[str]] = field(default_factory=dict)   # root -> declared type names
    files: dict[str, str] = field(default_factory=dict)        # repo-relative path -> text

    def has_type(self, name: str, root: str = "Assets/Scripts") -> bool:
        if root == "Assets/Scripts":  # tests live beside scripts for this check
            return any(name in self.types.get(r, set()) for r in ("Assets/Scripts", "Assets/Tests"))
        return name in self.types.get(root, set())


def scan() -> Scan:
    s = Scan()
    for root, pattern in (("Assets/Scripts", "*.cs"), ("Assets/Tests", "*.cs"), ("Server/src", "*.cs")):
        names: set[str] = set()
        for p in (ROOT / root).rglob(pattern):
            if "/obj/" in str(p) or "/bin/" in str(p):
                continue
            text = p.read_text(errors="replace")
            s.files[str(p.relative_to(ROOT))] = text
            names |= set(TYPE_RE.findall(text))
        s.types[root] = names
    return s


def check(c: dict, path: str, sc: Scan) -> bool:
    """One 'done_when' / capability check against the scan."""
    if "type" in c:
        return sc.has_type(c["type"], c.get("root", "Assets/Scripts"))
    text = sc.files.get(path, "")
    if "absent_text" in c:
        return bool(text) and c["absent_text"] not in text
    if "text" in c:
        return c["text"] in text
    raise ValueError(f"unknown check {c}")


# ---------- 3. Gap detection ----------

@dataclass
class Gap:
    feature: dict
    step: dict
    step_index: int
    missing_needs: list[str]
    gdd_text: str
    score: float = 0.0
    why: list[str] = field(default_factory=list)
    handoff: dict | None = None  # {"spec", "status", "at"} while the crew owns it

    @property
    def buildable(self) -> bool:
        return not self.missing_needs

    @property
    def with_crew(self) -> bool:
        return bool(self.handoff) and self.handoff.get("status") != "done"


def find_gaps(cfg: dict, sections: dict[str, str], sc: Scan) -> tuple[list[Gap], list[str]]:
    """Returns (open gaps, ids of features already complete). One gap per feature: its
    first unfinished step, since steps build on each other."""
    caps = {k: check(v, "", sc) for k, v in cfg["capabilities"].items()}
    gaps, complete = [], []
    for f in cfg["features"]:
        sec = sections.get(f["gdd_section"])
        if sec is None:
            raise SystemExit(f"features.json cites GDD section '{f['gdd_section']}' which the GDD lacks")
        if not any(k.lower() in GDD.read_text().lower() for k in f["gdd_keywords"]):
            raise SystemExit(f"feature {f['id']}: none of its keywords appear in the GDD")
        todo = [(i, st) for i, st in enumerate(f["steps"])
                if not all(check(c, st["path"], sc) for c in st["done_when"])]
        if not todo:
            complete.append(f["id"])
            continue
        i, st = todo[0]
        gaps.append(Gap(f, st, i, [n for n in f["needs"] if not caps.get(n)], sec))
    return gaps, complete


# ---------- 4. Priority scoring ----------

TIER = {"must": 100, "should": 40, "stretch": 10}
SIZE = {"S": 15, "M": 5, "L": -15}


def priority_score(g: Gap, must_items: dict[int, str]) -> float:
    """Higher = build sooner.
    - GDD tier: Must >> Should >> Stretch (don't build Should/Stretch early).
    - Build order: earlier items in the GDD's Must list score higher (+3 per place).
    - Blocked: a feature whose prerequisite capability is missing can't be built now (-200).
    - Size: one agent step writes one file, so small, self-contained features are favoured.
    - Momentum: a feature already part-built gets +25 so the agent finishes what it started.
    - Player-facing features get +5 (the semester demo is the game, not the plumbing).
    """
    f = g.feature
    why = [f"tier {f['tier']} +{TIER[f['tier']]}"]
    score = TIER[f["tier"]]
    if f.get("scope"):
        bonus = 3 * (len(must_items) + 1 - f["scope"])
        score += bonus
        why.append(f"GDD build order #{f['scope']} +{bonus}")
    if g.missing_needs:
        score -= 200
        why.append(f"blocked (needs {', '.join(g.missing_needs)}) -200")
    score += SIZE[f["size"]]
    why.append(f"size {f['size']} {SIZE[f['size']]:+d}")
    if g.step_index > 0:
        score += 25
        why.append("already started +25")
    if f.get("player_facing"):
        score += 5
        why.append("player-facing +5")
    g.why = why
    return score


# ---------- 5. Code-writing step ----------

SYSTEM = (
    "You are the code-writing step of a goal-oriented coding agent for a Unity 6 C# mobile "
    "game, Doom Scroller. You write exactly one complete file that compiles against the "
    "existing code shown to you. Follow the project conventions given. Use only APIs that "
    "appear in the context files or the .NET/Unity standard library. No placeholder "
    "comments like 'TODO implement'; write the real code. Return JSON only."
)
SCHEMA = {
    "type": "object",
    "properties": {
        "path": {"type": "string"},
        "content": {"type": "string"},
        "summary": {"type": "string"},
    },
    "required": ["path", "content", "summary"],
}


def write_step(g: Gap, sc: Scan, model: str, log_dir: Path) -> Path:
    from llm import call  # tools/content-pipeline/llm.py: `claude -p` with a JSON schema

    st = g.step
    ctx = "\n\n".join(f"// ===== {p} =====\n{sc.files.get(p) or (ROOT / p).read_text()}"
                      for p in st.get("context_files", []) if (ROOT / p).exists())
    done = [s["path"] for s in g.feature["steps"][:g.step_index]]
    done_ctx = "\n\n".join(f"// ===== {p} (written earlier in this feature) =====\n{(ROOT / p).read_text()}"
                           for p in done if (ROOT / p).exists())
    prompt = (
        f"# Feature (from the GDD): {g.feature['title']}\n\n## GDD section\n{g.gdd_text}\n\n"
        f"## Project conventions\n{CONVENTIONS.read_text()}\n\n"
        f"## Your file\nWrite `{st['path']}` (step {g.step_index + 1} of {len(g.feature['steps'])}).\n"
        f"{st.get('brief', '')}\nIt is accepted when: {json.dumps(st['done_when'])}\n\n"
        f"## Existing code\n{done_ctx}\n\n{ctx}\n\n"
        f"Return the full file content for `{st['path']}`."
    )
    log_dir.mkdir(parents=True, exist_ok=True)  # created on the first write only
    (log_dir / f"prompt-{g.feature['id']}-{g.step_index + 1}.md").write_text(prompt)
    out, usage = call(SYSTEM, prompt, SCHEMA, model)
    if out["path"].strip() != st["path"]:
        print(f"  ! model returned path {out['path']!r}; writing to the planned {st['path']}")
    dest = ROOT / st["path"]
    dest.parent.mkdir(parents=True, exist_ok=True)
    dest.write_text(out["content"].rstrip() + "\n")
    (log_dir / f"reply-{g.feature['id']}-{g.step_index + 1}.json").write_text(json.dumps({**out, "usage": usage}, indent=2))
    print(f"  wrote {st['path']} ({len(out['content'].splitlines())} lines): {out['summary']}")
    return dest


def run_tests() -> str:
    """Headless EditMode tests. Unity allows one process per project, so this reports
    'editor-open' when the Editor holds the project; verify there instead."""
    proc = subprocess.run([str(ROOT / "tools" / "run-editmode-tests.sh")], cwd=ROOT,
                          capture_output=True, text=True)
    return {0: "passed", 2: "editor-open"}.get(proc.returncode, "FAILED:\n" + proc.stdout[-1500:])


# ---------- 6. The loop ----------

# ---------- 5b. Crew hand-off (--via-crew) ----------

def _spec_status(spec: str) -> str | None:
    """A handed-off spec's current status; it may have moved to docs/tasks/done/."""
    p = ROOT / spec
    if not p.exists():
        p = ROOT / "docs" / "tasks" / "done" / Path(spec).name
    if not p.exists():
        return None
    if p.parent.name == "done":
        return "done"
    m = re.search(r"\*\*Status:\*\*\s*([A-Za-z-]+)", p.read_text())
    return m.group(1).lower() if m else "todo"


def load_handoffs() -> dict[str, dict]:
    try:
        raw = json.loads(HANDOFFS.read_text())
    except (OSError, json.JSONDecodeError):
        return {}
    for h in raw.values():
        h["status"] = _spec_status(h["spec"]) or "missing"
    return raw


def crew_busy() -> bool:
    try:
        st = json.loads(CREW_STATE.read_text())
    except (OSError, json.JSONDecodeError):
        return False
    if not st.get("running"):
        return False
    try:
        import os
        os.kill(int(st.get("pid", 0)), 0)
        return True
    except (OSError, ValueError):
        return False


def crew_request(g: Gap) -> str:
    """What the producer gets: the GDD's words plus the agent's own breakdown."""
    steps = "\n".join(f"- `{st['path']}`" + (f": {st['brief']}" if st.get("brief") else "")
                      + f" (done when: {json.dumps(st['done_when'])})" for st in g.feature["steps"])
    return (f"[GDD agent hand-off] Build the GDD feature '{g.feature['title']}' "
            f"(feature id `{g.feature['id']}`, GDD tier {g.feature['tier']}, "
            f"priority score {g.score:.0f}: {'; '.join(g.why)}).\n\n"
            f"GDD section '{g.feature['gdd_section']}':\n{g.gdd_text[:2500]}\n\n"
            f"The GDD agent's scan expects these files; the feature counts as done when every "
            f"check passes, so the spec's acceptance criteria must cover them:\n{steps}\n\n"
            f"Include a manual check for Miles that exercises it in Play mode (add a Debug panel "
            f"button if setup is needed, per docs/tasks/README.md).")


def hand_off(g: Gap) -> str:
    """Runs the producer step of run_crew.py and records which spec it wrote."""
    if crew_busy():
        raise RuntimeError("the crew is already running; try again when it's idle")
    sys.stdout.flush()
    proc = subprocess.Popen([sys.executable, "-u", str(RUN_CREW), crew_request(g)], cwd=ROOT,
                            stdin=subprocess.DEVNULL, start_new_session=True)
    # The same live-state record the dashboard writes when it launches the crew, so the
    # producer shows under "Being worked on" and Stop works.
    try:
        st = json.loads(CREW_STATE.read_text()) if CREW_STATE.exists() else {}
    except json.JSONDecodeError:
        st = {}
    st.update(running=True, pid=proc.pid, agent="producer", step="", spec=None, outcome=None,
              request=f"GDD agent: {g.feature['title']}", run_dir="",
              step_started=dt.datetime.now().isoformat(timespec="seconds"))
    CREW_STATE.write_text(json.dumps(st, indent=2))
    rc = proc.wait()
    st = json.loads(CREW_STATE.read_text())
    spec = st.get("spec")
    if rc != 0 or not spec or st.get("outcome") != "awaiting-approval":
        raise RuntimeError(f"producer step failed (exit {rc}, outcome {st.get('outcome')!r})")
    h = json.loads(HANDOFFS.read_text()) if HANDOFFS.exists() else {}
    h[g.feature["id"]] = {"spec": spec, "at": dt.datetime.now().isoformat(timespec="seconds")}
    HANDOFFS.write_text(json.dumps(h, indent=2) + "\n")
    return spec


def plan(cfg, sections, must_items, sc) -> tuple[list[Gap], list[str]]:
    gaps, complete = find_gaps(cfg, sections, sc)
    handoffs = load_handoffs()
    for g in gaps:
        g.handoff = handoffs.get(g.feature["id"])
        g.score = priority_score(g, must_items)
    gaps.sort(key=lambda g: g.score, reverse=True)
    return gaps, complete


def print_plan(gaps: list[Gap], complete: list[str]) -> None:
    print(f"  complete: {', '.join(complete) or 'none'}")
    for g in gaps:
        flag = "c " if g.with_crew else "  " if g.buildable else "x "
        crew = f"  [with crew: {g.handoff['spec']} ({g.handoff['status']})]" if g.with_crew else ""
        print(f"  {flag}{g.score:6.0f}  {g.feature['id']:<24} next: {g.step['path']}{crew}")
        print(f"            {'; '.join(g.why)}")


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--plan", action="store_true", help="scan and print priorities only; write nothing")
    ap.add_argument("--max-iters", type=int, default=6)
    ap.add_argument("--model", default="sonnet")
    ap.add_argument("--include-should", action="store_true",
                    help="also build Should/Stretch features (default: Must only, per the GDD)")
    ap.add_argument("--via-crew", action="store_true",
                    help="hand the top pick to the crew (producer spec -> Miles approves -> build -> QA) instead of writing code")
    ap.add_argument("--no-tests", action="store_true", help="skip the headless test run after each write")
    args = ap.parse_args()

    cfg = json.loads(FEATURES.read_text())
    sections = read_gdd()
    must_items = must_list_order(sections)
    print(f"GDD: {len(sections)} sections, {len(must_items)} Must items in build order")

    log_dir = HERE / "runs" / dt.datetime.now().strftime("%Y%m%d-%H%M%S")
    if not args.plan:
        STATUS.write_text("{}")
        status(running=True, run=log_dir.name, max_iters=args.max_iters, iteration=0,
               phase="starting", step=None, steps=[], outcome=None)
    attempts: dict[str, int] = {}
    for it in range(1, args.max_iters + 1):
        if not args.plan:
            status(iteration=it, phase="scanning", step=None)
        sc = scan()
        gaps, complete = plan(cfg, sections, must_items, sc)
        print(f"\n== iteration {it}: scanned {len(sc.files)} C# files ==")
        print_plan(gaps, complete)
        in_scope = [g for g in gaps if args.include_should or g.feature["tier"] == "must"]
        todo = [g for g in in_scope if g.buildable and not g.with_crew and attempts.get(g.step["path"], 0) < 2]
        crewing = [f"{g.feature['id']} ({g.handoff['spec']}, {g.handoff['status']})" for g in in_scope if g.with_crew]
        if not todo and crewing:
            msg = "Waiting on the crew: " + ", ".join(crewing) + ". Nothing else is buildable."
            print("\n" + msg)
            if not args.plan:
                status(running=False, phase="waiting-on-crew", step=None, outcome=msg)
            return 0
        if not todo:
            blocked = [g.feature["id"] for g in in_scope if not g.buildable]
            deferred = [g.feature["id"] for g in gaps if g not in in_scope]
            msg = ("DONE: every buildable Must requirement in the GDD is met."
                   + (f" Blocked until their prerequisites exist: {', '.join(blocked)}." if blocked else "")
                   + (f" Deferred (Should/Stretch): {', '.join(deferred)}." if deferred else ""))
            print("\n" + msg)
            if not args.plan:
                status(running=False, phase="done", step=None, outcome=msg)
            return 0
        if args.plan:
            return 0
        g = todo[0]
        if args.via_crew:
            print(f"\n-> handing {g.feature['id']} to the crew (producer writes a spec for Miles to approve)")
            status(phase="handing-off", step={"feature": g.feature["id"], "n": g.step_index + 1,
                                              "of": len(g.feature["steps"]), "path": g.step["path"], "score": g.score})
            try:
                spec = hand_off(g)
            except Exception as ex:  # noqa: BLE001
                status(running=False, phase="failed", outcome=f"hand-off failed: {ex}")
                print(f"  hand-off failed: {ex}")
                return 2
            msg = (f"Handed {g.feature['title']} to the crew as {spec}. Approve it on the dashboard "
                   f"(Needs you → Approve spec); the crew builds and QA-tests it, then you merge. "
                   f"Run the agent again afterwards to re-scan.")
            print("  " + msg)
            status(running=False, phase="handed-off", step=None, outcome=msg, handed_spec=spec)
            return 0
        attempts[g.step["path"]] = attempts.get(g.step["path"], 0) + 1
        print(f"\n-> building {g.feature['id']} step {g.step_index + 1}/{len(g.feature['steps'])}: {g.step['path']}")
        step = {"feature": g.feature["id"], "n": g.step_index + 1, "of": len(g.feature["steps"]),
                "path": g.step["path"], "score": g.score}
        status(phase="writing", step=step)
        try:
            write_step(g, sc, args.model, log_dir)
        except Exception as ex:  # noqa: BLE001 - report and stop; the dashboard shows it
            status(running=False, phase="failed", outcome=f"write failed: {ex}")
            raise
        status(phase="re-scanning")
        after = scan()
        ok = all(check(c, g.step["path"], after) for c in g.step["done_when"])
        print(f"  re-scan: step {'satisfied' if ok else 'NOT satisfied (will retry)'}")
        tests = None
        if ok and not args.no_tests and g.step["path"].startswith("Assets/"):
            status(phase="testing")
            tests = run_tests()
            print(f"  tests: {tests}")
        cur = json.loads(STATUS.read_text())
        status(steps=cur.get("steps", []) + [{**step, "satisfied": ok, "tests": (tests or "")[:200],
                                              "at": dt.datetime.now().isoformat(timespec="seconds")}])
    msg = f"Stopped after {args.max_iters} iterations with work left."
    print("\n" + msg)
    if not args.plan:
        status(running=False, phase="stopped", step=None, outcome=msg)
    return 1


if __name__ == "__main__":
    sys.exit(main())
