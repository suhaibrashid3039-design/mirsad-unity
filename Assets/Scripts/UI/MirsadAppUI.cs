using System;
using System.Collections.Generic;
using UnityEngine;
using MirsadUnity.Core;
using MirsadUnity.Engine;

namespace MirsadUnity.UI
{
    public class MirsadAppUI : MonoBehaviour
    {
        private MirsadStorage _storage;
        private MirsadCommandStack _cmd;
        private Action _onRebuild3D;

        private string _screen = "start"; // start|projects|map|studio|indicators|grids|calibration|policies|reports|settings
        private bool _showMore = false;
        private bool _dark = true;
        private bool _arabic = true;
        private string _toast = "";
        private float _toastUntil = 0f;
        private Vector2 _scroll;

        // Form inputs
        private string _newProjName = "";
        private string _newIndKey = "";
        private string _newIndName = "";
        private string _newIndFormula = "min(100, x / y * 100)";
        private string _newIndInputs = "x=40, y=50";
        private string _newPolName = "";
        private string _newPolBudget = "100";
        private string _simBudgetCap = "500";
        private string _simResult = "";
        private string _selectedElId = "";
        private string _studioTool = "point";
        private string _studioElType = "landmark";
        private string _gridRows = "6";
        private string _gridCols = "6";
        private string _reportPreview = "";

        public void Initialize(MirsadStorage storage, MirsadCommandStack cmd, Action onRebuild3D)
        {
            _storage = storage;
            _cmd = cmd;
            _onRebuild3D = onRebuild3D;
        }

        private void ShowToast(string msg)
        {
            _toast = msg;
            _toastUntil = Time.realtimeSinceStartup + 3f;
        }

        private void OnGUI()
        {
            float dpiScale = Mathf.Clamp(Screen.dpi > 0 ? Screen.dpi / 160f : 2.2f, 1.4f, 3.2f);
            float w = Screen.width / dpiScale;
            float h = Screen.height / dpiScale;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(dpiScale, dpiScale, 1f));

            GUI.skin.label.fontSize = 15;
            GUI.skin.button.fontSize = 14;
            GUI.skin.textField.fontSize = 14;
            GUI.color = _dark ? new Color(0.93f, 0.96f, 0.99f) : new Color(0.10f, 0.14f, 0.18f);

            // Top Bar (48dp+)
            GUILayout.BeginArea(new Rect(8, 8, w - 16, 48));
            GUILayout.BeginHorizontal();
            if (_screen != "start" && GUILayout.Button("🏠", GUILayout.Width(46), GUILayout.Height(44)))
                _screen = "start";
            string title = _storage.CurrentProject != null && _screen != "start"
                ? (_arabic ? "مرصاد — " : "Mirsad — ") + _storage.CurrentProject.name
                : (_arabic ? "مرصاد" : "Mirsad");
            GUILayout.Label(title, GUILayout.Height(44));
            GUILayout.FlexibleSpace();
            GUI.enabled = _cmd.CanUndo;
            if (GUILayout.Button("↶", GUILayout.Width(44), GUILayout.Height(44))) { _cmd.Undo(); _onRebuild3D?.Invoke(); }
            GUI.enabled = _cmd.CanRedo;
            if (GUILayout.Button("↷", GUILayout.Width(44), GUILayout.Height(44))) { _cmd.Redo(); _onRebuild3D?.Invoke(); }
            GUI.enabled = true;
            if (GUILayout.Button(_dark ? "☀" : "🌙", GUILayout.Width(44), GUILayout.Height(44))) _dark = !_dark;
            if (GUILayout.Button(_arabic ? "EN" : "AR", GUILayout.Width(46), GUILayout.Height(44))) _arabic = !_arabic;
            GUILayout.EndHorizontal();
            GUILayout.EndArea();

            // Main Content
            float bodyTop = 62f;
            float bodyH = h - (_screen == "start" ? 72f : 126f);
            GUILayout.BeginArea(new Rect(10, bodyTop, w - 20, bodyH));
            _scroll = GUILayout.BeginScrollView(_scroll);

            switch (_screen)
            {
                case "start": DrawStartScreen(); break;
                case "projects": DrawProjectsScreen(); break;
                case "map": DrawMapScreen(); break;
                case "studio": DrawStudioScreen(); break;
                case "indicators": DrawIndicatorsScreen(); break;
                case "grids": DrawGridsScreen(); break;
                case "calibration": DrawCalibrationScreen(); break;
                case "policies": DrawPoliciesScreen(); break;
                case "reports": DrawReportsScreen(); break;
                case "settings": DrawSettingsScreen(); break;
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();

            // 5-Item Bottom Nav
            if (_screen != "start")
            {
                GUILayout.BeginArea(new Rect(8, h - 58, w - 16, 52));
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(_arabic ? "📁 المشاريع" : "📁 Projects", GUILayout.Height(46))) { _showMore = false; _screen = "projects"; }
                if (GUILayout.Button(_arabic ? "🗺 الخريطة" : "🗺 Map", GUILayout.Height(46))) { _showMore = false; _screen = "map"; }
                if (GUILayout.Button(_arabic ? "✏ الاستديو" : "✏ Studio", GUILayout.Height(46))) { _showMore = false; _screen = "studio"; }
                if (GUILayout.Button(_arabic ? "📊 المؤشرات" : "📊 Indicators", GUILayout.Height(46))) { _showMore = false; _screen = "indicators"; }
                if (GUILayout.Button(_arabic ? "☰ المزيد" : "☰ More", GUILayout.Height(46))) _showMore = !_showMore;
                GUILayout.EndHorizontal();
                GUILayout.EndArea();
            }

            if (_showMore)
            {
                GUILayout.BeginArea(new Rect(16, h - 250, w - 32, 186), GUI.skin.box);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(_arabic ? "⛰ الشبكات و3D" : "⛰ Grids & 3D", GUILayout.Height(46))) { _showMore = false; _screen = "grids"; }
                if (GUILayout.Button(_arabic ? "🧭 المعايرة" : "🧭 CRS & Tax", GUILayout.Height(46))) { _showMore = false; _screen = "calibration"; }
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(_arabic ? "⚖ السياسات" : "⚖ Policies", GUILayout.Height(46))) { _showMore = false; _screen = "policies"; }
                if (GUILayout.Button(_arabic ? "📄 التقارير" : "📄 Reports", GUILayout.Height(46))) { _showMore = false; _screen = "reports"; }
                GUILayout.EndHorizontal();
                if (GUILayout.Button(_arabic ? "⚙ الإعدادات" : "⚙ Settings", GUILayout.Height(46))) { _showMore = false; _screen = "settings"; }
                GUILayout.EndArea();
            }

            if (Time.realtimeSinceStartup < _toastUntil && !string.IsNullOrEmpty(_toast))
            {
                GUI.Box(new Rect(20, h - 112, w - 40, 40), _toast);
            }
        }

        private void DrawStartScreen()
        {
            GUILayout.Label(_arabic ? "🏔 مرصاد — المنصة المكانية والتخطيطية" : "🏔 Mirsad — Spatial & Planning Workbench");
            GUILayout.Label(_arabic ? "● يعمل دون اتصال بالكامل | قاعدة بيانات محلية" : "● 100% Offline Ready | Local Storage");
            if (GUILayout.Button(_arabic ? "✦ نموذج جديد" : "✦ New Model", GUILayout.Height(48)))
            {
                _storage.CreateProject(_arabic ? "نموذج جديد" : "New Model");
                _onRebuild3D?.Invoke();
                _screen = "studio";
            }
            if (GUILayout.Button(_arabic ? "📁 فتح نموذج / القوالب" : "📁 Open / Templates", GUILayout.Height(46)))
                _screen = "projects";
            if (GUILayout.Button(_arabic ? "⚙ الإعدادات" : "⚙ Settings", GUILayout.Height(46)))
                _screen = "settings";

            GUILayout.Space(8);
            GUILayout.Label($"DB: {_storage.Index.projects.Count} projects | {_storage.GetDatabaseSizeKb():F1} KB");
            foreach (var item in _storage.Index.projects)
            {
                if (GUILayout.Button($"{item.name} ({item.elementsCount} els · {item.indicatorsCount} ind)", GUILayout.Height(44)))
                {
                    if (_storage.OpenProject(item.id)) { _onRebuild3D?.Invoke(); _screen = "studio"; }
                }
            }
        }

        private void DrawProjectsScreen()
        {
            _newProjName = GUILayout.TextField(_newProjName, GUILayout.Height(44));
            if (GUILayout.Button(_arabic ? "➕ إنشاء نموذج فارغ" : "➕ Create Blank Model", GUILayout.Height(46)))
            {
                _storage.CreateProject(string.IsNullOrWhiteSpace(_newProjName) ? "Model" : _newProjName);
                _newProjName = "";
                _onRebuild3D?.Invoke();
                ShowToast(_arabic ? "تم الإنشاء" : "Created");
            }
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(_arabic ? "قالب حضري (عينة)" : "Urban Sample", GUILayout.Height(44)))
            {
                _storage.CreateFromTemplate("urban_sample"); _onRebuild3D?.Invoke(); _screen = "studio";
            }
            if (GUILayout.Button(_arabic ? "قالب حوض وDEM" : "Watershed DEM", GUILayout.Height(44)))
            {
                _storage.CreateFromTemplate("watershed_sample"); _onRebuild3D?.Invoke(); _screen = "grids";
            }
            GUILayout.EndHorizontal();
            if (GUILayout.Button(_arabic ? "🗄 نسخة احتياطية" : "🗄 Backup Now", GUILayout.Height(44)))
            {
                string bp = _storage.CreateBackup();
                ShowToast(string.IsNullOrEmpty(bp) ? "No active project" : "Backup saved");
            }
        }

        private void DrawMapScreen()
        {
            var p = _storage.CurrentProject;
            if (p == null) { GUILayout.Label(_arabic ? "افتح مشروعاً أولاً" : "Open a project first"); return; }
            GUILayout.Label($"CRS: {p.crs.mode} | Elements: {p.elements.Count} | Grids: {p.grids.Count}");
            GUILayout.Label(_arabic ? "اسحب بإصبع واحد لتدوير العرض ثلاثي الأبعاد بالخلفية" : "Drag to orbit 3D viewport behind the overlay");
        }

        private void DrawStudioScreen()
        {
            var p = _storage.CurrentProject;
            if (p == null) { GUILayout.Label(_arabic ? "افتح مشروعاً أولاً" : "Open a project first"); return; }

            GUILayout.BeginHorizontal();
            foreach (var t in new[] { "point", "line", "polygon" })
                if (GUILayout.Button(t, GUILayout.Height(44))) _studioTool = t;
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(_arabic ? "➕ إضافة عنصر بالمركز" : "➕ Add Element", GUILayout.Height(46)))
            {
                string lid = p.layers.Count > 0 ? p.layers[0].id : "";
                var el = new SpatialElement
                {
                    id = MirsadModels.Uid("el"),
                    layerId = lid,
                    name = _studioElType + "_" + (p.elements.Count + 1),
                    elementType = _studioElType,
                    geomKind = _studioTool
                };
                float rx = UnityEngine.Random.Range(-30f, 30f);
                float ry = UnityEngine.Random.Range(-30f, 30f);
                if (_studioTool == "point") el.points.Add(new Vec2Point(rx, ry));
                else if (_studioTool == "line") { el.points.Add(new Vec2Point(rx, ry)); el.points.Add(new Vec2Point(rx + 20f, ry + 10f)); }
                else { el.points.Add(new Vec2Point(rx, ry)); el.points.Add(new Vec2Point(rx + 18f, ry)); el.points.Add(new Vec2Point(rx + 18f, ry + 18f)); el.points.Add(new Vec2Point(rx, ry + 18f)); }

                _cmd.Execute("Add " + el.name,
                    () => { p.elements.Add(el); _selectedElId = el.id; _storage.MarkDirty("Add element"); _onRebuild3D?.Invoke(); },
                    () => { p.elements.RemoveAll(x => x.id == el.id); _storage.MarkDirty("Undo add"); _onRebuild3D?.Invoke(); });
            }
            if (!string.IsNullOrEmpty(_selectedElId) && GUILayout.Button(_arabic ? "↻ تدوير" : "↻ Rotate", GUILayout.Height(46)))
            {
                var sel = p.elements.Find(x => x.id == _selectedElId);
                if (sel != null)
                {
                    _cmd.Execute("Rotate",
                        () => { MirsadGeometry.Rotate(sel, 15f); _storage.MarkDirty("Rotate"); _onRebuild3D?.Invoke(); },
                        () => { MirsadGeometry.Rotate(sel, -15f); _storage.MarkDirty("Undo rotate"); _onRebuild3D?.Invoke(); });
                }
            }
            GUILayout.EndHorizontal();

            foreach (var el in p.elements)
            {
                if (GUILayout.Button($"{el.name} ({el.elementType} · {el.geomKind})", GUILayout.Height(44)))
                    _selectedElId = el.id;
            }
        }

        private void DrawIndicatorsScreen()
        {
            var p = _storage.CurrentProject;
            if (p == null) { GUILayout.Label(_arabic ? "افتح مشروعاً أولاً" : "Open a project first"); return; }

            _newIndKey = GUILayout.TextField(_newIndKey, GUILayout.Height(44));
            _newIndName = GUILayout.TextField(_newIndName, GUILayout.Height(44));
            _newIndFormula = GUILayout.TextField(_newIndFormula, GUILayout.Height(44));
            _newIndInputs = GUILayout.TextField(_newIndInputs, GUILayout.Height(44));
            if (GUILayout.Button(_arabic ? "➕ إضافة مؤشر" : "➕ Add Indicator", GUILayout.Height(46)))
            {
                if (!string.IsNullOrWhiteSpace(_newIndKey) && !string.IsNullOrWhiteSpace(_newIndName))
                {
                    var ind = new IndicatorDef { id = MirsadModels.Uid("ind"), key = _newIndKey.Trim(), name = _newIndName.Trim(), formula = _newIndFormula.Trim() };
                    foreach (var pair in _newIndInputs.Split(','))
                    {
                        var kv = pair.Split('=');
                        if (kv.Length == 2 && float.TryParse(kv[1].Trim(), out float fv))
                            ind.inputs.Add(new KeyValEntry { key = kv[0].Trim(), value = fv });
                    }
                    p.indicators.Add(ind);
                    _storage.MarkDirty("Add indicator");
                    _newIndKey = ""; _newIndName = "";
                }
            }

            foreach (var ind in p.indicators)
            {
                var ev = MirsadEngines.EvaluateIndicator(ind, p);
                string txt = ev.hasResult
                    ? $"{ind.name}: {ev.value:F1} {ind.unit} ({ev.confidence * 100f:F0}%)"
                    : $"⚠ {ind.name}: {ev.reason}";
                GUILayout.Label(txt);
            }
        }

        private void DrawGridsScreen()
        {
            var p = _storage.CurrentProject;
            if (p == null) return;
            GUILayout.BeginHorizontal();
            _gridRows = GUILayout.TextField(_gridRows, GUILayout.Height(44));
            _gridCols = GUILayout.TextField(_gridCols, GUILayout.Height(44));
            if (GUILayout.Button(_arabic ? "➕ شبكة DEM" : "➕ Add DEM Grid", GUILayout.Height(44)))
            {
                int.TryParse(_gridRows, out int rr); int.TryParse(_gridCols, out int cc);
                rr = Mathf.Clamp(rr, 2, 20); cc = Mathf.Clamp(cc, 2, 20);
                var g = new ElevationGrid { id = MirsadModels.Uid("grd"), name = $"DEM {rr}x{cc}", rows = rr, cols = cc };
                for (int r = 0; r < rr; r++)
                    for (int c = 0; c < cc; c++)
                        g.nodes.Add(new GridNode { x = c * 15f - 35f, y = r * 15f - 35f, z = Mathf.Sin(c * 0.7f) * 3f });
                p.grids.Add(g);
                _storage.MarkDirty("Add grid");
                _onRebuild3D?.Invoke();
            }
            GUILayout.EndHorizontal();

            foreach (var g in p.grids)
            {
                MirsadGeometry.ComputeGridMetrics(g, out float area, out float cutV, out float fillV);
                GUILayout.Label($"{g.name}: Area {area:F1} m² | Cut {cutV:F1} m³ | Fill {fillV:F1} m³");
            }
        }

        private void DrawCalibrationScreen()
        {
            var p = _storage.CurrentProject;
            if (p == null) return;
            string err = MirsadGeometry.ValidateCrs(p.crs);
            GUILayout.Label(string.IsNullOrEmpty(err) ? $"✓ CRS Valid ({p.crs.mode})" : "⚠ " + err);
            GUILayout.Label($"Taxonomies: {p.taxonomies.Count}");
        }

        private void DrawPoliciesScreen()
        {
            var p = _storage.CurrentProject;
            if (p == null) return;
            _newPolName = GUILayout.TextField(_newPolName, GUILayout.Height(44));
            _newPolBudget = GUILayout.TextField(_newPolBudget, GUILayout.Height(44));
            if (GUILayout.Button(_arabic ? "➕ إضافة سياسة" : "➕ Add Policy", GUILayout.Height(44)))
            {
                if (!string.IsNullOrWhiteSpace(_newPolName))
                {
                    float.TryParse(_newPolBudget, out float b);
                    p.policies.Add(new PolicyDef { id = MirsadModels.Uid("pol"), name = _newPolName, budget = b });
                    _storage.MarkDirty("Add policy");
                    _newPolName = "";
                }
            }
            _simBudgetCap = GUILayout.TextField(_simBudgetCap, GUILayout.Height(44));
            if (GUILayout.Button(_arabic ? "🔮 تشغيل المحاكاة" : "🔮 Run Simulation", GUILayout.Height(46)))
            {
                float.TryParse(_simBudgetCap, out float cap);
                var pids = new List<string>();
                foreach (var pol in p.policies) pids.Add(pol.id);
                _simResult = MirsadEngines.SimulateScenarioSummary(p, pids, new List<string>(), cap, 12);
            }
            if (!string.IsNullOrEmpty(_simResult)) GUILayout.Label(_simResult);
        }

        private void DrawReportsScreen()
        {
            var p = _storage.CurrentProject;
            if (p == null) return;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("JSON", GUILayout.Height(44))) _reportPreview = MirsadEngines.ExportProjectReport(p, "json");
            if (GUILayout.Button("CSV", GUILayout.Height(44))) _reportPreview = MirsadEngines.ExportProjectReport(p, "csv");
            if (GUILayout.Button("HTML", GUILayout.Height(44))) _reportPreview = MirsadEngines.ExportProjectReport(p, "html");
            GUILayout.EndHorizontal();
            if (!string.IsNullOrEmpty(_reportPreview)) GUILayout.Label("Exported: " + _reportPreview);
        }

        private void DrawSettingsScreen()
        {
            if (GUILayout.Button(_arabic ? "تبديل اللغة (AR/EN)" : "Switch Language (AR/EN)", GUILayout.Height(46))) _arabic = !_arabic;
            if (GUILayout.Button(_dark ? "☀ Light Mode" : "🌙 Dark Mode", GUILayout.Height(46))) _dark = !_dark;
        }
    }
}