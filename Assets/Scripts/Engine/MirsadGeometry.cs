using System;
using System.Collections.Generic;
using UnityEngine;
using MirsadUnity.Core;

namespace MirsadUnity.Engine
{
    public static class MirsadGeometry
    {
        public static float DistPointToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float l2 = ab.sqrMagnitude;
            if (l2 < 1e-5f) return Vector2.Distance(p, a);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / l2);
            return Vector2.Distance(p, a + ab * t);
        }

        public static bool PointInPolygon(Vector2 p, List<Vec2Point> poly)
        {
            if (poly.Count < 3) return false;
            bool inside = false;
            int j = poly.Count - 1;
            for (int i = 0; i < poly.Count; i++)
            {
                if (((poly[i].y > p.y) != (poly[j].y > p.y)) &&
                    (p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / ((poly[j].y - poly[i].y) + 1e-6f) + poly[i].x))
                {
                    inside = !inside;
                }
                j = i;
            }
            return inside;
        }

        public static bool HitTest(Vector2 pt, SpatialElement el, float tol = 4f)
        {
            if (el.points.Count == 0) return false;
            if (el.geomKind == "point" || el.points.Count == 1)
                return Vector2.Distance(pt, new Vector2(el.points[0].x, el.points[0].y)) <= tol;
            if (el.geomKind == "line" || el.points.Count == 2)
            {
                for (int i = 0; i < el.points.Count - 1; i++)
                {
                    var a = new Vector2(el.points[i].x, el.points[i].y);
                    var b = new Vector2(el.points[i + 1].x, el.points[i + 1].y);
                    if (DistPointToSegment(pt, a, b) <= tol) return true;
                }
                return false;
            }
            return PointInPolygon(pt, el.points);
        }

        public static float PolylineLength(List<Vec2Point> pts)
        {
            float sum = 0f;
            for (int i = 0; i < pts.Count - 1; i++)
                sum += Vector2.Distance(new Vector2(pts[i].x, pts[i].y), new Vector2(pts[i + 1].x, pts[i + 1].y));
            return sum;
        }

        public static float PolygonArea(List<Vec2Point> pts)
        {
            if (pts.Count < 3) return 0f;
            float s = 0f;
            for (int i = 0; i < pts.Count; i++)
            {
                var a = pts[i];
                var b = pts[(i + 1) % pts.Count];
                s += a.x * b.y - b.x * a.y;
            }
            return Mathf.Abs(s) * 0.5f;
        }

        public static Vector2 Centroid(List<Vec2Point> pts)
        {
            if (pts.Count == 0) return Vector2.zero;
            Vector2 sum = Vector2.zero;
            foreach (var p in pts) sum += new Vector2(p.x, p.y);
            return sum / pts.Count;
        }

        public static void Move(SpatialElement el, Vector2 delta)
        {
            foreach (var p in el.points) { p.x += delta.x; p.y += delta.y; }
        }

        public static void Rotate(SpatialElement el, float deg)
        {
            Vector2 c = Centroid(el.points);
            float rad = deg * Mathf.Deg2Rad;
            float cs = Mathf.Cos(rad);
            float sn = Mathf.Sin(rad);
            foreach (var p in el.points)
            {
                float dx = p.x - c.x;
                float dy = p.y - c.y;
                p.x = c.x + dx * cs - dy * sn;
                p.y = c.y + dx * sn + dy * cs;
            }
        }

        public static void Scale(SpatialElement el, float factor)
        {
            Vector2 c = Centroid(el.points);
            float f = Mathf.Clamp(factor, 0.2f, 5f);
            foreach (var p in el.points)
            {
                p.x = c.x + (p.x - c.x) * f;
                p.y = c.y + (p.y - c.y) * f;
            }
        }

        public static string ValidateCrs(CrsConfig crs)
        {
            if (crs.scale <= 0.0001f || crs.scale > 100000f) return "Invalid CRS scale";
            if (Mathf.Abs(crs.northAngle) > 360f) return "North angle out of range";
            if (crs.mode == "geographic" && (Mathf.Abs(crs.originX) > 180f || Mathf.Abs(crs.originY) > 90f))
                return "Geographic origin out of bounds";
            return "";
        }

        public static void ComputeGridMetrics(ElevationGrid g, out float area, out float cutVol, out float fillVol)
        {
            area = 0f; cutVol = 0f; fillVol = 0f;
            if (g.nodes.Count < 4 || g.rows < 2 || g.cols < 2) return;
            for (int r = 0; r < g.rows - 1; r++)
            {
                for (int c = 0; c < g.cols - 1; c++)
                {
                    int i0 = r * g.cols + c;
                    int i1 = i0 + 1;
                    int i2 = i0 + g.cols;
                    int i3 = i2 + 1;
                    if (i3 >= g.nodes.Count) continue;
                    AccumTri(g.nodes[i0], g.nodes[i1], g.nodes[i2], ref area, ref cutVol, ref fillVol);
                    AccumTri(g.nodes[i1], g.nodes[i3], g.nodes[i2], ref area, ref cutVol, ref fillVol);
                }
            }
        }

        private static void AccumTri(GridNode a, GridNode b, GridNode c, ref float area, ref float cutV, ref float fillV)
        {
            var va = new Vector3(a.x, a.z, a.y);
            var vb = new Vector3(b.x, b.z, b.y);
            var vc = new Vector3(c.x, c.z, c.y);
            area += Vector3.Cross(vb - va, vc - va).magnitude * 0.5f;
            float baseA = Mathf.Abs((b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y)) * 0.5f;
            float avgZ = (a.z + b.z + c.z) / 3f;
            if (avgZ >= 0f) cutV += baseA * avgZ;
            else fillV += baseA * (-avgZ);
        }
    }
}