using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using MirsadUnity.Core;

namespace MirsadUnity.Engine
{
    public class MirsadCommandStack
    {
        private struct Entry { public string label; public Action redo; public Action undo; }
        private readonly List<Entry> _undo = new List<Entry>();
        private readonly List<Entry> _redo = new List<Entry>();

        public bool CanUndo => _undo.Count > 0;
        public bool CanRedo => _redo.Count > 0;

        public void Execute(string label, Action doFn, Action undoFn)
        {
            doFn();
            _undo.Add(new Entry { label = label, redo = doFn, undo = undoFn });
            if (_undo.Count > 60) _undo.RemoveAt(0);
            _redo.Clear();
        }

        public string Undo()
        {
            if (_undo.Count == 0) return "";
            var e = _undo[_undo.Count - 1];
            _undo.RemoveAt(_undo.Count - 1);
            e.undo();
            _redo.Add(e);
            return e.label;
        }

        public string Redo()
        {
            if (_redo.Count == 0) return "";
            var e = _redo[_redo.Count - 1];
            _redo.RemoveAt(_redo.Count - 1);
            e.redo();
            _undo.Add(e);
            return e.label;
        }
    }

    public static class MirsadEngines
    {
        public static IndicatorEval EvaluateIndicator(IndicatorDef ind, MirsadProject proj)
        {
            var eval = new IndicatorEval();
            if (string.IsNullOrWhiteSpace(ind.formula))
            {
                eval.hasResult = false;
                eval.missingInputs.Add("formula");
                eval.reason = "Missing formula";
                return eval;
            }
            var vars = new Dictionary<string, float>
            {
                ["elements_count"] = proj.elements.Count,
                ["layers_count"] = proj.layers.Count,
                ["grids_count"] = proj.grids.Count
            };
            foreach (var kv in ind.inputs)
                vars[kv.key] = kv.value;

            var missing = new List<string>();
            int pos = 0;
            var tokens = Tokenize(ind.formula);
            float val = ParseExpr(tokens, ref pos, vars, missing);
            int idCount = 0;
            foreach (var tk in tokens)
                if (tk.t == "id" && tk.v != "min" && tk.v != "max" && tk.v != "sum" && tk.v != "avg")
                    idCount++;

            float cov = idCount == 0 ? 1f : Mathf.Max(0f, idCount - missing.Count) / (float)idCount;
            eval.coverage = cov;
            eval.confidence = ind.confidence * cov;
            eval.missingInputs = missing;

            if (missing.Count > 0 || cov < 0.5f)
            {
                eval.hasResult = false;
                eval.status = "insufficient_data";
                eval.reason = "Missing: " + string.Join(", ", missing);
                return eval;
            }
            eval.hasResult = true;
            eval.value = Mathf.Clamp(val, ind.minVal, ind.maxVal);
            eval.status = eval.value >= ind.targetVal ? "strong" : (eval.value >= ind.targetVal * 0.65f ? "moderate" : "weak");
            eval.reason = ind.formula + " | " + ind.source;
            return eval;
        }

        private struct Tok { public string t; public string v; public float num; }

        private static List<Tok> Tokenize(string s)
        {
            var list = new List<Tok>();
            int i = 0;
            while (i < s.Length)
            {
                char ch = s[i];
                if (char.IsWhiteSpace(ch)) { i++; continue; }
                if ("+-*/(),".IndexOf(ch) >= 0) { list.Add(new Tok { t = "op", v = ch.ToString() }); i++; continue; }
                if (char.IsDigit(ch) || ch == '.')
                {
                    int st = i;
                    while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.')) i++;
                    float.TryParse(s.Substring(st, i - st), out float fv);
                    list.Add(new Tok { t = "num", num = fv });
                    continue;
                }
                if (char.IsLetter(ch) || ch == '_')
                {
                    int st = i;
                    while (i < s.Length && (char.IsLetterOrDigit(s[i]) || s[i] == '_')) i++;
                    list.Add(new Tok { t = "id", v = s.Substring(st, i - st) });
                    continue;
                }
                i++;
            }
            return list;
        }

        private static float ParseExpr(List<Tok> tks, ref int p, Dictionary<string, float> vars, List<string> missing)
        {
            float v = ParseTerm(tks, ref p, vars, missing);
            while (p < tks.Count && tks[p].t == "op" && (tks[p].v == "+" || tks[p].v == "-"))
            {
                string op = tks[p++].v;
                float r = ParseTerm(tks, ref p, vars, missing);
                v = op == "+" ? v + r : v - r;
            }
            return v;
        }

        private static float ParseTerm(List<Tok> tks, ref int p, Dictionary<string, float> vars, List<string> missing)
        {
            float v = ParseFactor(tks, ref p, vars, missing);
            while (p < tks.Count && tks[p].t == "op" && (tks[p].v == "*" || tks[p].v == "/"))
            {
                string op = tks[p++].v;
                float r = ParseFactor(tks, ref p, vars, missing);
                if (op == "/") { if (Mathf.Abs(r) < 1e-6f) { missing.Add("div0"); return 0f; } v /= r; }
                else v *= r;
            }
            return v;
        }

        private static float ParseFactor(List<Tok> tks, ref int p, Dictionary<string, float> vars, List<string> missing)
        {
            if (p >= tks.Count) return 0f;
            var tk = tks[p];
            if (tk.t == "op" && tk.v == "-") { p++; return -ParseFactor(tks, ref p, vars, missing); }
            if (tk.t == "num") { p++; return tk.num; }
            if (tk.t == "op" && tk.v == "(")
            {
                p++;
                float inner = ParseExpr(tks, ref p, vars, missing);
                if (p < tks.Count && tks[p].v == ")") p++;
                return inner;
            }
            if (tk.t == "id")
            {
                string nm = tk.v; p++;
                if (p < tks.Count && tks[p].v == "(")
                {
                    p++;
                    var args = new List<float>();
                    while (p < tks.Count && tks[p].v != ")")
                    {
                        args.Add(ParseExpr(tks, ref p, vars, missing));
                        if (p < tks.Count && tks[p].v == ",") p++;
                    }
                    if (p < tks.Count && tks[p].v == ")") p++;
                    if (args.Count == 0) return 0f;
                    if (nm == "min") { float m = args[0]; foreach (var a in args) m = Mathf.Min(m, a); return m; }
                    if (nm == "max") { float m = args[0]; foreach (var a in args) m = Mathf.Max(m, a); return m; }
                    if (nm == "sum") { float s = 0f; foreach (var a in args) s += a; return s; }
                    if (nm == "avg") { float s = 0f; foreach (var a in args) s += a; return s / args.Count; }
                    return args[0];
                }
                if (vars.TryGetValue(nm, out float val)) return val;
                missing.Add(nm);
                return 0f;
            }
            p++;
            return 0f;
        }

        public static string SimulateScenarioSummary(MirsadProject proj, List<string> polIds, List<string> decIds, float budgetCap, int horizonMonths)
        {
            float totalCost = 0f;
            float totalDelta = 0f;
            int cnt = 0;
            foreach (var pol in proj.policies)
                if (polIds.Contains(pol.id)) { totalCost += pol.budget; totalDelta += pol.expectedDelta; cnt++; }
            foreach (var dec in proj.decisions)
                if (decIds.Contains(dec.id)) { totalCost += dec.cost; totalDelta += dec.expectedChange; cnt++; }

            bool ok = cnt > 0 && totalCost <= budgetCap;
            string status = cnt == 0 ? "No items selected" : (ok ? "Accepted (Feasible)" : "Rejected: Exceeds Budget");
            var sb = new StringBuilder();
            sb.AppendLine(status + $" | Cost: {totalCost:F1}/{budgetCap:F1} | Horizon: {horizonMonths}m");
            foreach (var ind in proj.indicators)
            {
                var ev = EvaluateIndicator(ind, proj);
                if (ev.hasResult)
                {
                    float projV = Mathf.Clamp(ev.value + totalDelta, ind.minVal, ind.maxVal);
                    sb.AppendLine($"• {ind.name}: {ev.value:F1} -> {projV:F1} ({projV - ev.value:+0.0;-0.0})");
                }
                else
                {
                    sb.AppendLine($"• {ind.name}: Insufficient data ({ev.reason})");
                }
            }
            return sb.ToString();
        }

        public static string ExportProjectReport(MirsadProject proj, string format)
        {
            string dir = Path.Combine(Application.persistentDataPath, "reports");
            Directory.CreateDirectory(dir);
            string ext = format.ToLowerInvariant();
            string path = Path.Combine(dir, $"mirsad_{proj.id}.{ext}");
            if (ext == "csv")
            {
                var sb = new StringBuilder("id,name,type,geom,status,cost,capacity,confidence\n");
                foreach (var el in proj.elements)
                    sb.AppendLine($"{el.id},\"{el.name}\",{el.elementType},{el.geomKind},{el.status},{el.cost},{el.capacity},{el.confidence}");
                File.WriteAllText(path, sb.ToString());
            }
            else if (ext == "html")
            {
                string json = JsonUtility.ToJson(proj, true).Replace("<", "&lt;").Replace(">", "&gt;");
                File.WriteAllText(path, $"<!DOCTYPE html><html><head><meta charset='utf-8'><title>{proj.name}</title></head><body style='font-family:sans-serif;background:#0f172a;color:#e2e8f0;padding:20px'><h1>{proj.name}</h1><pre>{json}</pre></body></html>");
            }
            else
            {
                File.WriteAllText(path, JsonUtility.ToJson(proj, true));
            }
            return path;
        }
    }
}