using System;
using System.Collections.Generic;
using TestHarness;

namespace VintageE
{
    /// <summary>
    /// The solver on made-up crafting methods: recipes shared out over several products, tool wear never worked backwards, byproducts.
    /// </summary>
    public sealed class MethodSolverTests : VeTest
    {
        MethodSolverTests(Ctx c) : base(c) { }

        [QuickTest] static void SolverSharesOut(Ctx c) => new MethodSolverTests(c).CheckSharedOut();
        [QuickTest] static void SolverNeverInfersWear(Ctx c) => new MethodSolverTests(c).CheckWear();
        [QuickTest] static void SolverByproducts(Ctx c) => new MethodSolverTests(c).CheckByproducts();

        void CheckSharedOut()
        {
            // A shared-out recipe with two ingredients and a cost: what isn't valued already shares the rest.
            var s = new EmcSolver<string> { Fixed = new Dictionary<string, double> { ["a"] = 10, ["b"] = 20, ["y"] = 12 } };
            s.JointEdges.Add(new EmcSolver<string>.JointEdge { Choices = new[] { new[] { "a" }, new[] { "b" } }, Quantities = new[] { 1.0, 1.0 }, ExtraCost = 6, Outputs = new[] { "x", "y" }, OutputQuantities = new[] { 1.0, 1.0 } });
            s.Solve();
            Check(s.Values.TryGetValue("x", out double xv) && Math.Abs(xv - 24) < 1e-9, "methods: a shared-out recipe with several ingredients: 10 + 20 + 6 - 12 = 24 (" + xv + ")");
            var s2 = new EmcSolver<string> { Fixed = new Dictionary<string, double> { ["a"] = 10 } };
            s2.JointEdges.Add(new EmcSolver<string>.JointEdge { Choices = new[] { new[] { "a" } }, Quantities = new[] { 2.0 }, Outputs = new[] { "p", "q" }, OutputQuantities = new[] { 1.0, 0.5 } });
            s2.Solve();
            s2.Values.TryGetValue("p", out double pv);
            s2.Values.TryGetValue("q", out double qv);
            Check(Math.Abs(pv - 10) < 1e-9 && Math.Abs(qv - 20) < 1e-9, "methods: two unvalued outputs share the cost evenly (" + pv + ", " + qv + ")");
            // Worked backwards into its one unvalued ingredient, when every output has a value.
            var s3 = new EmcSolver<string> { Fixed = new Dictionary<string, double> { ["a"] = 10, ["x"] = 50, ["y"] = 20 } };
            s3.JointEdges.Add(new EmcSolver<string>.JointEdge { Choices = new[] { new[] { "a" }, new[] { "m" } }, Quantities = new[] { 1.0, 2.0 }, Outputs = new[] { "x", "y" }, OutputQuantities = new[] { 1.0, 1.0 } });
            s3.Solve();
            Check(s3.Values.TryGetValue("m", out double mv) && Math.Abs(mv - 30) < 1e-9, "methods: a shared-out recipe's one unknown ingredient is worked out backwards: (50 + 20 - 10) / 2 = 30 (" + mv + ")");
            // Shared out by weight: 30 left, 3 to 1, is 22.5 and 7.5.
            var s7 = new EmcSolver<string> { Fixed = new Dictionary<string, double> { ["a"] = 30 } };
            s7.JointEdges.Add(new EmcSolver<string>.JointEdge { Choices = new[] { new[] { "a" } }, Quantities = new[] { 1.0 }, Outputs = new[] { "p", "q" }, OutputQuantities = new[] { 1.0, 1.0 }, ShareWeights = new[] { 3.0, 1.0 } });
            s7.Solve();
            s7.Values.TryGetValue("p", out double wp);
            s7.Values.TryGetValue("q", out double wq);
            Check(Math.Abs(wp - 22.5) < 1e-9 && Math.Abs(wq - 7.5) < 1e-9, "methods: shared out by weight, 3 to 1 of 30 is 22.5 and 7.5 (" + wp + ", " + wq + ")");
        }

        void CheckWear()
        {
            // A tool's wear is never worked out backwards (without the flag, the hammer would be worth 990 000).
            var s4 = new EmcSolver<string> { Fixed = new Dictionary<string, double> { ["a"] = 10, ["out"] = 1000 } };
            s4.Edges.Add(new EmcSolver<string>.Edge { Output = "out", OutputQuantity = 1, Choices = new[] { new[] { "a" }, new[] { "hammer" } }, Quantities = new[] { 1.0, 0.001 }, NoInfer = new[] { false, true } });
            s4.Solve();
            var s5 = new EmcSolver<string> { Fixed = new Dictionary<string, double> { ["a"] = 10, ["out"] = 1000 } };
            s5.Edges.Add(new EmcSolver<string>.Edge { Output = "out", OutputQuantity = 1, Choices = new[] { new[] { "a" }, new[] { "hammer" } }, Quantities = new[] { 1.0, 0.001 } });
            s5.Solve();
            Check(!s4.Values.ContainsKey("hammer") && s5.Values.ContainsKey("hammer"), "methods: a tool's wear is never worked out backwards (with the flag: " + (s4.Values.ContainsKey("hammer") ? s4.Values["hammer"].ToString() : "none") + "; without: " + (s5.Values.TryGetValue("hammer", out double hv) ? hv.ToString() : "none") + ")");
            var s6 = new EmcSolver<string> { Fixed = new Dictionary<string, double> { ["out"] = 5 } };
            s6.Edges.Add(new EmcSolver<string>.Edge { Output = "out", OutputQuantity = 1, Choices = new[] { new[] { "hammer" } }, Quantities = new[] { 0.01 }, Reversible = true, NoInfer = new[] { true } });
            s6.Solve();
            Check(!s6.Values.ContainsKey("hammer"), "methods: nor through a one-ingredient process");
        }

        void CheckByproducts()
        {
            // A byproduct not waited for counts as nothing costing forwards: the main output is valued at once.
            var s8 = new EmcSolver<string> { Fixed = new Dictionary<string, double> { ["a"] = 10 } };
            s8.Edges.Add(new EmcSolver<string>.Edge { Output = "main", OutputQuantity = 1, Choices = new[] { new[] { "a" } }, Quantities = new[] { 1.0 }, Returned = new[] { "scrap" }, ReturnedQuantities = new[] { 1.0 }, ReturnedOptional = new[] { true } });
            s8.Solve();
            var s9 = new EmcSolver<string> { Fixed = new Dictionary<string, double> { ["a"] = 10 } };
            s9.Edges.Add(new EmcSolver<string>.Edge { Output = "main", OutputQuantity = 1, Choices = new[] { new[] { "a" } }, Quantities = new[] { 1.0 }, Returned = new[] { "scrap" }, ReturnedQuantities = new[] { 1.0 } });
            s9.Solve();
            Check(s8.Values.TryGetValue("main", out double mainV) && Math.Abs(mainV - 10) < 1e-9 && !s9.Values.ContainsKey("main"), "methods: a byproduct not waited for counts as nothing, one waited for holds the recipe back (" + mainV + ")");
            // But never when working an ingredient out backwards: a one-ingredient process "in → out + scrap" waits for scrap.
            var s10 = new EmcSolver<string> { Fixed = new Dictionary<string, double> { ["out"] = 10 } };
            s10.Edges.Add(new EmcSolver<string>.Edge { Output = "out", OutputQuantity = 1, Choices = new[] { new[] { "in" } }, Quantities = new[] { 1.0 }, Reversible = true, Returned = new[] { "scrap" }, ReturnedQuantities = new[] { 1.0 }, ReturnedOptional = new[] { true } });
            s10.Solve();
            Check(!s10.Values.ContainsKey("in"), "methods: working backwards still waits for a byproduct not waited for (" + (s10.Values.TryGetValue("in", out double inV) ? inV.ToString() : "none") + ")");
        }
    }
}
