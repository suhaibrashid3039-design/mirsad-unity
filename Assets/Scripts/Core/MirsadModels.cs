using System;
using System.Collections.Generic;
using UnityEngine;

namespace MirsadUnity.Core
{
    [Serializable]
    public class Vec2Point
    {
        public float x;
        public float y;
        public Vec2Point() {}
        public Vec2Point(float px, float py) { x = px; y = py; }
    }

    [Serializable]
    public class CrsConfig
    {
        public string mode = "local"; // local | geographic | grid
        public float originX = 0f;
        public float originY = 0f;
        public float scale = 1f;
        public float northAngle = 0f;
        public string source = "local_cartesian";
    }

    [Serializable]
    public class SpatialLayer
    {
        public string id;
        public string name;
        public string layerType = "points"; // points|lines|polygons|elevation|grids|images|metadata|analysis
        public bool visible = true;
        public bool locked = false;
        public float opacity = 1f;
        public string source = "";
        public string notes = "";
    }

    [Serializable]
    public class SpatialElement
    {
        public string id;
        public string layerId;
        public string name;
        public string elementType = "landmark";
        public string geomKind = "point"; // point | line | polygon
        public List<Vec2Point> points = new List<Vec2Point>();
        public float elevation = 0f;
        public float height = 6f;
        public string category = "spatial";
        public string status = "active";
        public string owner = "";
        public float capacity = 0f;
        public float cost = 0f;
        public int importance = 3;
        public int risk = 1;
        public string notes = "";
        public string source = "user_input";
        public string date = "";
        public float confidence = 0.85f;
    }

    [Serializable]
    public class GridNode
    {
        public float x;
        public float y;
        public float z;
    }

    [Serializable]
    public class ElevationGrid
    {
        public string id;
        public string name;
        public string kind = "regular"; // regular | irregular | tin
        public int rows = 6;
        public int cols = 6;
        public float spacingX = 25f;
        public float spacingY = 25f;
        public List<GridNode> nodes = new List<GridNode>();
        public float contourInterval = 2f;
        public bool showContours = true;
        public string source = "user_input";
    }

    [Serializable]
    public class KeyValEntry
    {
        public string key;
        public float value;
    }

    [Serializable]
    public class IndicatorDef
    {
        public string id;
        public string key;
        public string name;
        public string desc = "";
        public string domain = "basic_needs";
        public string unit = "%";
        public float minVal = 0f;
        public float maxVal = 100f;
        public float weight = 1f;
        public string formula = "x";
        public List<KeyValEntry> inputs = new List<KeyValEntry>();
        public string source = "user_defined";
        public float targetVal = 80f;
        public float confidence = 0.85f;
    }

    public class IndicatorEval
    {
        public bool hasResult;
        public float value;
        public float coverage;
        public float confidence;
        public List<string> missingInputs = new List<string>();
        public string status = "insufficient_data";
        public string reason = "";
    }

    [Serializable]
    public class TaxonomyDef
    {
        public string id;
        public string name;
        public string domain = "spatial";
        public string unit = "";
        public string source = "user_defined";
        public float confidence = 0.9f;
    }

    [Serializable]
    public class PolicyDef
    {
        public string id;
        public string name;
        public float budget = 100f;
        public int durationMonths = 12;
        public string targets = "";
        public string constraints = "";
        public string beneficiaries = "";
        public string impactZone = "";
        public List<string> affectedIndicators = new List<string>();
        public int priority = 3;
        public float expectedDelta = 5f;
        public float riskScore = 0.2f;
        public float confidence = 0.8f;
    }

    [Serializable]
    public class DecisionDef
    {
        public string id;
        public string name;
        public float cost = 50f;
        public int durationMonths = 6;
        public List<string> affectedIndicators = new List<string>();
        public float expectedChange = 8f;
        public float risk = 0.25f;
        public List<string> missingData = new List<string>();
        public float confidence = 0.82f;
        public int priority = 3;
    }

    [Serializable]
    public class ScenarioDef
    {
        public string id;
        public string name;
        public List<string> policyIds = new List<string>();
        public List<string> decisionIds = new List<string>();
        public float budgetCap = 500f;
        public int horizonMonths = 12;
        public string lastSummary = "";
    }

    [Serializable]
    public class MirsadProject
    {
        public int schemaVersion = 1;
        public string id;
        public string name;
        public string desc = "";
        public string region = "";
        public string lang = "ar";
        public CrsConfig crs = new CrsConfig();
        public string createdAt;
        public string updatedAt;
        public int version = 1;
        public string owner = "";
        public List<SpatialLayer> layers = new List<SpatialLayer>();
        public List<SpatialElement> elements = new List<SpatialElement>();
        public List<ElevationGrid> grids = new List<ElevationGrid>();
        public List<IndicatorDef> indicators = new List<IndicatorDef>();
        public List<TaxonomyDef> taxonomies = new List<TaxonomyDef>();
        public List<PolicyDef> policies = new List<PolicyDef>();
        public List<DecisionDef> decisions = new List<DecisionDef>();
        public List<ScenarioDef> scenarios = new List<ScenarioDef>();
        public List<string> changelog = new List<string>();
    }

    [Serializable]
    public class ProjectIndexItem
    {
        public string id;
        public string name;
        public string region;
        public string updatedAt;
        public int elementsCount;
        public int indicatorsCount;
    }

    [Serializable]
    public class ProjectIndexFile
    {
        public int schemaVersion = 1;
        public string lastBackupAt = "";
        public List<ProjectIndexItem> projects = new List<ProjectIndexItem>();
    }

    public static class MirsadModels
    {
        public static readonly string[] LayerTypes = new string[] {
            "points", "lines", "polygons", "elevation", "grids", "images", "metadata", "analysis"
        };

        public static readonly string[] ElementTypes = new string[] {
            "natural_resource", "economic_resource", "settlement", "village", "city",
            "landmark", "school", "hospital", "road", "bridge",
            "canal", "well", "tank", "farm", "mine",
            "market", "factory", "port", "hazard_zone", "protected_zone", "custom"
        };

        public static readonly string[] TaxonomyDomains = new string[] {
            "social", "developmental", "economic", "spatial", "planning",
            "strategic", "logistical", "environmental", "services", "risks"
        };

        public static readonly string[] IndicatorDimensions = new string[] {
            "basic_needs", "population", "edu_health", "work_income", "production", "water_energy",
            "environment", "infrastructure", "logistics", "risk_resilience", "governance", "sustainability"
        };

        public static string Uid(string prefix)
        {
            return prefix + "_" + Guid.NewGuid().ToString("N").Substring(0, 10);
        }

        public static string NowIso()
        {
            return DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
        }

        public static Color GetElementColor(string elementType)
        {
            switch (elementType)
            {
                case "natural_resource": return new Color(0.18f, 0.77f, 0.71f);
                case "economic_resource": return new Color(0.96f, 0.64f, 0.38f);
                case "settlement": return new Color(0.91f, 0.77f, 0.42f);
                case "city": return new Color(0.91f, 0.44f, 0.32f);
                case "school": return new Color(0.30f, 0.79f, 0.94f);
                case "hospital": return new Color(0.97f, 0.15f, 0.52f);
                case "road": case "bridge": return new Color(0.75f, 0.78f, 0.82f);
                case "canal": case "well": case "tank": return new Color(0.0f, 0.70f, 0.85f);
                case "farm": case "protected_zone": return new Color(0.32f, 0.72f, 0.53f);
                case "hazard_zone": return new Color(0.94f, 0.14f, 0.24f);
                default: return new Color(0.61f, 0.36f, 0.90f);
            }
        }

        public static MirsadProject CreateBlankProject(string name, string desc = "", string region = "", string lang = "ar")
        {
            string now = NowIso();
            var p = new MirsadProject
            {
                id = Uid("proj"),
                name = string.IsNullOrEmpty(name) ? "New Mirsad Model" : name,
                desc = desc,
                region = region,
                lang = lang,
                createdAt = now,
                updatedAt = now
            };
            p.layers.Add(new SpatialLayer { id = Uid("lyr"), name = "Primary Elements", layerType = "points" });
            p.layers.Add(new SpatialLayer { id = Uid("lyr"), name = "Lines & Polygons", layerType = "polygons" });
            p.taxonomies.Add(new TaxonomyDef { id = Uid("tax"), name = "General Spatial", domain = "spatial" });
            p.changelog.Add(now + " | Created blank model");
            return p;
        }

        public static MirsadProject CreateTemplateProject(string templateId)
        {
            if (templateId == "blank")
                return CreateBlankProject("Blank Model");

            if (templateId == "urban_sample")
            {
                var p = CreateBlankProject("Sample: Urban District", "Declared sample dataset for testing", "Sample Zone");
                string l0 = p.layers[0].id;
                string l1 = p.layers[1].id;
                p.elements.Add(new SpatialElement
                {
                    id = Uid("el"), layerId = l1, name = "District Block (Sample)", elementType = "settlement", geomKind = "polygon",
                    points = new List<Vec2Point> { new Vec2Point(-25, -20), new Vec2Point(25, -20), new Vec2Point(25, 20), new Vec2Point(-25, 20) }
                });
                p.elements.Add(new SpatialElement
                {
                    id = Uid("el"), layerId = l0, name = "School (Sample)", elementType = "school", geomKind = "point",
                    points = new List<Vec2Point> { new Vec2Point(0, 0) }, capacity = 400f
                });
                p.indicators.Add(new IndicatorDef
                {
                    id = Uid("ind"), key = "svc_cov", name = "Service Coverage (Sample)", domain = "edu_health",
                    formula = "min(100, schools * 40)", source = "sample_template",
                    inputs = new List<KeyValEntry> { new KeyValEntry { key = "schools", value = 2f } }
                });
                return p;
            }

            var pw = CreateBlankProject("Sample: Watershed & DEM", "Declared sample DEM grid & water elements", "Watershed");
            var grd = new ElevationGrid { id = Uid("grd"), name = "Sample DEM 6x6", rows = 6, cols = 6, spacingX = 15f, spacingY = 15f };
            for (int r = 0; r < 6; r++)
                for (int c = 0; c < 6; c++)
                    grd.nodes.Add(new GridNode { x = c * 15f - 37.5f, y = r * 15f - 37.5f, z = 4f + Mathf.Sin(c * 0.8f) * 3f + Mathf.Cos(r * 0.7f) * 2.5f });
            pw.grids.Add(grd);
            return pw;
        }
    }
}