#!/usr/bin/env python3
"""Tests for style_audit.py — fixture snippets paired with the violations they must (and must
not) produce. Pure-Python, no pytest. Run:  python3 Tools/test_style_audit.py

Each check is exercised in isolation: a snippet is fed to one rule's check function and the
violation lines for that rule are compared against expectations. Globals that depend on a full
tree scan (lifecycle types, editor-referenced names, internal types) are stubbed per test so the
suite is hermetic and fast."""

import pathlib
import sys

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
import style_audit as A  # noqa: E402

_results = {"pass": 0, "fail": 0}


def _violations(rule, snippet, *, path="Foo/Bar.cs", lifecycle=None, editor_names=None,
                internal=None, mono=None):
    if lifecycle is not None:
        A._LIFECYCLE_TYPES = set(lifecycle)
    if editor_names is not None:
        A._EDITOR_REFERENCED_NAMES = set(editor_names)
    if internal is not None:
        A._INTERNAL_TYPES = set(internal)
    if mono is not None:
        A._MONO_SUBTYPES = set(mono)
    lines = snippet.splitlines(keepends=True)
    res = A.AuditResult()
    A.RULES[rule](A.SOURCE_ROOT / path, lines, res)
    return res


def expect_lines(label, rule, snippet, want_lines, **kw):
    # Only one check runs, so every violation came from it — no need to match the
    # registry key against the (sometimes different) Violation.rule string.
    res = _violations(rule, snippet, **kw)
    got = sorted(v.line for v in res.violations)
    _record(label, got, sorted(want_lines))


def expect_severity(label, rule, snippet, want_sev, **kw):
    res = _violations(rule, snippet, **kw)
    sev = res.violations[0].severity if res.violations else None
    _record(label, sev, want_sev)


def _record(label, got, want):
    ok = got == want
    _results["pass" if ok else "fail"] += 1
    print(f"  [{'ok  ' if ok else 'FAIL'}] {label}")
    if not ok:
        print(f"          got={got}  want={want}")


def expect_fix_output(label, fixfn, snippet, want):
    fixed = "".join(fixfn(A.SOURCE_ROOT / "Foo/Bar.cs", snippet.splitlines(keepends=True)))
    _record(label, fixed, want)


def expect_fix_clears(label, fixfn, rule, snippet):
    # Round-trip: a fixer's output must pass the matching check — the strongest guard that
    # detection and fix share one predicate and can't drift.
    fixed = fixfn(A.SOURCE_ROOT / "Foo/Bar.cs", snippet.splitlines(keepends=True))
    res = A.AuditResult()
    A.RULES[rule](A.SOURCE_ROOT / "Foo/Bar.cs", fixed, res)
    _record(label, [v.line for v in res.violations], [])


# ── member-ordering ───────────────────────────────────────────────────────────

# Regression: a nested `readonly struct` must NOT be read as a readonly field after a property.
expect_lines("member-ordering: nested readonly struct is not a field", "member-ordering", """\
namespace N
{
    internal class Bus
    {
        private readonly int _x = 0;
        internal int X => _x;
        internal readonly struct Impact
        {
            internal readonly int A;
        }
    }
}
""", [])

expect_lines("member-ordering: mutable field before readonly is flagged", "member-ordering", """\
namespace N
{
    internal class C
    {
        private bool _active;
        private readonly int _count = 0;
    }
}
""", [6])

# A property declared after a method belongs in the top block — flag it.
expect_lines("member-ordering: property after a method is flagged", "member-ordering", """\
namespace N
{
    internal class C
    {
        private int _x;

        private void Foo() { }

        public int X => _x;
    }
}
""", [9])

# Constructors count too — properties must precede them: fields → properties → ctor → methods.
expect_lines("member-ordering: property after a constructor is flagged", "member-ordering", """\
namespace N
{
    internal class C
    {
        private readonly int _x;

        public C(int x)
        {
            _x = x;
        }

        public int X => _x;
    }
}
""", [12])

# A multi-line field initialiser whose continuation looks like a call (new(new Key(...))) must not be
# mistaken for a method that would flag the property below it.
expect_lines("member-ordering: multi-line initialiser is not a method", "member-ordering", """\
namespace N
{
    internal class C
    {
        private readonly Curve _c =
            new(new Key(0f, 0f), new Key(1f, 1f));

        public int X => 0;
    }
}
""", [])

# A property inside an #if branch below the class's methods is its own ordering context — allowed.
expect_lines("member-ordering: property in an #if branch below methods is allowed", "member-ordering", """\
namespace N
{
    internal class C
    {
        private int _x;

        public void Foo() { }

#if UNITY_EDITOR
        public int Editor => _x;
#endif
    }
}
""", [])

# ...but within that branch the rule still holds: a property after a method inside the #if is flagged.
expect_lines("member-ordering: property after a method inside an #if is flagged", "member-ordering", """\
namespace N
{
    internal class C
    {
        private int _x;

#if UNITY_EDITOR
        private void Foo() { }

        public int Editor => _x;
#endif
    }
}
""", [10])

# ── method-ordering (warning severity) ────────────────────────────────────────

expect_severity("method-ordering is a warning", "method-ordering", """\
namespace N
{
    internal class V
    {
        public void A() { }
        private void Awake() { }
    }
}
""", "warning", lifecycle={"V"})

expect_lines("method-ordering: lifecycle after method (MonoBehaviour)", "method-ordering", """\
namespace N
{
    internal class V
    {
        public void DoThing() { }
        private void Awake() { }
    }
}
""", [6], lifecycle={"V"})

expect_lines("method-ordering: correct order is clean", "method-ordering", """\
namespace N
{
    internal class V
    {
        private void Awake() { }
        private void Update() { }
        public void DoThing() { }
    }
}
""", [], lifecycle={"V"})

expect_lines("method-ordering: lifecycle call-order (Update before Awake)", "method-ordering", """\
namespace N
{
    internal class V
    {
        private void Update() { }
        private void Awake() { }
    }
}
""", [6], lifecycle={"V"})

# In a non-MonoBehaviour, Start()/Update() are plain methods, not lifecycle — so no flag.
expect_lines("method-ordering: Start() in plain class is not lifecycle", "method-ordering", """\
namespace N
{
    internal class Controller
    {
        public void DoThing() { }
        public void Start() { }
    }
}
""", [], lifecycle=set())

expect_lines("method-ordering: constructor after method is flagged", "method-ordering", """\
namespace N
{
    internal class C
    {
        public void DoThing() { }
        public C() { }
    }
}
""", [6], lifecycle=set())

# ── braces / allman / namespace / coroutines / magic-strings ──────────────────

expect_lines("braces-required: braceless if", "braces", """\
namespace N
{
    internal class C
    {
        private void M()
        {
            if (true)
                return;
        }
    }
}
""", [7])

expect_lines("allman: opening brace on same line", "allman", """\
namespace N
{
    internal class C {
    }
}
""", [3])

expect_lines("namespace: mismatch flagged", "namespace", """\
namespace Wrong.Namespace
{
    internal class C
    {
    }
}
""", [1], path="Foo/Bar.cs")

expect_lines("coroutines: IEnumerator usage", "coroutines", """\
namespace N
{
    internal class C
    {
        private IEnumerator Run()
        {
            yield return null;
        }
    }
}
""", [5])

expect_lines("magic-strings: uncached SetTrigger literal", "magic-strings", """\
namespace N
{
    internal class C
    {
        private void M()
        {
            _animator.SetTrigger("Jump");
        }
    }
}
""", [7])

# Comment/string stripping: a SetTrigger mentioned only in a comment must NOT flag.
expect_lines("magic-strings: commented example is ignored", "magic-strings", """\
namespace N
{
    internal class C
    {
        private void M()
        {
            // old: _animator.SetTrigger("Jump");
            var x = 1;
        }
    }
}
""", [])

# A brace inside a string initializer must not corrupt member-ordering's brace depth — without
# the code-view the "}" would close the class early and the readonly-after-mutable goes unseen.
expect_lines("member-ordering: brace in string doesn't corrupt depth", "member-ordering", """\
namespace N
{
    internal class C
    {
        private readonly string _x = "}";
        private bool _active;
        private readonly int _y = 0;
    }
}
""", [7])

# ── severity model ────────────────────────────────────────────────────────────

expect_severity("braces is an error", "braces", """\
namespace N
{
    internal class C
    {
        private void M()
        {
            if (true)
                return;
        }
    }
}
""", "error")

expect_severity("public-visibility is a warning", "public-visibility", """\
namespace N
{
    public class Unreferenced
    {
    }
}
""", "warning", internal={"Dummy"}, mono=set(), editor_names=set())

expect_lines("public-visibility: skipped when referenced cross-assembly", "public-visibility", """\
namespace N
{
    public class Shared
    {
    }
}
""", [], internal={"Dummy"}, mono=set(), editor_names={"Shared"})

# ── mutable-param ──────────────────────────────────────────────────────────────

# A param mutated only through a (mutating) extension method must NOT be told to become
# read-only — the extension requires the concrete List<T>.
expect_lines("mutable-param: mutating extension receiver is not flagged", "mutable-param", """\
namespace N
{
    internal class C
    {
        private void M(List<int> items)
        {
            items.SwapRemoveAt(0);
        }
    }
}
""", [])

expect_lines("mutable-param: read-only param is flagged", "mutable-param", """\
namespace N
{
    internal class C
    {
        private bool M(List<int> items)
        {
            return items.Contains(5);
        }
    }
}
""", [5])

expect_lines("mutable-param: passed through as an argument to another call is not flagged", "mutable-param", """\
namespace N
{
    internal class C
    {
        private void M(List<int> items)
        {
            Helper(items);
        }

        private void Helper(List<int> items)
        {
            items.Add(1);
        }
    }
}
""", [])

expect_lines("mutable-param: null-conditional mutator call is not flagged", "mutable-param", """\
namespace N
{
    internal class C
    {
        private void M(List<int> items)
        {
            items?.Add(1);
        }
    }
}
""", [])


# ── repeated accessor ──────────────────────────────────────────────────────────

expect_lines("repeated-accessor: 5+ same-prefix args at a call site is flagged", "repeated-accessor", """\
namespace N
{
    internal class C
    {
        private void M(Context context)
        {
            Helper(context.A, context.B, context.C, context.D, context.E);
        }
    }
}
""", [7])

expect_lines("repeated-accessor: delegating constructor unpacking is not flagged", "repeated-accessor", """\
namespace N
{
    internal readonly struct S
    {
        public S(int a, int b, int c, int d, int e)
        {
        }

        public S(Context context)
            : this(context.A, context.B, context.C, context.D, context.E)
        {
        }
    }
}
""", [])


# ── cognitive complexity ──────────────────────────────────────────────────────


def _cc_tests():
    # while(+1) > for(+1+1) > if(+1+2): nested breaks accrue the nesting depth.
    body = [
        "while (a)\n", "{\n",
        "    for (var i = 0; i < n; i++)\n", "    {\n",
        "        if (x)\n", "        {\n",
        "            Do();\n",
        "        }\n", "    }\n", "}\n",
    ]
    _record("cognitive score: nested while>for>if == 6", A._cognitive_score(body), 6)
    # flat sequence of three ifs: +1 each, no nesting term.
    flat = ["if (a)\n", "{\n", "}\n", "if (b)\n", "{\n", "}\n", "if (c)\n", "{\n", "}\n"]
    _record("cognitive score: three flat ifs == 3", A._cognitive_score(flat), 3)
    # boolean operators add one each.
    _record("cognitive score: && and || count", A._cognitive_score(["if (a && b || c)\n", "{\n", "}\n"]), 3)


# ── fixers (shared predicates: fix output must pass the matching check) ────────

expect_fix_output("fix braces: wraps a braceless if", A.fix_braces_required,
                  "if (x)\n    Foo();\n",
                  "if (x)\n{\n    Foo();\n}\n")

expect_fix_clears("round-trip: braces fix clears braces check", A.fix_braces_required, "braces",
                  "if (x)\n    Foo();\n")

expect_fix_clears("round-trip: allman fix clears allman check", A.fix_allman_braces, "allman",
                  "internal class C {\n}\n")

expect_fix_clears("round-trip: block-comment fix clears its check",
                  A.fix_block_comment_headers, "block-comments",
                  "// ======== Section ========\nvar x = 1;\n")

expect_fix_clears("round-trip: redundant-comment fix clears its check",
                  A.fix_redundant_comments, "redundant-comments",
                  "// constructor\npublic C() { }\n")


# ── cross-assembly helpers ────────────────────────────────────────────────────


def _helper_tests():
    _cc_tests()
    # _code_view / _decommented preserve line count and blank the right things.
    sample = ['class C\n', '{\n', '    /* a\n', '       b */\n',
              '    var s = @"x{\n', '    y}";\n', '}\n']
    _record("code_view preserves line count", len(A._code_view(sample)), len(sample))
    _record("code_view blanks string quotes", '"' in "".join(A._code_view(sample)), False)
    _record("decommented keeps string content", '"' in "".join(A._decommented(sample)), True)

    label = "strip: type name only in a comment/string is not 'referenced'"
    cleaned = A._strip_comments_and_strings(
        '// MentionedInComment\nvar s = "AlsoString";\nvar c = new RealUse<int>();\n')
    import re
    ident = re.compile(r"[A-Za-z_]\w*")
    new_before = re.compile(r"\bnew\s+$")
    found = set()
    for m in ident.finditer(cleaned):
        t = m.group()
        if not t[0].isupper():
            continue
        st, en = m.start(), m.end()
        if st > 0 and cleaned[st - 1] == ".":
            continue
        if en < len(cleaned) and cleaned[en] == "(" and not new_before.search(cleaned[max(0, st - 12):st]):
            continue
        found.add(t)
    _record(label, ("MentionedInComment" in found, "AlsoString" in found, "RealUse" in found),
             (False, False, True))


# --- timescale-writes ---------------------------------------------------------
expect_lines("timescale: direct assignment flagged", "timescale-writes", """\
namespace BalloonParty.X
{
    internal class C
    {
        private void F()
        {
            Time.timeScale = 0f;
        }
    }
}
""", [7])

expect_lines("timescale: lambda setter flagged", "timescale-writes", """\
namespace BalloonParty.X
{
    internal class C
    {
        private void F()
        {
            DOTween.To(() => Time.timeScale, x => Time.timeScale = x, 1f, 0.4f);
        }
    }
}
""", [7])

expect_lines("timescale: reads and comparisons allowed", "timescale-writes", """\
namespace BalloonParty.X
{
    internal class C
    {
        private void F()
        {
            var t = Time.timeScale;
            if (Time.timeScale == 0f)
            {
                return;
            }
        }
    }
}
""", [])

expect_lines("asset-cache: config SO lookup flagged", "config-asset-cache", """\
internal static class C
{
    private static void F()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:RunConfig"))
        {
            var asset = AssetDatabase.LoadAssetAtPath<RunConfig>(AssetDatabase.GUIDToAssetPath(guid));
        }
    }
}
""", [5], path="Editor/C.cs")

expect_lines("asset-cache: prefab lookup exempt (the cache holds only SOs)", "config-asset-cache", """\
internal static class C
{
    private static void F()
    {
        foreach (var guid in AssetDatabase.FindAssets("LevelUp t:Prefab"))
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
        }
    }
}
""", [], path="Editor/C.cs")

expect_lines("timescale: TimeScaleService itself exempt", "timescale-writes", """\
namespace BalloonParty.Shared.Pause
{
    internal sealed class TimeScaleService
    {
        private void Apply()
        {
            Time.timeScale = 1f;
        }
    }
}
""", [], path="Shared/Pause/TimeScaleService.cs")

expect_lines("accessibility: a property of an internal type is flagged", "accessibility", """\
namespace BalloonParty.Foo
{
    public class Config
    {
        public DiscoWave Wave => _wave;
    }
}
""", [5], internal=["DiscoWave"])

expect_lines("accessibility: a property named like an internal type is not", "accessibility", """\
namespace BalloonParty.Foo
{
    public class Config
    {
        public IDiscoWaveSettings DiscoWave => _discoWave;
        public int Count { get; } = DiscoWave.Default;
    }
}
""", [], internal=["DiscoWave"])

expect_lines("accessibility: an internal parameter type is flagged, default values and all", "accessibility", """\
namespace BalloonParty.Foo
{
    public class Config
    {
        public void Apply(int count = 2,
            DiscoWave wave = null)
        {
        }
    }
}
""", [5], internal=["DiscoWave"])

_PUBLIC_CLASS = """\
namespace BalloonParty.Foo
{
    public sealed class Thing
    {
    }
}
"""
expect_lines("public-visibility: a public class of the game is flagged", "public-visibility", _PUBLIC_CLASS, [3],
             internal=["Other"], editor_names=[], mono=[])
expect_lines("public-visibility: one in an assembly of its own is not", "public-visibility", _PUBLIC_CLASS, [],
             path="Shared/SceneLight/Thing.cs", internal=["Other"], editor_names=[], mono=[])


def main():
    print("style_audit tests\n")
    _helper_tests()
    print(f"\n  {_results['pass']} passed, {_results['fail']} failed")



    sys.exit(1 if _results["fail"] else 0)


if __name__ == "__main__":
    main()
