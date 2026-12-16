#!/usr/bin/env python3
"""
BalloonParty Code Style Auditor
================================
Scans Assets/Source/**/*.cs for violations of the project's code-style guide.

Usage:
    python3 Tools/style_audit.py                  # full report
    python3 Tools/style_audit.py --fix             # auto-fix safe issues
    python3 Tools/style_audit.py --rule braces     # run only one rule
    python3 Tools/style_audit.py --file Foo.cs     # audit one file
    python3 Tools/style_audit.py --strict          # treat warnings as errors

Severity:
    [ERROR] — a hard rule violation; fails the run (exit 1) and blocks commits/CI.
    [WARN]  — an advisory/heuristic finding; printed but does not fail the run
              unless --strict is passed.
Either may be auto-fixable (shown with " (--fix)"); run with --fix to apply.

Exit code is 0 when no errors remain (and no warnings under --strict), 1 otherwise —
so the pre-commit hook and CI rely on the exit code, not on parsing stdout.
"""

from __future__ import annotations

import argparse
import os
import re
import sys
from dataclasses import dataclass, field
from pathlib import Path
from typing import Optional

# Windows consoles default to cp1252, which cannot encode the report's box-drawing and
# emoji characters — the run would die with UnicodeEncodeError while printing its own
# success line, making a clean audit exit 1 and block every commit touching C#.
for _stream in (sys.stdout, sys.stderr):
    try:
        _stream.reconfigure(encoding="utf-8", errors="replace")
    except (AttributeError, ValueError):  # already-wrapped or non-reconfigurable stream
        pass

# ─── Configuration ───────────────────────────────────────────────────────────

SOURCE_ROOT = Path(__file__).resolve().parent.parent / "Assets" / "Source"
EDITOR_FOLDERS = {"Editor"}

# Folders that should contain a README.md
FEATURE_FOLDERS_DEPTH = 1  # immediate children of Source/

# ─── Data types ──────────────────────────────────────────────────────────────

# Heuristic/advisory rules: surfaced for review but do not fail the run unless --strict.
# Everything else is a hard rule (error) that blocks commits and CI.
WARNING_RULES: set[str] = {
    "public-visibility",
    "large-lambda",
    "non-capturing-lambda",
    "mutable-param",
    "repeated-accessor",
    "method-ordering",
    "cognitive-complexity",
}


@dataclass
class Violation:
    file: str
    line: int
    rule: str
    message: str
    fixable: bool = False
    severity: str = "error"  # set from WARNING_RULES in AuditResult.add

    def tag(self) -> str:
        sev = "WARN" if self.severity == "warning" else "ERROR"
        return f"[{sev}]" + (" (--fix)" if self.fixable else "")

    def __str__(self):
        rel = os.path.relpath(self.file, SOURCE_ROOT)
        return f"  {self.tag()} {rel}:{self.line}  ({self.rule}) {self.message}"


@dataclass
class AuditResult:
    violations: list[Violation] = field(default_factory=list)
    scanned: int = 0

    def add(self, v: Violation):
        v.severity = "warning" if v.rule in WARNING_RULES else "error"
        self.violations.append(v)

    def errors(self) -> list[Violation]:
        return [v for v in self.violations if v.severity == "error"]

    def warnings(self) -> list[Violation]:
        return [v for v in self.violations if v.severity == "warning"]

    def summary(self) -> str:
        by_rule: dict[str, int] = {}
        for v in self.violations:
            by_rule[v.rule] = by_rule.get(v.rule, 0) + 1
        lines = [f"\n{'='*60}",
                 f"  {len(self.errors())} error(s), {len(self.warnings())} warning(s)",
                 f"{'='*60}"]
        for rule, count in sorted(by_rule.items(), key=lambda x: -x[1]):
            sev = "warn " if rule in WARNING_RULES else "error"
            lines.append(f"    [{sev}] {rule:36s}  {count}")
        return "\n".join(lines)


# ─── Helpers ─────────────────────────────────────────────────────────────────

def cs_files(root: Path):
    """Yield all .cs files under root, skipping Editor~ and hidden dirs."""
    for p in sorted(root.rglob("*.cs")):
        # Relative parts only: a git worktree lives under .claude/worktrees/, and testing the absolute
        # path would skip every file in it.
        if any(part.startswith(".") for part in p.relative_to(root).parts):
            continue
        yield p


def read_lines(path: Path) -> list[str]:
    with open(path, encoding="utf-8-sig") as f:
        return f.readlines()


def is_in_editor(path: Path) -> bool:
    return any(part in EDITOR_FOLDERS for part in path.relative_to(SOURCE_ROOT).parts)


def expected_namespace(path: Path) -> str:
    """Derive expected namespace from folder path relative to Source/."""
    rel = path.relative_to(SOURCE_ROOT).parent
    parts = ["BalloonParty"] + [p for p in rel.parts if p not in (".", "")]
    return ".".join(parts)


# ─── Rule implementations ───────────────────────────────────────────────────

def check_namespace(path: Path, lines: list[str], result: AuditResult):
    """Namespace must match folder structure."""
    # AssemblyInfo.cs uses assembly-level attributes without a namespace
    if path.name == "AssemblyInfo.cs":
        return
    expected = expected_namespace(path)
    for i, line in enumerate(lines, 1):
        m = re.match(r"^\s*namespace\s+([\w.]+)", line)
        if m:
            actual = m.group(1)
            if actual != expected:
                result.add(Violation(str(path), i, "namespace-mismatch",
                    f"expected '{expected}', got '{actual}'", fixable=True))
            return
    # No namespace found — global types
    result.add(Violation(str(path), 1, "namespace-missing",
        f"no namespace declaration; expected '{expected}'"))


# ─── Shared rule logic ──────────────────────────────────────────────────────
# These predicates are used by BOTH the check_* and fix_* functions so detection lives in
# exactly one place — a check and its auto-fix can never drift apart.

_BRACES_CONTROL_RE = re.compile(
    r"^\s*(if|else\s+if|else|for|foreach|while|using|lock|fixed)\s*(\(.*\))?\s*$")
_BLOCK_COMMENT_HEADER_RE = re.compile(r"^\s*//\s*[=\-*#]{4,}")
_REDUNDANT_COMMENT_RE = re.compile(
    r"^\s*//\s*(inject\s+depend|constructor|update\s+position|set\s+color|"
    r"get\s+component|initialize|cleanup|dispose|destructor|"
    r"fields|properties|methods|private\s+methods|public\s+methods)\s*$",
    re.I)
_ALLMAN_KEYWORD_RE = re.compile(
    r"(if|else|for|foreach|while|using|lock|fixed|class|struct|enum|interface|"
    r"namespace|switch|try|catch|finally|do)\b.*\{$")
_ALLMAN_METHOD_RE = re.compile(
    r"\s*(public|private|protected|internal|static|async|override|virtual|abstract|"
    r"sealed|void|[\w<>\[\],\s]+)\s+\w+\s*\(.*\)\s*\{$")
_ALLMAN_INITIALISER_RE = re.compile(r"(=|new\s+\w+.*|new\(.*\))\s*\{$")


def _allman_split(line: str, code: str = None):
    """If `line` puts an opening brace on the same line in violation of Allman style, return
    (kind, indent, code_part) where kind is 'control' or 'method' and (indent, code_part) are
    the pieces to split into; otherwise None. Detection runs on `code` (a comment/string-blanked
    view of the line) so braces or `=>` inside a string never trigger; the split pieces are
    sliced from the original `line` to preserve its string content."""
    src = (code if code is not None else line).rstrip()
    if src.strip() == "{" or "=>" in src:
        return None
    if not src.endswith("{") or _ALLMAN_INITIALISER_RE.search(src):
        return None
    if _ALLMAN_KEYWORD_RE.search(src):
        kind = "control"
    elif _ALLMAN_METHOD_RE.match(src):
        kind = "method"
    else:
        return None
    indent = line[:len(line) - len(line.lstrip())]
    return kind, indent, line.rstrip()[len(indent):].rstrip(" {").rstrip()


def _braceless_bodies(lines: list[str]):
    """Yield (control_idx, body_idx) 0-based for each control statement whose body has no
    braces. body_idx is the first non-blank line after the (possibly multi-line) condition."""
    n = len(lines)
    i = 0
    while i < n:
        if _BRACES_CONTROL_RE.match(lines[i].rstrip()):
            paren_depth = lines[i].count("(") - lines[i].count(")")
            scan = i + 1
            while paren_depth > 0 and scan < n:
                paren_depth += lines[scan].count("(") - lines[scan].count(")")
                scan += 1
            j = scan
            while j < n and not lines[j].strip():
                j += 1
            if j < n:
                nxt = lines[j].strip()
                if not nxt.startswith("{") and not nxt.startswith("//"):
                    yield i, j
        i += 1


def check_braces_required(path: Path, lines: list[str], result: AuditResult):
    """Braces required for if/else/for/foreach/while/using/lock/fixed."""
    for ctrl, _ in _braceless_bodies(_code_view(lines)):
        result.add(Violation(str(path), ctrl + 1, "braces-required",
            f"control statement without braces: {lines[ctrl].strip()}", fixable=True))


def check_allman_braces(path: Path, lines: list[str], result: AuditResult):
    """Opening brace must be on its own line (Allman style).
    Exceptions: object/collection initialisers, lambdas, array init, auto-properties."""
    code = _code_view(lines)
    for i, line in enumerate(lines, 1):
        split = _allman_split(line, code[i - 1])
        if split is None:
            continue
        kind = split[0]
        label = "opening brace on same line" if kind == "control" else "method brace on same line"
        result.add(Violation(str(path), i, "allman-braces",
            f"{label}: {line.rstrip().strip()[:80]}", fixable=True))


def check_block_comment_headers(path: Path, lines: list[str], result: AuditResult):
    """No block comment headers like // ====== or // ------."""
    for i, line in enumerate(lines, 1):
        if _BLOCK_COMMENT_HEADER_RE.match(line):
            result.add(Violation(str(path), i, "block-comment-header",
                f"block comment header: {line.strip()[:60]}", fixable=True))


def check_redundant_comments(path: Path, lines: list[str], result: AuditResult):
    """Flag common redundant comment patterns (// constructor, // fields, …)."""
    for i, line in enumerate(lines, 1):
        if _REDUNDANT_COMMENT_RE.match(line):
            result.add(Violation(str(path), i, "redundant-comment",
                f"redundant comment: {line.strip()[:60]}", fixable=True))


def check_start_coroutine(path: Path, lines: list[str], result: AuditResult):
    """No StartCoroutine / IEnumerator in new code."""
    for i, line in enumerate(lines, 1):
        if "StartCoroutine" in line and "//" not in line.split("StartCoroutine")[0]:
            result.add(Violation(str(path), i, "no-coroutines",
                "StartCoroutine usage — use UniTask instead"))
        # IEnumerator return type (but allow in test code)
        if re.match(r"\s*(private|public|protected|internal)?\s*IEnumerator\s+\w+", line):
            result.add(Violation(str(path), i, "no-coroutines",
                "IEnumerator method — use async UniTask instead"))


def check_time_scale_writes(path: Path, lines: list[str], result: AuditResult):
    """Time.timeScale is written only by TimeScaleService — everyone else claims/releases
    through it, so the lowest active claim wins and restores can't be forgotten."""
    if path.name == "TimeScaleService.cs":
        return
    pattern = re.compile(r"Time\.timeScale\s*(?:[+\-*/]=|=(?!=))")
    for i, line in enumerate(lines, 1):
        code = line.split("//")[0]
        if pattern.search(code):
            result.add(Violation(str(path), i, "timescale-writes",
                "direct Time.timeScale write — Claim/Release through TimeScaleService instead"))


def check_magic_strings(path: Path, lines: list[str], result: AuditResult):
    """Animator params and physics layers must be cached, not passed as magic strings."""
    # SetTrigger("Foo"), SetBool("Foo"), etc.
    anim_re = re.compile(r'\.(SetTrigger|SetBool|SetFloat|SetInteger|GetBool|GetFloat|GetInteger)\s*\(\s*"')
    layer_re = re.compile(r'(LayerMask\.NameToLayer|LayerMask\.GetMask)\s*\(\s*"')
    # Strings are kept (the literal is the thing we detect) but comments are blanked, so a
    # commented-out example like `// _animator.SetTrigger("Jump")` no longer false-matches.
    for i, line in enumerate(_decommented(lines), 1):
        if anim_re.search(line):
            result.add(Violation(str(path), i, "magic-string-animator",
                "animator param should use cached StringToHash int"))
        if layer_re.search(line):
            # Allow lazy-init pattern: assignment to a static field
            if re.search(r"\bstatic\b", line):
                continue
            # Allow assignment in a block that initialises a static sentinel
            # Look for a static field assignment context (current line has = )
            if "=" in line:
                # Check if the target looks like a static field (uppercase or PascalCase)
                lhs = line.split("=")[0].strip()
                # Could be inside a lazy-init block — check surrounding context for static field
                # Simple heuristic: the assignment target is a known-static-looking ident
                # This still flags inline comparisons like: if (x == LayerMask.NameToLayer("Y"))
                pass
            else:
                result.add(Violation(str(path), i, "magic-string-layer",
                    "layer lookup should be cached in a static field"))


def check_addto_this_in_poolable(path: Path, lines: list[str], result: AuditResult):
    """Pooled objects must use CompositeDisposable, not AddTo(this)."""
    # First check if the class implements IPoolable
    full_text = "".join(lines)
    if "IPoolable" not in full_text:
        return
    for i, line in enumerate(lines, 1):
        if ".AddTo(this)" in line or ".AddTo( this )" in line:
            result.add(Violation(str(path), i, "addto-this-poolable",
                "AddTo(this) in IPoolable class — use CompositeDisposable instead"))


def check_object_instantiate(path: Path, lines: list[str], result: AuditResult):
    """Flag Object.Instantiate that might need CreateChildFromPrefab."""
    if is_in_editor(path):
        return
    if "PoolChannel" in path.name:
        return
    for i, line in enumerate(lines, 1):
        if re.search(r"Object\.Instantiate\s*[<(]", line):
            result.add(Violation(str(path), i, "object-instantiate",
                "Object.Instantiate — verify this doesn't need CreateChildFromPrefab"))


def check_member_ordering(path: Path, lines: list[str], result: AuditResult):
    """Basic member ordering: [SerializeField] before [Inject] before readonly before mutable before properties."""
    GROUP_CONST = 1
    GROUP_STATIC_READONLY = 2
    GROUP_SERIALIZE = 3
    GROUP_INJECT = 4
    GROUP_READONLY = 5
    GROUP_MUTABLE = 6
    GROUP_PROPERTY = 7

    last_group = 0
    in_class = False
    seen_method = False
    brace_depth = 0
    class_brace_depth = 0
    paren_depth = 0
    pp_stack = []  # saved seen_method per open #if — each preprocessor branch is its own ordering context

    # Scan a comment/string-blanked view so braces inside a string literal can't corrupt depth.
    code = _code_view(lines)
    for i, line in enumerate(code, 1):
        stripped = line.strip()

        brace_depth += stripped.count("{") - stripped.count("}")

        # A line that begins inside unclosed parens is a continuation of a multi-line expression or
        # signature (e.g. an AnimationCurve `= new(` initializer's Keyframe(...) lines), not a member
        # declaration — skip it so it can't be mistaken for a method/field.
        line_start_paren = paren_depth
        paren_depth += stripped.count("(") - stripped.count(")")

        if re.match(r"(?:public|internal|private|protected)?\s*(?:abstract\s+|sealed\s+|static\s+|partial\s+|readonly\s+|ref\s+)*(?:class|struct|interface|enum|record)\s+", stripped):
            in_class = True
            last_group = 0
            seen_method = False
            class_brace_depth = brace_depth
            continue

        if not in_class:
            continue

        # Only check direct class members (depth = class + 1)
        if brace_depth != class_brace_depth + 1:
            continue

        if line_start_paren > 0:
            continue

        # Each preprocessor branch is its own ordering context: an editor-only property inside an
        # `#if UNITY_EDITOR` block below the class's methods is fine (still on top *within its clause*).
        # `#if` opens a fresh context; `#else`/`#elif` restart the branch; `#endif` restores the outer one.
        if stripped.startswith("#if"):
            pp_stack.append((seen_method, last_group))
            seen_method = False
            last_group = 0
            continue
        if stripped.startswith("#endif"):
            if pp_stack:
                seen_method, last_group = pp_stack.pop()
            continue
        if stripped.startswith("#el"):
            seen_method = False
            last_group = 0
            continue

        # Skip methods, constructors, and property/field lines carrying a call — but record when a
        # method or constructor has begun, so a property declared below is flagged: properties belong in
        # the top block (fields → properties → constructors → methods). Requiring an access modifier +
        # name + "(" keeps stray calls in initialisers (new(...), Keyframe(...)) from tripping it.
        if "(" in stripped and ")" in stripped and "=" not in stripped.split("(")[0]:
            if re.match(r"\s*(?:public|private|protected|internal)[\w\s<>\[\],\.]*\s+\w+\s*\(", stripped):
                seen_method = True
            continue

        # Check previous line for attributes that may span to this line
        prev_stripped = code[i - 2].strip() if i >= 2 else ""
        has_serialize_above = "[SerializeField]" in prev_stripped
        has_inject_above = "[Inject]" in prev_stripped
        has_header_above = "[Header" in prev_stripped

        # Detect field declarations
        if re.match(r"\s*(private|public|protected|internal)\s+const\s+", stripped):
            group = GROUP_CONST
        elif re.match(r"\s*(private|public|protected|internal)?\s*static\s+readonly\s+", stripped):
            group = GROUP_STATIC_READONLY
        elif "[SerializeField]" in stripped or has_serialize_above:
            group = GROUP_SERIALIZE
        elif "[Inject]" in stripped and ";" in stripped:
            group = GROUP_INJECT
        elif has_inject_above and ";" in stripped:
            group = GROUP_INJECT
        elif re.match(r"\s*(private|public|protected|internal)\s+readonly\s+", stripped):
            group = GROUP_READONLY
        elif re.match(r"\s*(private|public|protected|internal)\s+\w+[\w<>\[\],\s]*\s+_\w+\s*[;=]", stripped):
            if "[SerializeField]" not in stripped and "[Inject]" not in stripped and not has_serialize_above and not has_inject_above:
                group = GROUP_MUTABLE
            else:
                continue
        elif "=>" in stripped and ";" in stripped and not stripped.startswith("//"):
            # Expression-body property (e.g. `internal Foo Bar => _bar;`)
            if re.match(r"\s*(private|public|protected|internal)\s+\S+.*\s+=>\s+", stripped):
                group = GROUP_PROPERTY
                if seen_method:
                    result.add(Violation(str(path), i, "member-ordering",
                        "property declared after a method — move it to the top block with the other properties"))
            else:
                continue
        else:
            continue

        if group < last_group:
            group_names = {1: "const", 2: "static readonly", 3: "[SerializeField]",
                          4: "[Inject]", 5: "readonly", 6: "mutable", 7: "property"}
            result.add(Violation(str(path), i, "member-ordering",
                f"{group_names.get(group, '?')} field after {group_names.get(last_group, '?')} field"))
        last_group = group


LIFECYCLE_ORDER = {
    "Awake": 0, "OnEnable": 1, "Start": 2, "Update": 3, "FixedUpdate": 4,
    "LateUpdate": 5,
    "OnPreCull": 6, "OnPreRender": 7, "OnRenderObject": 8, "OnPostRender": 9,
    "OnRenderImage": 10,
    "OnDisable": 11, "OnDestroy": 12,
}
# Excluded on purpose:
#   "Reset" — a public Reset() is far more often a custom method than Unity's editor callback.
#   OnDrawGizmos / OnDrawGizmosSelected — editor-only debug draws, idiomatically grouped with
#     their private gizmo helpers at the end of the file; ordering them is noise, not value.
LIFECYCLE_NAMES = set(LIFECYCLE_ORDER) | {
    "OnApplicationPause", "OnApplicationQuit", "OnApplicationFocus",
    "OnValidate", "OnGUI",
    "OnCollisionEnter2D", "OnCollisionExit2D", "OnCollisionStay2D",
    "OnTriggerEnter2D", "OnTriggerExit2D", "OnTriggerStay2D",
    "OnBecameVisible", "OnBecameInvisible", "OnParticleCollision", "OnMouseDown",
}

_METHOD_RE = re.compile(
    r"^\s*"
    r"(?P<mods>(?:public|private|protected|internal|static|virtual|override|sealed|"
    r"abstract|async|extern|unsafe|new|partial|readonly)\s+)*"
    r"(?:[\w<>\[\],.\?]+\s+)?"                     # optional return type
    r"(?P<name>[A-Za-z_]\w*)\s*(?:<[^>()]*>)?\s*\("
)
_IFACE_IMPL_RE = re.compile(
    r"^\s*[\w<>\[\],.\?]+\s+I[A-Z]\w*\.(?P<name>\w+)\s*(?:<[^>()]*>)?\s*\("
)


def check_method_ordering(path: Path, lines: list[str], result: AuditResult):
    """Method ordering within a class: constructor → Unity lifecycle → [Inject] → interface
    impl → other methods, plus Unity lifecycle in call order (Awake before Start before
    Update …). The README also lists public → protected → private, but the codebase groups
    methods by cohesion rather than visibility tier (and the guide allows "within a group,
    order by what reads most naturally"), so that sub-ordering is intentionally not enforced —
    it produced only noise. Implicit interface impls can't be told from public methods without
    semantic analysis, so only explicit `IFoo.Bar()` impls count as interface methods (a
    deliberate under-flag). Lifecycle names only count inside MonoBehaviour subtypes."""
    CTOR, LIFECYCLE, INJECT, IFACE, METHOD = 1, 2, 3, 4, 5
    names = {CTOR: "constructor", LIFECYCLE: "Unity lifecycle", INJECT: "[Inject] method",
             IFACE: "interface impl", METHOD: "method"}
    type_decl = re.compile(
        r"(?:public|internal|private|protected)?\s*"
        r"(?:abstract\s+|sealed\s+|static\s+|partial\s+|readonly\s+|ref\s+)*"
        r"(?:class|struct|interface|enum|record)\s+(\w+)")
    control = re.compile(r"(if|for|foreach|while|switch|using|lock|fixed|catch|do|return|yield)\b")

    lifecycle_types = _lifecycle_types()
    brace_depth = 0
    in_class = False
    class_brace_depth = 0
    is_mono = False
    class_name = ""
    last_group = 0
    last_life = -1

    # Scan a comment/string-blanked view so braces/parens inside a string can't corrupt depth
    # and a keyword inside a string can't look like a declaration.
    code = _code_view(lines)
    for i, raw in enumerate(code, 1):
        stripped = raw.strip()
        decl = type_decl.match(stripped)
        delta = stripped.count("{") - stripped.count("}")

        if decl:
            in_class = True
            class_name = decl.group(1)
            is_mono = class_name in lifecycle_types
            class_brace_depth = brace_depth
            last_group = 0
            last_life = -1
            brace_depth += delta
            continue

        brace_depth += delta

        if not in_class or brace_depth != class_brace_depth + 1:
            continue
        if "(" not in stripped or control.match(stripped):
            continue

        group = None
        name = None

        iface = _IFACE_IMPL_RE.match(stripped)
        if iface:
            group, name = IFACE, iface.group("name")
        else:
            m = _METHOD_RE.match(stripped)
            if not m:
                continue
            name = m.group("name")
            mods = (m.group("mods") or "").strip()
            is_ctor = name == class_name
            is_life = is_mono and name in LIFECYCLE_NAMES
            if not mods and not is_ctor and not is_life:
                continue  # bare method call or unannotated member — don't guess
            has_inject = i >= 2 and "[Inject]" in code[i - 2]
            if is_ctor:
                group = CTOR
            elif is_life:
                group = LIFECYCLE
            elif has_inject:
                group = INJECT
            else:
                group = METHOD  # public/protected/private/internal — not sub-ordered

        if group == LIFECYCLE and name in LIFECYCLE_ORDER:
            rank = LIFECYCLE_ORDER[name]
            if rank < last_life:
                result.add(Violation(str(path), i, "method-ordering",
                    f"Unity lifecycle '{name}' out of call order"))
            last_life = max(last_life, rank)

        if group < last_group:
            result.add(Violation(str(path), i, "method-ordering",
                f"{names[group]} '{name}' after {names[last_group]}"))
        last_group = max(last_group, group)


_COMPLEXITY_THRESHOLD = 15  # SonarSource's recommended default

_CC_NEST_KW = re.compile(r"^(if|for|foreach|while|switch|catch|do)\b")
_CC_FLAT_KW = re.compile(r"^\}?\s*(else\s+if|else|finally)\b")
_CC_BOOL_OP = re.compile(r"&&|\|\|")
_CC_CONTROL = re.compile(
    r"^\s*(if|else|for|foreach|while|switch|using|lock|fixed|catch|do|return|yield|throw)\b")


def _cognitive_score(body: list[str]) -> int:
    """Approximate SonarSource Cognitive Complexity for a method's (code-view) body lines:
    +1 for each flow break (if/for/foreach/while/switch/catch/do), plus the current nesting
    depth for nested ones; +1 (no nesting term) for else/else-if/finally; +1 per &&/|| token.
    Nesting is tracked via the brace stack, relying on the repo's enforced Allman braces.
    Not scored (approximation, no AST): ternaries, lambda nesting, recursion."""
    score = nesting = pending = 0
    stack: list[bool] = []
    for line in body:
        s = line.strip()
        if _CC_FLAT_KW.match(s):
            score += 1
            pending += 1
        elif _CC_NEST_KW.match(s):
            score += 1 + nesting
            pending += 1
        score += len(_CC_BOOL_OP.findall(s))
        for ch in s:
            if ch == "{":
                stack.append(pending > 0)
                if pending > 0:
                    nesting += 1
                    pending -= 1
            elif ch == "}":
                if stack and stack.pop():
                    nesting = max(0, nesting - 1)
    return score


def _method_complexities(lines: list[str]):
    """Yield (name, line_no, score) for each braced method body in the file."""
    code = _code_view(lines)
    type_decl = re.compile(
        r"(?:public|internal|private|protected)?\s*"
        r"(?:abstract\s+|sealed\s+|static\s+|partial\s+|readonly\s+|ref\s+)*"
        r"(?:class|struct|interface|enum|record)\s+(\w+)")
    n = len(code)
    out = []
    i = 0
    in_class = False
    class_depth = 0
    brace = 0
    while i < n:
        s = code[i].strip()
        if type_decl.match(s):
            in_class = True
            class_depth = brace
            brace += s.count("{") - s.count("}")
            i += 1
            continue

        sig = None
        if in_class and brace == class_depth + 1 and "(" in s and not _CC_CONTROL.match(s):
            iface = _IFACE_IMPL_RE.match(s)
            if iface:
                sig = iface
            else:
                method = _METHOD_RE.match(s)
                # require a real modifier so calls/initialisers aren't mistaken for declarations
                if method and (method.group("mods") or "").strip():
                    sig = method
        if sig is not None:
            depth = 0
            started = False
            body: list[str] = []
            j = i
            while j < n:
                ls = code[j].strip()
                if not started and "=>" in ls and ls.rstrip().endswith(";"):
                    break  # expression-bodied — no braced body to score
                for ch in ls:
                    if ch == "{":
                        depth += 1
                        started = True
                    elif ch == "}":
                        depth -= 1
                if started and j > i:
                    body.append(code[j])
                if started and depth == 0:
                    break
                j += 1
            if started:
                out.append((sig.group("name"), i + 1, _cognitive_score(body)))
                brace = class_depth + 1
                i = j + 1
                continue

        brace += s.count("{") - s.count("}")
        if brace <= class_depth:
            in_class = False
        i += 1
    return out


def check_cognitive_complexity(path: Path, lines: list[str], result: AuditResult):
    """Flag methods whose approximate cognitive complexity is high enough to hurt readability."""
    for name, line, score in _method_complexities(lines):
        if score > _COMPLEXITY_THRESHOLD:
            result.add(Violation(str(path), line, "cognitive-complexity",
                f"method '{name}' is hard to read (cognitive complexity ~{score} > {_COMPLEXITY_THRESHOLD})"))


def check_dotween_kill_poolable(path: Path, lines: list[str], result: AuditResult):
    """IPoolable classes using DOTween must kill tweens in OnDespawned."""
    full_text = "".join(lines)
    if "IPoolable" not in full_text:
        return

    dotween_re = re.compile(
        r"\.(DOFade|DOScale|DOMove|DOColor|DORotate|DOAnchorPos|DOMoveX|DOMoveY|DOLocalMove|"
        r"DOPunchScale|DOShakePosition|DOJump)\b|DOTween\.|DOVirtual\."
    )

    uses_dotween = any(dotween_re.search(line) for line in lines)
    if not uses_dotween:
        return

    # Check that OnDespawned contains a Kill or TweenTracker reference
    in_ondespawned = False
    has_kill = False
    brace_depth = 0

    for line in lines:
        stripped = line.strip()
        if "OnDespawned" in stripped and ("void" in stripped or "override" in stripped):
            in_ondespawned = True
            brace_depth = 0
            continue
        if in_ondespawned:
            brace_depth += stripped.count("{") - stripped.count("}")
            if "Kill" in stripped or "TweenTracker" in stripped or "DOTween.Kill" in stripped:
                has_kill = True
            if brace_depth <= 0 and "{" in "".join(lines[:lines.index(line)]):
                break

    if not has_kill:
        # Find OnDespawned line number for reporting
        for i, line in enumerate(lines, 1):
            if "OnDespawned" in line:
                result.add(Violation(str(path), i, "dotween-kill-poolable",
                    "IPoolable uses DOTween but OnDespawned() does not kill tweens"))
                return
        result.add(Violation(str(path), 1, "dotween-kill-poolable",
            "IPoolable uses DOTween but has no OnDespawned() to kill tweens"))


def check_inject_on_field(path: Path, lines: list[str], result: AuditResult):
    """Flag [Inject] on fields in non-MonoBehaviour classes.

    MonoBehaviours (and transitive subclasses) cannot use constructor injection
    in VContainer, so field injection is the only option and is allowed.
    Plain-C# classes should always prefer constructor injection.
    """
    full_text = "".join(lines)

    # Extract the class name and check if it's a transitive MonoBehaviour subtype
    for line in lines:
        m = re.match(
            r"\s*(?:public|internal)\s+(?:sealed\s+|abstract\s+|partial\s+)*"
            r"(?:class)\s+(\w+)",
            line,
        )
        if m:
            if m.group(1) in _mono_subtypes():
                return
            break

    # Also catch direct `: MonoBehaviour` for classes not in our source tree
    if re.search(r":\s*MonoBehaviour", full_text):
        return

    for i, line in enumerate(lines, 1):
        stripped = line.strip()
        # [Inject] on a field: line has [Inject] and ends with ;
        if "[Inject]" in stripped and stripped.endswith(";"):
            result.add(Violation(str(path), i, "inject-on-field",
                "field injection — prefer constructor injection"))
            continue
        # [Inject] on previous line, current line is a field (ends with ;)
        if i >= 2:
            prev = lines[i - 2].strip()
            if prev == "[Inject]" and stripped.endswith(";") and "(" not in stripped:
                result.add(Violation(str(path), i, "inject-on-field",
                    "field injection — prefer constructor injection"))


def check_missing_readmes(result: AuditResult):
    """Each feature folder should have a README.md."""
    for child in sorted(SOURCE_ROOT.iterdir()):
        if child.is_dir() and not child.name.startswith(".") and child.name != "Editor":
            readme = child / "README.md"
            if not readme.exists():
                result.add(Violation(str(child), 0, "missing-readme",
                    f"feature folder '{child.name}/' has no README.md"))


def _build_parent_map() -> dict[str, str]:
    """Map each declared class/struct to its first base type (one file-walk, shared by callers)."""
    parent_map: dict[str, str] = {}
    for path in cs_files(SOURCE_ROOT):
        with open(path, encoding="utf-8-sig") as f:
            for line in f:
                m = re.match(
                    r"\s*(?:public|internal)\s+(?:sealed\s+|abstract\s+|partial\s+)*"
                    r"(?:class|struct)\s+(\w+)\s*(?:<[^>]*>)?\s*:\s*(\w+)",
                    line,
                )
                if m and m.group(1) != m.group(2):
                    parent_map[m.group(1)] = m.group(2)
    return parent_map


_PARENT_MAP: dict[str, str] | None = None


def _subtypes_of(bases: set[str]) -> set[str]:
    """All declared types transitively deriving from any of `bases`."""
    global _PARENT_MAP
    if _PARENT_MAP is None:
        _PARENT_MAP = _build_parent_map()
    result = set()
    for cls in _PARENT_MAP:
        cur, seen = cls, {cls}
        while cur in _PARENT_MAP:
            cur = _PARENT_MAP[cur]
            if cur in seen:
                break
            seen.add(cur)
        if cur in bases:
            result.add(cls)
    return result


_MONO_SUBTYPES: set[str] | None = None
_LIFECYCLE_TYPES: set[str] | None = None


def _mono_subtypes() -> set[str]:
    """Types that need to be public for Unity/VContainer (incl. Editor/PropertyDrawer)."""
    global _MONO_SUBTYPES
    if _MONO_SUBTYPES is None:
        _MONO_SUBTYPES = _subtypes_of(
            {"MonoBehaviour", "ScriptableObject", "LifetimeScope", "Editor", "PropertyDrawer"})
    return _MONO_SUBTYPES


def _lifecycle_types() -> set[str]:
    """Types that actually own the Unity message lifecycle (Awake/Start/Update/…). Excludes
    Editor/PropertyDrawer, whose OnGUI/OnInspectorGUI overrides are not lifecycle callbacks."""
    global _LIFECYCLE_TYPES
    if _LIFECYCLE_TYPES is None:
        _LIFECYCLE_TYPES = _subtypes_of({"MonoBehaviour", "ScriptableObject", "LifetimeScope"})
    return _LIFECYCLE_TYPES


def _build_internal_types() -> set[str]:
    """Collect all internal class/struct names in the source tree."""
    types: set[str] = set()
    for path in cs_files(SOURCE_ROOT):
        with open(path, encoding="utf-8-sig") as f:
            for line in f:
                m = re.match(
                    r"\s*internal\s+(?:sealed\s+|partial\s+)*(?:class|struct)\s+(\w+)",
                    line,
                )
                if m:
                    types.add(m.group(1))
    return types


_INTERNAL_TYPES: set[str] | None = None


def _internal_types() -> set[str]:
    global _INTERNAL_TYPES
    if _INTERNAL_TYPES is None:
        _INTERNAL_TYPES = _build_internal_types()
    return _INTERNAL_TYPES


def _blank(text: str, blank_strings: bool) -> str:
    """Blank out comment bodies (always) and string/char literals (when `blank_strings`),
    replacing each consumed char with a space but PRESERVING newlines and total length so the
    result splits back into the same lines at the same offsets. Strings are always parsed (so a
    `//` inside one is never mistaken for a comment); they are only blanked when asked. Handles
    //, /* */, "", verbatim @"", interpolated $"", and '' with their escape forms."""
    out: list[str] = []
    i, n = 0, len(text)

    def blank(ch: str) -> str:
        return "\n" if ch == "\n" else " "

    while i < n:
        two = text[i:i + 2]
        if two == "//":
            while i < n and text[i] != "\n":
                out.append(" ")
                i += 1
        elif two == "/*":
            while i < n and text[i:i + 2] != "*/":
                out.append(blank(text[i]))
                i += 1
            for _ in range(min(2, n - i)):
                out.append(" ")
                i += 1
        elif text[i] == '"' or two in ("@\"", "$\"") or text[i:i + 3] in ("$@\"", "@$\""):
            verbatim = False
            while text[i] in "@$":
                verbatim = verbatim or text[i] == "@"
                out.append(text[i] if not blank_strings else " ")
                i += 1
            out.append(text[i] if not blank_strings else " ")  # opening quote
            i += 1
            while i < n:
                ch = text[i]
                if verbatim and ch == '"' and text[i:i + 2] == '""':
                    out.append('""' if not blank_strings else "  ")
                    i += 2
                    continue
                if not verbatim and ch == "\\":
                    out.append(text[i:i + 2] if not blank_strings else "  ")
                    i += 2
                    continue
                out.append(ch if not blank_strings else blank(ch))
                i += 1
                if ch == '"':
                    break
        elif text[i] == "'":
            out.append(text[i] if not blank_strings else " ")
            i += 1
            while i < n:
                ch = text[i]
                if ch == "\\":
                    out.append(text[i:i + 2] if not blank_strings else "  ")
                    i += 2
                    continue
                out.append(ch if not blank_strings else " ")
                i += 1
                if ch == "'":
                    break
        else:
            out.append(text[i])
            i += 1
    return "".join(out)


def _strip_comments_and_strings(text: str) -> str:
    """Blank comments AND string/char literals. Used by identifier scanning."""
    return _blank(text, blank_strings=True)


def _code_view(lines: list[str]) -> list[str]:
    """`lines` with comments and string/char literals blanked — same line count and offsets.
    Feed this to structural checks (braces, ordering) so a brace/keyword inside a string or
    comment can never false-match."""
    return _blank("".join(lines), blank_strings=True).splitlines(keepends=True)


def _decommented(lines: list[str]) -> list[str]:
    """`lines` with only comments blanked (string literals kept). Feed this to checks that must
    still see string literals (e.g. magic-strings) but ignore anything inside a comment."""
    return _blank("".join(lines), blank_strings=False).splitlines(keepends=True)


def _build_editor_referenced_names() -> set[str]:
    """Type names referenced from Editor-assembly files (so a runtime `public` type used there
    can't be made `internal`). Comments and string/char literals are stripped first, and a name
    only counts in a type-usage position — PascalCase, not a `.member` access, and not a method
    call (`new Foo(` excepted) — so a same-named local, comment, or string can't make a type
    look referenced."""
    names: set[str] = set()
    ident = re.compile(r"[A-Za-z_]\w*")
    new_before = re.compile(r"\bnew\s+$")
    for path in cs_files(SOURCE_ROOT):
        if not is_in_editor(path):
            continue
        with open(path, encoding="utf-8-sig") as f:
            text = _strip_comments_and_strings(f.read())
        for m in ident.finditer(text):
            tok = m.group()
            if not tok[0].isupper():
                continue
            start, end = m.start(), m.end()
            if start > 0 and text[start - 1] == ".":
                continue
            if (end < len(text) and text[end] == "("
                    and not new_before.search(text[max(0, start - 12):start])):
                continue
            names.add(tok)
    return names


_EDITOR_REFERENCED_NAMES: set[str] | None = None


def _editor_referenced_names() -> set[str]:
    global _EDITOR_REFERENCED_NAMES
    if _EDITOR_REFERENCED_NAMES is None:
        _EDITOR_REFERENCED_NAMES = _build_editor_referenced_names()
    return _EDITOR_REFERENCED_NAMES


def _is_in_own_assembly(path: Path) -> bool:
    """Whether a folder between `path` and the source root holds an assembly definition."""
    for folder in path.resolve().parents:
        if folder == SOURCE_ROOT or SOURCE_ROOT not in folder.parents:
            return False
        if any(folder.glob("*.asmdef")):
            return True
    return False


def check_public_visibility(path: Path, lines: list[str], result: AuditResult):
    """Flag public classes/structs that could potentially be internal.

    Skips types that commonly need to be public:
    - MonoBehaviour / ScriptableObject and all transitive subclasses
    - Editor, PropertyDrawer (Unity editor)
    - LifetimeScope (VContainer)
    - Types implementing known public interfaces
    - Attribute subclasses
    - [Serializable] types (exposed in public SOs)
    - Types referenced from an Editor assembly (genuinely cross-assembly)
    - Types of a runtime assembly of its own below the source root: what is public there is what the game uses
    """
    if is_in_editor(path) or _is_in_own_assembly(path):
        return

    full_text = "".join(lines)
    internal = _internal_types()
    if not internal:
        return

    # Skip files with [Serializable] — data types serialised by Unity
    if "[Serializable]" in full_text or "[System.Serializable]" in full_text:
        return

    for i, line in enumerate(lines, 1):
        stripped = line.strip()
        m = re.match(
            r"public\s+(sealed\s+|partial\s+)*(class|struct)\s+(\w+)",
            stripped,
        )
        if not m:
            continue

        type_name = m.group(3)

        # Skip all transitive MonoBehaviour / ScriptableObject / LifetimeScope subtypes
        if type_name in _mono_subtypes():
            continue

        # Skip types genuinely referenced from an Editor assembly — there `public` is required
        if type_name in _editor_referenced_names():
            continue

        # Check inheritance on the same line for remaining known bases
        skip_bases = (
            "MonoBehaviour", "ScriptableObject", "PropertyAttribute",
        )
        remainder = stripped[stripped.index(type_name) + len(type_name):]
        if any(base in remainder for base in skip_bases):
            continue

        result.add(Violation(str(path), i, "public-visibility",
            f"'{type_name}' is public — consider internal if not used cross-assembly"))


def _member_type_text(signature: str) -> str:
    """The part of a public member's signature that can name a type: its type and parameter list.

    Drops the member's own name and whatever follows its `=>`, `{` or initializer `=`, since a member may share
    its name with an internal type (`IDiscoWaveSettings DiscoWave => ...`) and a body or initializer exposes
    nothing. A parameter's default value stays: inside the parentheses an `=` does not end the signature.
    """
    depth = 0
    end = len(signature)
    for index, char in enumerate(signature):
        if char == "(":
            depth += 1
        elif char == ")":
            depth -= 1
        elif depth == 0 and (char == "{" or (char == "=" and signature[index + 1:index + 2] != "=")):
            end = index
            break
    head = signature[:end]
    paren = head.find("(")
    if paren >= 0:
        return re.sub(r"\w+\s*(?:<[^()]*>)?\s*$", "", head[:paren]) + head[paren:]
    return re.sub(r"\w+\s*;?\s*$", "", head)


def check_inconsistent_accessibility(path: Path, lines: list[str], result: AuditResult):
    """Detect public members in public types that expose internal types.

    This catches the C# compiler error CS0051 (inconsistent accessibility) before
    it reaches the build.  A public method/constructor/property in a public type
    must not use an internal type as a parameter or return type.
    """
    if is_in_editor(path):
        return

    full_text = "".join(lines)
    internal = _internal_types()
    if not internal:
        return

    # Check if file has a public class/struct
    if not re.search(r"\bpublic\s+(?:sealed\s+|abstract\s+|partial\s+)*(?:class|struct)\s+\w+", full_text):
        return

    # Build a single regex for all internal type names (word-boundary match)
    internal_re = re.compile(r"\b(" + "|".join(re.escape(t) for t in sorted(internal)) + r")\b")

    # Gather multi-line public member signatures
    in_public = False
    sig_lines: list[str] = []
    sig_start = 0

    for i, line in enumerate(lines, 1):
        stripped = line.strip()

        # Skip class/struct/interface/enum declarations
        if re.match(r"(?:public|internal|private|protected)\s+(?:sealed\s+|abstract\s+|partial\s+)*(?:class|struct|interface|enum)\s", stripped):
            continue

        if not in_public:
            if stripped.startswith("public "):
                in_public = True
                sig_start = i
                sig_lines = [stripped]
                # Complete on one line?
                if "{" in stripped or ";" in stripped or "=>" in stripped:
                    in_public = False
                    full_sig = " ".join(sig_lines)
                    m = internal_re.search(_member_type_text(full_sig))
                    if m:
                        result.add(Violation(str(path), sig_start, "inconsistent-accessibility",
                            f"public member exposes internal type '{m.group(1)}'"))
                    sig_lines = []
        else:
            sig_lines.append(stripped)
            if "{" in stripped or ";" in stripped or "=>" in stripped:
                in_public = False
                full_sig = " ".join(sig_lines)
                m = internal_re.search(_member_type_text(full_sig))
                if m:
                    result.add(Violation(str(path), sig_start, "inconsistent-accessibility",
                        f"public member exposes internal type '{m.group(1)}'"))
                sig_lines = []


_CSHARP_KEYWORDS = frozenset({
    'abstract', 'as', 'async', 'await', 'base', 'bool', 'break', 'byte',
    'case', 'catch', 'char', 'checked', 'class', 'const', 'continue',
    'decimal', 'default', 'delegate', 'do', 'double', 'else', 'enum',
    'event', 'explicit', 'extern', 'false', 'finally', 'fixed', 'float',
    'for', 'foreach', 'get', 'goto', 'if', 'implicit', 'in', 'int',
    'interface', 'internal', 'is', 'lock', 'long', 'namespace', 'nameof',
    'new', 'not', 'null', 'object', 'operator', 'out', 'override', 'params',
    'partial', 'private', 'protected', 'public', 'readonly', 'ref', 'return',
    'sbyte', 'sealed', 'set', 'short', 'sizeof', 'stackalloc', 'static',
    'string', 'struct', 'switch', 'this', 'throw', 'true', 'try', 'typeof',
    'uint', 'ulong', 'unchecked', 'unsafe', 'ushort', 'using', 'value',
    'var', 'virtual', 'void', 'volatile', 'when', 'where', 'while', 'yield',
})

# Patterns that recognise local-variable / parameter declarations.
# Each pattern must have exactly one capturing group for the variable name.
_LOCAL_DECL_PATTERNS = [
    # var name = / var name;
    re.compile(r'\bvar\s+([a-z]\w*)\b'),
    # Primitive typed local: int name = / float name, …
    re.compile(
        r'\b(?:int|uint|long|ulong|short|ushort|byte|sbyte|float|double|'
        r'decimal|bool|char|string)\s+([a-z]\w*)\s*[=;,()]'
    ),
    # foreach (AnyType name in …)
    re.compile(r'\bforeach\s*\([^)]*?\s+([a-z]\w*)\s+in\b'),
    # PascalCase type (or interface) + camelCase name — catches both locals and params.
    # Deliberately excludes _field patterns by requiring [a-z] start on the name.
    re.compile(r'\b[A-Z]\w*(?:<[^>]*>)?(?:\[\])?\s+([a-z]\w*)\s*[=;,()]'),
]


def _collect_outer_locals(lines: list[str], start: int, end: int) -> set:
    """
    Return all camelCase names declared as locals or parameters in lines[start:end].
    Used to detect what a lambda at line `end` could be closing over.
    """
    names: set[str] = set()
    for i in range(start, end):
        raw = lines[i]
        stripped = raw.strip()
        if stripped.startswith('//') or stripped.startswith('*'):
            continue
        for pat in _LOCAL_DECL_PATTERNS:
            for m in pat.finditer(raw):
                name = m.group(1)
                if name and name not in _CSHARP_KEYWORDS and len(name) > 1:
                    names.add(name)
    return names


def _lambda_own_params(line: str) -> set:
    """
    Extract the parameter name(s) declared by a lambda on `line`.
    Handles: `x =>`, `_ =>`, `(x, y) =>`, `(Type x, Type y) =>`.
    """
    params: set[str] = set()
    arrow = line.rfind('=>')
    if arrow < 0:
        return params
    before = line[:arrow].strip()
    # Strip any trailing call context: `.Subscribe(`, `.Returns(`  etc.
    # Keep only the part that looks like lambda params (last `(…)` or bare word).
    m = re.search(r'\(([^()]*)\)\s*$', before)
    if m:
        param_list = m.group(1)
    else:
        words = re.findall(r'\b[a-z_]\w*\b', before)
        if words:
            name = words[-1].lstrip('_')
            if name and name not in _CSHARP_KEYWORDS:
                params.add(name)
        return params
    for part in param_list.split(','):
        words = part.strip().split()
        if words:
            name = words[-1].lstrip('_')
            if name and name[0].islower() and name not in _CSHARP_KEYWORDS:
                params.add(name)
    return params


def _lambda_body_captures(body_lines: list[str], candidates: set) -> bool:
    """Return True if any line in body_lines contains a standalone reference to a candidate name."""
    for line in body_lines:
        if line.strip().startswith('//'):
            continue
        for name in candidates:
            if re.search(r'\b' + re.escape(name) + r'\b', line):
                return True
    return False


def check_non_capturing_lambda(path: Path, lines: list[str], result: AuditResult):
    """Large block lambdas (>3 body lines) that close over no outer locals should be named methods.
    Small lambdas (≤3 lines) are fine inline regardless of capture."""
    MAX_BODY_LINES = 3
    SCAN_WINDOW = 150  # lines to scan backward for outer locals
    n = len(lines)
    i = 0
    while i < n:
        raw = lines[i].rstrip()
        if raw.lstrip().startswith('//'):
            i += 1
            continue

        ends_with_arrow = bool(re.search(r'=>\s*$', raw))
        arrow_then_brace = bool(re.search(r'=>\s*\{', raw))

        if not (ends_with_arrow or arrow_then_brace):
            i += 1
            continue

        # Locate the { that opens the block body
        if ends_with_arrow:
            j = i + 1
            while j < n and not lines[j].strip():
                j += 1
            if j >= n or not lines[j].strip().startswith('{'):
                i += 1
                continue
            brace_line = j
        else:
            brace_line = i

        # Walk to the matching closing brace, collecting body lines
        depth = 0
        body_lines: list[str] = []
        started = False
        close_line = brace_line
        k = brace_line
        while k < n:
            for ch in lines[k]:
                if ch == '{':
                    depth += 1
                    started = True
                elif ch == '}':
                    depth -= 1
            if started:
                if k > brace_line:
                    body_lines.append(lines[k])
                if depth == 0:
                    close_line = k
                    break
            k += 1

        if not body_lines:
            i = close_line + 1
            continue

        # Only flag LARGE lambdas — small ones (≤ MAX_BODY_LINES) are fine inline.
        meaningful_lines = sum(
            1 for l in body_lines
            if l.strip() and l.strip() != '{' and not l.strip().startswith('}')
        )
        if meaningful_lines <= MAX_BODY_LINES:
            i = close_line + 1
            continue

        own_params = _lambda_own_params(raw)
        scope_start = max(0, i - SCAN_WINDOW)
        outer_locals = _collect_outer_locals(lines, scope_start, i)
        candidates = outer_locals - own_params

        if not _lambda_body_captures(body_lines, candidates):
            result.add(Violation(str(path), i + 1, "non-capturing-lambda",
                "large block lambda closes over no outer locals — extract to a named method"))

        i = close_line + 1


def check_large_anonymous_functions(path: Path, lines: list[str], result: AuditResult):
    """Block lambdas with more than 3 non-empty body lines should be extracted to named methods."""
    MAX_BODY_LINES = 3
    n = len(lines)
    i = 0
    while i < n:
        stripped = lines[i].rstrip()

        # Skip comment lines
        if stripped.lstrip().startswith("//"):
            i += 1
            continue

        ends_with_arrow = bool(re.search(r'=>\s*$', stripped))
        arrow_then_brace = bool(re.search(r'=>\s*\{', stripped))

        if not (ends_with_arrow or arrow_then_brace):
            i += 1
            continue

        if ends_with_arrow:
            # Find the next non-empty line — it must start with { to be a block lambda
            j = i + 1
            while j < n and not lines[j].strip():
                j += 1
            if j >= n or not lines[j].strip().startswith('{'):
                i += 1
                continue
            brace_line = j
        else:
            brace_line = i

        # Walk from the opening brace to the matching closing brace, counting body lines
        depth = 0
        body_lines = 0
        started = False
        k = brace_line
        while k < n:
            for ch in lines[k]:
                if ch == '{':
                    depth += 1
                    started = True
                elif ch == '}':
                    depth -= 1
            if started and depth == 0:
                break
            if started and k > brace_line and lines[k].strip():
                body_lines += 1
            k += 1

        if body_lines > MAX_BODY_LINES:
            result.add(Violation(str(path), i + 1, "large-lambda",
                f"anonymous function body has {body_lines} lines — extract to a named method"))

        i += 1


def check_multiple_blank_lines(path: Path, lines: list[str], result: AuditResult):
    """No two or more consecutive blank lines — a single blank line is enough to separate segments."""
    consecutive = 0
    for i, line in enumerate(lines, 1):
        if line.strip() == "":
            consecutive += 1
            if consecutive == 2:
                result.add(Violation(str(path), i, "multiple-blank-lines",
                    "two or more consecutive blank lines — use a single blank line", fixable=True))
        else:
            consecutive = 0


def check_trailing_newlines(path: Path, lines: list[str], result: AuditResult):
    """File must end with exactly one newline — no trailing blank lines."""
    if not lines:
        return
    trailing = 0
    for line in reversed(lines):
        if line.strip() == "":
            trailing += 1
        else:
            break
    if trailing > 0:
        result.add(Violation(str(path), len(lines), "trailing-newlines",
            f"{trailing} trailing blank line(s) at end of file", fixable=True))


def check_repeated_accessor(path: Path, lines: list[str], result: AuditResult):
    """Flag calls where 3+ arguments are accessed from the same object (e.g. obj.A, obj.B, obj.C).

    This suggests the callee should accept the object directly instead of
    unpacking every property at the call site.
    """
    # Join continuation lines to reconstruct multi-line call expressions.
    # A simple heuristic: if a line ends with ',' and the next is indented
    # more, it is a continuation.
    joined: list[tuple[int, str]] = []  # (start_line, full_text)
    buf: list[str] = []
    start = 1

    for i, raw in enumerate(lines, 1):
        stripped = raw.rstrip()
        if not buf:
            start = i
        buf.append(stripped)
        # Continue joining while the line ends with ',' or the expression is
        # clearly not finished (open parens).
        open_parens = sum(s.count("(") - s.count(")") for s in buf)
        if open_parens <= 0:
            joined.append((start, " ".join(b.strip() for b in buf)))
            buf = []

    if buf:
        joined.append((start, " ".join(b.strip() for b in buf)))

    # Pattern: extract the argument list inside the outermost parentheses of a
    # method call.  We look for ident( ... ) where ... contains commas.
    call_re = re.compile(r"\w+\s*\((.+)\)")
    accessor_re = re.compile(r"^([\w]+)\.\w+$")

    # Value-type accessors like position.x, rect.width, color.r are fine to unpack.
    IGNORE_PREFIXES = {"position", "rect", "c", "color", "col", "row", "v", "p"}

    for line_no, text in joined:
        # A delegating constructor initializer (": this(...)" / ": base(...)") IS the
        # designated place to unpack one type's fields into another — not a lazy call site.
        if re.match(r':\s*(this|base)\b', text.strip()):
            continue

        m = call_re.search(text)
        if not m:
            continue

        args_str = m.group(1)
        # Cheap split — won't handle nested calls perfectly but good enough for
        # the `settings.X, settings.Y, …` pattern.
        args = [a.strip() for a in args_str.split(",")]

        # Count args that share the same prefix.
        prefix_runs: dict[str, int] = {}
        for arg in args:
            am = accessor_re.match(arg)
            if am:
                prefix = am.group(1)
                prefix_runs[prefix] = prefix_runs.get(prefix, 0) + 1

        for prefix, count in prefix_runs.items():
            # Skip single-char, numeric, or known value-type prefixes.
            if len(prefix) <= 1 or prefix.isdigit() or prefix in IGNORE_PREFIXES:
                continue
            if count >= 5:
                result.add(Violation(str(path), line_no, "repeated-accessor",
                    f"{count} arguments read from '{prefix}' — consider passing the object directly"))


def check_config_asset_cache(path: Path, lines: list[str], result: AuditResult):
    """Editor code must use EditorAssetCache<T> instead of inline FindAssets+LoadAssetAtPath for config SOs.

    Editor files only. EditorAssetCache<T> lives in the editor-only
    com.balloonparty.editorui package (ConfigAssetCache was migrated there in
    3cf1daf2), so #if UNITY_EDITOR blocks inside runtime files CANNOT reference
    it and are exempt — a runtime assembly can't depend on an editor assembly.
    Flags FindAssets("t:TypeName") followed by LoadAssetAtPath within a short
    window — the telltale sign of a manual config-SO lookup that should use
    EditorAssetCache<T>.  Standalone FindAssets calls iterating many assets
    (e.g. t:Texture2D) are intentionally excluded, and so are t:Prefab lookups:
    EditorAssetCache<T> only holds ScriptableObjects, so a prefab has no cache to use.
    """
    if path.name == "EditorAssetCache.cs":
        return

    if not is_in_editor(path):
        return

    find_re = re.compile(r'AssetDatabase\.FindAssets\s*\(\s*["\$].*t:(?!Prefab\b)')
    load_re = re.compile(r'AssetDatabase\.LoadAssetAtPath\s*<')

    WINDOW = 15
    find_lines: list[int] = []
    load_lines: set[int] = set()

    for i, line in enumerate(lines):
        if find_re.search(line):
            find_lines.append(i)
        if load_re.search(line):
            load_lines.add(i)

    for fi in find_lines:
        for j in range(fi + 1, min(fi + WINDOW, len(lines))):
            if j in load_lines:
                result.add(Violation(str(path), fi + 1, "config-asset-cache",
                    "use EditorAssetCache<T> instead of inline FindAssets + LoadAssetAtPath"))
                break


def check_mutable_collection_param(path: Path, lines: list[str], result: AuditResult):
    """Flag method parameters using mutable collection types when never mutated.

    If a parameter is declared as a mutable collection (List<T>, Dictionary<K,V>,
    HashSet<T>, IList<T>, ICollection<T>, IDictionary<K,V>) but the method body
    never calls mutating methods on it, it should use the read-only equivalent.
    Only checks actual method/constructor parameters, not field declarations.
    """
    # Mutable type pattern → (read-only suggestion, type-specific mutators)
    _COLLECTION_TYPES: list[tuple[re.Pattern, str, tuple[str, ...]]] = [
        (
            re.compile(r'\bList<[^>]+>\s+(\w+)'),
            'IReadOnlyList<T>',
            ('.Add(', '.AddRange(', '.Remove(', '.RemoveAt(', '.RemoveAll(',
             '.Insert(', '.InsertRange(', '.Clear(', '.Sort(', '.Reverse(',
             '.CopyTo(', '.RemoveRange(', '.TrimExcess('),
        ),
        (
            re.compile(r'\bIList<[^>]+>\s+(\w+)'),
            'IReadOnlyList<T>',
            ('.Add(', '.Remove(', '.RemoveAt(', '.Insert(', '.Clear('),
        ),
        (
            re.compile(r'\bDictionary<[^>]+>\s+(\w+)'),
            'IReadOnlyDictionary<K,V>',
            ('.Add(', '.TryAdd(', '.Remove(', '.Clear('),
        ),
        (
            re.compile(r'\bIDictionary<[^>]+>\s+(\w+)'),
            'IReadOnlyDictionary<K,V>',
            ('.Add(', '.TryAdd(', '.Remove(', '.Clear('),
        ),
        (
            re.compile(r'\bICollection<[^>]+>\s+(\w+)'),
            'IReadOnlyCollection<T>',
            ('.Add(', '.Remove(', '.Clear('),
        ),
        # HashSet<T> is excluded — no IReadOnlySet<T> in Unity's .NET profile,
        # and IReadOnlyCollection<T> lacks .Contains() (O(1) → O(n) regression).
    ]

    # Receiver methods that don't mutate. A param used as the receiver of anything ELSE
    # (e.g. a mutating extension like SwapRemoveAt) can't be proven read-only, so we don't flag it.
    readonly_methods = {
        "Count", "Contains", "ContainsKey", "ContainsValue", "IndexOf", "LastIndexOf",
        "GetEnumerator", "ToArray", "ToList", "BinarySearch", "Find", "FindIndex",
        "FindLast", "FindLastIndex", "FindAll", "Exists", "TrueForAll", "ConvertAll",
        "AsReadOnly", "TryGetValue", "GetValueOrDefault", "Equals", "GetHashCode",
        "GetType", "ToString", "Any", "All", "First", "FirstOrDefault", "Where", "Select",
    }

    # Method/constructor signature pattern — must have an access modifier or known keyword
    method_sig_re = re.compile(
        r'^\s*(?:public|private|protected|internal|static|override|virtual|abstract|async|sealed|new|extern|\s)*'
        r'(?:[\w<>\[\],.?\s]+)\s+\w+\s*(?:<[^>]*>)?\s*\('
    )

    n = len(lines)
    i = 0
    while i < n:
        stripped = lines[i].strip()

        # Skip non-method lines
        if stripped.startswith('//') or stripped.startswith('*') or stripped.startswith('['):
            i += 1
            continue

        # Must look like a method signature line (has parens, not a field or property)
        if '(' not in stripped or stripped.endswith(';'):
            i += 1
            continue

        # Must match method/constructor signature pattern
        if not method_sig_re.match(stripped):
            if not re.match(r'^\s*(?:public|private|protected|internal)\s+\w+\s*\(', stripped):
                i += 1
                continue

        # Extract only the parameter portion (inside the parens) to avoid matching return types
        sig_end = i
        depth = lines[i].count('(') - lines[i].count(')')
        sig_text = lines[i]
        while depth > 0 and sig_end + 1 < n:
            sig_end += 1
            sig_text += lines[sig_end]
            depth += lines[sig_end].count('(') - lines[sig_end].count(')')

        paren_start = sig_text.index('(')
        params_text = sig_text[paren_start:]

        # Collect all mutable collection parameter names and their metadata
        # Each entry: (line_index, param_name, readonly_suggestion, mutators)
        all_params: list[tuple[int, str, str, tuple[str, ...]]] = []
        for param_re, suggestion, mutators in _COLLECTION_TYPES:
            for m in param_re.finditer(params_text):
                match_pos = paren_start + m.start()
                chars_so_far = 0
                param_line_idx = i
                for li in range(i, sig_end + 1):
                    chars_so_far += len(lines[li])
                    if match_pos < chars_so_far:
                        param_line_idx = li
                        break
                all_params.append((param_line_idx, m.group(1), suggestion, mutators))

        if not all_params:
            i = sig_end + 1
            continue

        # Find the opening brace of the method body
        body_start = sig_end + 1
        while body_start < n and not lines[body_start].strip().startswith('{'):
            if lines[body_start].strip().startswith('=>'):
                break
            body_start += 1

        if body_start >= n:
            i = body_start
            continue

        # Walk to the matching closing brace to delimit the body
        brace_depth = 0
        body_end = body_start
        for j in range(body_start, n):
            brace_depth += lines[j].count('{') - lines[j].count('}')
            if brace_depth <= 0 and j > body_start:
                body_end = j
                break
        else:
            body_end = n - 1

        body_text = ''.join(lines[body_start:body_end + 1])

        for param_line, param_name, suggestion, mutators in all_params:
            mutated = False
            for mut in mutators:
                # Allow a null-conditional receiver (param?.Add(...)) to count too.
                if f'{param_name}{mut}' in body_text or f'{param_name}?{mut}' in body_text:
                    mutated = True
                    break
            # Indexed assignment: param[...] = (but not ==)
            if not mutated and re.search(rf'\b{re.escape(param_name)}\s*\[[^\]]*\]\s*=[^=]', body_text):
                mutated = True
            # Tuple swap: (param[...], ...) = ...
            if not mutated and re.search(rf'\({re.escape(param_name)}\s*\[', body_text):
                mutated = True
            # Receiver of a non-read-only method/extension call (e.g. list.SwapRemoveAt(...)).
            if not mutated:
                for call in re.finditer(rf'\b{re.escape(param_name)}\??\.(\w+)\s*\(', body_text):
                    if call.group(1) not in readonly_methods:
                        mutated = True
                        break
            # Passed through as a bare argument/return value to another call in this method —
            # the callee may mutate it, and we can't see into it here, so don't assume read-only.
            if not mutated:
                for m in re.finditer(rf'\b{re.escape(param_name)}\b', body_text):
                    start, end = m.span()
                    if start > 0 and body_text[start - 1] == '.':
                        continue
                    if body_text[end:end + 3].lstrip()[:1] in (',', ')', ';'):
                        mutated = True
                        break
            # IReadOnlyCollection lacks .Contains() — skip ICollection params that use it.
            if not mutated and suggestion == 'IReadOnlyCollection<T>':
                if f'{param_name}.Contains(' in body_text:
                    continue

            if not mutated:
                result.add(Violation(str(path), param_line + 1, "mutable-param",
                    f"'{param_name}' is never mutated — use {suggestion}"))

        i = body_end + 1


# ─── Rule registry ───────────────────────────────────────────────────────────

RULES: dict[str, callable] = {
    "namespace":         check_namespace,
    "braces":            check_braces_required,
    "allman":            check_allman_braces,
    "block-comments":    check_block_comment_headers,
    "redundant-comments":check_redundant_comments,
    "coroutines":        check_start_coroutine,
    "timescale-writes":  check_time_scale_writes,
    "magic-strings":     check_magic_strings,
    "addto-poolable":    check_addto_this_in_poolable,
    "instantiate":       check_object_instantiate,
    "member-ordering":   check_member_ordering,
    "method-ordering":   check_method_ordering,
    "cognitive-complexity": check_cognitive_complexity,
    "dotween-poolable":  check_dotween_kill_poolable,
    "inject-on-field":   check_inject_on_field,
    "public-visibility": check_public_visibility,
    "accessibility":     check_inconsistent_accessibility,
    "repeated-accessor": check_repeated_accessor,
    "large-lambda":      check_large_anonymous_functions,
    "non-capturing-lambda": check_non_capturing_lambda,
    "blank-lines":       check_multiple_blank_lines,
    "trailing-newlines": check_trailing_newlines,
    "config-asset-cache": check_config_asset_cache,
    "mutable-param":     check_mutable_collection_param,
}

# Rules that don't operate on individual files
META_RULES: dict[str, callable] = {
    "missing-readme": check_missing_readmes,
}


# ─── Auto-fix implementations ───────────────────────────────────────────────

def fix_namespace(path: Path, lines: list[str]) -> list[str]:
    """Fix namespace to match folder structure."""
    expected = expected_namespace(path)
    fixed = []
    for line in lines:
        m = re.match(r"^(\s*)namespace\s+([\w.]+)", line)
        if m:
            indent = m.group(1)
            fixed.append(f"{indent}namespace {expected}\n")
        else:
            fixed.append(line)
    return fixed


def fix_multiple_blank_lines(path: Path, lines: list[str]) -> list[str]:
    """Collapse runs of 2+ consecutive blank lines into a single blank line."""
    fixed = []
    blank_run = 0
    for line in lines:
        if line.strip() == "":
            blank_run += 1
            if blank_run <= 1:
                fixed.append(line)
        else:
            blank_run = 0
            fixed.append(line)
    return fixed


def fix_trailing_newlines(path: Path, lines: list[str]) -> list[str]:
    """Strip all trailing blank lines, keeping exactly one terminating newline."""
    while lines and lines[-1].strip() == "":
        lines = lines[:-1]
    if lines and not lines[-1].endswith("\n"):
        lines[-1] += "\n"
    return lines


def fix_block_comment_headers(path: Path, lines: list[str]) -> list[str]:
    """Remove block comment header lines (// ====, // ----, etc.)."""
    return [line for line in lines if not _BLOCK_COMMENT_HEADER_RE.match(line)]


def fix_redundant_comments(path: Path, lines: list[str]) -> list[str]:
    """Remove redundant comment lines (// constructor, // fields, etc.)."""
    return [line for line in lines if not _REDUNDANT_COMMENT_RE.match(line)]


def fix_allman_braces(path: Path, lines: list[str]) -> list[str]:
    """Split a trailing { onto its own line (Allman brace style)."""
    code = _code_view(lines)
    out = []
    for i, line in enumerate(lines):
        split = _allman_split(line, code[i])
        if split is None:
            out.append(line)
            continue
        _, indent, code_part = split
        out.append(indent + code_part + "\n")
        out.append(indent + "{\n")
    return out


def fix_braces_required(path: Path, lines: list[str]) -> list[str]:
    """Wrap braceless control-flow bodies in { }. Insertions are applied bottom-up so
    earlier line indices stay valid."""
    out = list(lines)
    for ctrl, body in reversed(list(_braceless_bodies(_code_view(lines)))):
        indent = lines[ctrl][:len(lines[ctrl]) - len(lines[ctrl].lstrip())]
        out.insert(body, indent + "{\n")
        out.insert(body + 2, indent + "}\n")
    return out


# Ordered pipeline: each entry is (violation-rule-name, fixer-function).
# fix_trailing_newlines and fix_multiple_blank_lines run last so comment-deletion
# fixers cannot re-introduce trailing gaps that escape cleanup.
_FIXER_PIPELINE: list[tuple[str, callable]] = [
    ("namespace-mismatch",    fix_namespace),
    ("allman-braces",         fix_allman_braces),
    ("braces-required",       fix_braces_required),
    ("block-comment-header",  fix_block_comment_headers),
    ("redundant-comment",     fix_redundant_comments),
    ("multiple-blank-lines",  fix_multiple_blank_lines),
    ("trailing-newlines",     fix_trailing_newlines),
]


def run_fix(result: AuditResult):
    """Apply auto-fixes for all fixable violations, processing each file through
    the full fixer pipeline so multiple fixes compose cleanly."""
    files_rules: dict[str, set[str]] = {}
    for v in result.violations:
        if v.fixable:
            files_rules.setdefault(v.file, set()).add(v.rule)

    fixed_count = 0
    for fpath, rules in sorted(files_rules.items()):
        path = Path(fpath)
        lines = read_lines(path)
        original = list(lines)

        for rule, fixer in _FIXER_PIPELINE:
            # Always run blank-line and trailing-newline passes last — comment
            # deletions may introduce gaps or a bare trailing blank that needs cleanup.
            if rule in rules or rule in ("multiple-blank-lines", "trailing-newlines"):
                lines = fixer(path, lines)

        if lines != original:
            with open(path, "w", encoding="utf-8") as f:
                f.writelines(lines)
            fixed_count += 1
            applied = sorted(rules)
            print(f"  FIXED [{', '.join(applied)}] in {os.path.relpath(fpath, SOURCE_ROOT)}")

    print(f"\n  Auto-fixed {fixed_count} file(s).")


# ─── Main ────────────────────────────────────────────────────────────────────

def run_audit(rule_filter: Optional[str] = None, file_filter: Optional[str] = None) -> AuditResult:
    result = AuditResult()

    # Separator-agnostic so a caller can pass either slash style. The pre-commit hook feeds
    # git's forward-slash paths, which never matched a Windows backslash path — the filter
    # silently selected zero files and the audit reported success on an unchecked commit.
    needle = file_filter.replace("\\", "/") if file_filter else None

    # Per-file rules
    for path in cs_files(SOURCE_ROOT):
        if needle and needle not in str(path).replace("\\", "/"):
            continue

        result.scanned += 1
        lines = read_lines(path)

        for name, check_fn in RULES.items():
            if rule_filter and rule_filter != name:
                continue
            check_fn(path, lines, result)

    # Meta rules
    if not file_filter:
        for name, check_fn in META_RULES.items():
            if rule_filter and rule_filter != name:
                continue
            check_fn(result)

    return result


def _print_report(result: AuditResult):
    by_file: dict[str, list[Violation]] = {}
    for v in result.violations:
        by_file.setdefault(v.file, []).append(v)

    for fpath in sorted(by_file):
        rel = os.path.relpath(fpath, SOURCE_ROOT)
        print(f"\n{rel}")
        for v in sorted(by_file[fpath], key=lambda v: v.line):
            print(f"  {v.line:4d}  {v.tag():14s}  {v.rule:25s}  {v.message}")

    print(result.summary())


def main():
    parser = argparse.ArgumentParser(description="BalloonParty Code Style Auditor")
    parser.add_argument("--fix", action="store_true",
                        help="Auto-fix safe issues (allman braces, braces-required, "
                             "block/redundant comments, blank lines, namespace)")
    parser.add_argument("--strict", action="store_true",
                        help="Treat warnings as errors (fail the run on any finding)")
    parser.add_argument("--rule", type=str, default=None,
                        help=f"Run only one rule. Available: {', '.join(sorted(list(RULES) + list(META_RULES)))}")
    parser.add_argument("--file", type=str, default=None, help="Audit only files matching this substring")
    args = parser.parse_args()

    print(f"Scanning {SOURCE_ROOT} ...")
    result = run_audit(rule_filter=args.rule, file_filter=args.file)

    # A --file that matches nothing used to print "No violations found!" and exit 0 — the audit
    # reporting success on a file it never opened. That is how the pre-commit hook silently passed
    # for months, and it is exactly what --file is most often pointed at: a path under Assets/Tests,
    # which SOURCE_ROOT does not cover at all.
    if args.file and result.scanned == 0:
        print(f"\n  ⚠️   '{args.file}' matched no .cs file under {SOURCE_ROOT} — nothing was audited.",
              file=sys.stderr)
        print("      Only Assets/Source is scanned; paths outside it (e.g. Assets/Tests) never match.",
              file=sys.stderr)
        sys.exit(2)

    if args.fix and any(v.fixable for v in result.violations):
        print("\nApplying auto-fixes...")
        run_fix(result)
        # Re-audit so the report and exit code reflect what actually remains.
        result = run_audit(rule_filter=args.rule, file_filter=args.file)

    if not result.violations:
        print(f"\n  ✅  No violations found! ({result.scanned} file(s) audited)")
        return

    _print_report(result)

    blocking = result.errors() or (args.strict and result.warnings())
    if blocking:
        sys.exit(1)


if __name__ == "__main__":
    main()
