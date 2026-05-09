using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using QCore.Math;
using UnityEngine;

namespace QCore.Math.Tests
{
    /// <summary>
    /// Cross-checks the C# port against break_eternity.js by replaying a
    /// fixture file (<c>Tests/Reference/parity_cases.json</c>) generated
    /// with <c>Tools/gen_parity_cases/gen_parity_cases.js</c>.
    /// </summary>
    [TestFixture]
    public class ParityTests
    {
        // Tolerance for relative magnitude error. Will tighten to 0
        // (bit-exact) once Phase 2.5 DetMath is fully verified across all
        // CI platforms.
        private static readonly TycoonNumber Tol = TycoonNumber.FromDouble(1e-9);

        private static IEnumerable<ParityCase> LoadCases()
        {
            string path = FindFixture();
            if (path == null)
            {
                Debug.LogWarning(
                    "parity_cases.json not found. Either:\n" +
                    "  • generate one via Tools/gen_parity_cases/gen_parity_cases.js, or\n" +
                    "  • move it under Assets/Resources/ for Resources.Load access.");
                yield break;
            }

            string json = File.ReadAllText(path);
            var arr = JsonUtility.FromJson<ParityCaseListWrapper>(WrapForJsonUtility(json));
            foreach (var c in arr.cases) yield return c;
        }

        // Tries (in order):
        //   1. Embedded layout — Packages/com.qcore.tycoonnumber/Tests/Reference/
        //   2. UPM cache layout — Library/PackageCache/com.qcore.tycoonnumber*/Tests/Reference/
        //   3. Resources path — Assets/Resources/parity_cases.json (game devs may copy there)
        private static string FindFixture()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

            string embedded = Path.Combine(root,
                "Packages", "com.qcore.tycoonnumber", "Tests", "Reference", "parity_cases.json");
            if (File.Exists(embedded)) return embedded;

            string cache = Path.Combine(root, "Library", "PackageCache");
            if (Directory.Exists(cache))
            {
                foreach (var dir in Directory.GetDirectories(cache, "com.qcore.tycoonnumber*"))
                {
                    string candidate = Path.Combine(dir, "Tests", "Reference", "parity_cases.json");
                    if (File.Exists(candidate)) return candidate;
                }
            }

            string resources = Path.Combine(Application.dataPath, "Resources", "parity_cases.json");
            if (File.Exists(resources)) return resources;

            return null;
        }

        // Unity's JsonUtility can't deserialize top-level arrays, so we wrap.
        private static string WrapForJsonUtility(string raw) => "{\"cases\":" + raw + "}";

        [TestCaseSource(nameof(LoadCases))]
        public void Parity(ParityCase c)
        {
            var a = TycoonNumber.Parse(c.a);
            TycoonNumber expected = TycoonNumber.Parse(c.expected);
            TycoonNumber actual;

            switch (c.op)
            {
                case "add":     actual = a.Add(TycoonNumber.Parse(c.b)); break;
                case "sub":     actual = a.Sub(TycoonNumber.Parse(c.b)); break;
                case "mul":     actual = a.Mul(TycoonNumber.Parse(c.b)); break;
                case "div":     actual = a.Div(TycoonNumber.Parse(c.b)); break;
                case "pow":     actual = a.Pow(TycoonNumber.Parse(c.b)); break;
                case "log10":   actual = a.Log10(); break;
                case "log2":    actual = a.Log2();  break;
                case "ln":      actual = a.Ln();    break;
                case "exp":     actual = a.Exp();   break;
                case "sqrt":    actual = a.Sqrt();  break;
                case "abs":     actual = a.Abs();   break;
                case "recip":   actual = a.Recip(); break;
                case "tetrate":
                    actual = a.Tetrate(double.Parse(c.b)); break;
                default:
                    Assert.Inconclusive($"Unknown op {c.op}");
                    return;
            }

            if (expected.IsNaN)
            {
                Assert.That(actual.IsNaN, $"{c.op}({c.a}, {c.b}) expected NaN, got {actual}");
                return;
            }

            Assert.That(actual.EqTolerance(expected, Tol), Is.True,
                $"{c.op}({c.a}, {c.b}) = {actual}, expected {expected}");
        }

        // ----------------------------------------------------------------
        // Wrapper types — Unity's JsonUtility needs concrete classes.
        // ----------------------------------------------------------------

        [System.Serializable]
        public sealed class ParityCase
        {
            public string op;
            public string a;
            public string b;
            public string expected;

            public override string ToString() => string.IsNullOrEmpty(b)
                ? $"{op}({a}) = {expected}"
                : $"{op}({a},{b}) = {expected}";
        }

        [System.Serializable]
        private sealed class ParityCaseListWrapper
        {
            public ParityCase[] cases;
        }
    }
}
