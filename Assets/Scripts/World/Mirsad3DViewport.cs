using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using MirsadUnity.Core;

namespace MirsadUnity.World
{
    public class Mirsad3DViewport : MonoBehaviour
    {
        private Camera _cam;
        private Transform _worldGroup;
        private Shader _litShader;
        private float _yaw = 0.7f;
        private float _pitch = 0.65f;
        private float _dist = 95f;
        private Vector3 _target = Vector3.zero;
        private Vector2 _lastPointer;
        private bool _dragging;

        public void Initialize(Camera cam)
        {
            _cam = cam;
            _litShader = Resources.Load<Shader>("NeonLit") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var go = new GameObject("Mirsad3DWorld");
            _worldGroup = go.transform;
            BuildReferenceGrid();
            UpdateCamera();
        }

        private void BuildReferenceGrid()
        {
            var gridGo = new GameObject("ReferenceFloor");
            gridGo.transform.SetParent(transform, false);
            var mf = gridGo.AddComponent<MeshFilter>();
            var mr = gridGo.AddComponent<MeshRenderer>();
            var mesh = new Mesh();
            var verts = new List<Vector3>();
            var indices = new List<int>();
            int idx = 0;
            for (int i = -5; i <= 5; i++)
            {
                float c = i * 20f;
                verts.Add(new Vector3(-100f, 0f, c)); verts.Add(new Vector3(100f, 0f, c));
                indices.Add(idx++); indices.Add(idx++);
                verts.Add(new Vector3(c, 0f, -100f)); verts.Add(new Vector3(c, 0f, 100f));
                indices.Add(idx++); indices.Add(idx++);
            }
            mesh.SetVertices(verts);
            mesh.SetIndices(indices, MeshTopology.Lines, 0);
            mf.sharedMesh = mesh;
            var mat = new Material(_litShader);
            mat.color = new Color(0.22f, 0.34f, 0.44f, 0.6f);
            mr.sharedMaterial = mat;
        }

        public void RebuildFromProject(MirsadProject proj)
        {
            if (_worldGroup == null) return;
            for (int i = _worldGroup.childCount - 1; i >= 0; i--)
                Destroy(_worldGroup.GetChild(i).gameObject);

            if (proj == null) return;

            // Render user-created DEM/TIN Grids
            foreach (var g in proj.grids)
                BuildGridMesh(g);

            // Render user-created Spatial Elements
            var visLayers = new Dictionary<string, bool>();
            foreach (var lyr in proj.layers)
                visLayers[lyr.id] = lyr.visible;

            foreach (var el in proj.elements)
            {
                if (visLayers.TryGetValue(el.layerId, out bool vis) && !vis) continue;
                if (el.points.Count == 0) continue;
                Color col = MirsadModels.GetElementColor(el.elementType);
                var mat = new Material(_litShader);
                mat.color = col;

                if (el.geomKind == "point" || el.points.Count == 1)
                {
                    var cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    cyl.transform.SetParent(_worldGroup, false);
                    float h = Mathf.Max(1.5f, el.height);
                    cyl.transform.position = new Vector3(el.points[0].x, el.elevation + h * 0.5f, el.points[0].y);
                    cyl.transform.localScale = new Vector3(3.5f, h * 0.5f, 3.5f);
                    cyl.GetComponent<Renderer>().sharedMaterial = mat;
                }
                else if (el.geomKind == "line" || el.points.Count == 2)
                {
                    for (int i = 0; i < el.points.Count - 1; i++)
                    {
                        var a = new Vector3(el.points[i].x, el.elevation + 0.8f, el.points[i].y);
                        var b = new Vector3(el.points[i + 1].x, el.elevation + 0.8f, el.points[i + 1].y);
                        float len = Vector3.Distance(a, b);
                        if (len < 0.1f) continue;
                        var seg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        seg.transform.SetParent(_worldGroup, false);
                        seg.transform.position = (a + b) * 0.5f;
                        seg.transform.LookAt(b);
                        seg.transform.localScale = new Vector3(2f, 1.4f, len);
                        seg.GetComponent<Renderer>().sharedMaterial = mat;
                    }
                }
                else
                {
                    Vector2 c = MirsadUnity.Engine.MirsadGeometry.Centroid(el.points);
                    float area = MirsadUnity.Engine.MirsadGeometry.PolygonArea(el.points);
                    float side = Mathf.Clamp(Mathf.Sqrt(Mathf.Max(16f, area)), 5f, 70f);
                    float h = Mathf.Max(2f, el.height);
                    var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    box.transform.SetParent(_worldGroup, false);
                    box.transform.position = new Vector3(c.x, el.elevation + h * 0.5f, c.y);
                    box.transform.localScale = new Vector3(side, h, side);
                    box.GetComponent<Renderer>().sharedMaterial = mat;
                }
            }
        }

        private void BuildGridMesh(ElevationGrid g)
        {
            if (g.nodes.Count < 4 || g.rows < 2 || g.cols < 2) return;
            var go = new GameObject("Grid_" + g.name);
            go.transform.SetParent(_worldGroup, false);
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            var mesh = new Mesh();
            var verts = new Vector3[g.nodes.Count];
            for (int i = 0; i < g.nodes.Count; i++)
                verts[i] = new Vector3(g.nodes[i].x, g.nodes[i].z, g.nodes[i].y);
            var tris = new List<int>();
            for (int r = 0; r < g.rows - 1; r++)
            {
                for (int c = 0; c < g.cols - 1; c++)
                {
                    int i0 = r * g.cols + c;
                    int i1 = i0 + 1;
                    int i2 = i0 + g.cols;
                    int i3 = i2 + 1;
                    if (i3 >= g.nodes.Count) continue;
                    tris.Add(i0); tris.Add(i2); tris.Add(i1);
                    tris.Add(i1); tris.Add(i2); tris.Add(i3);
                }
            }
            mesh.vertices = verts;
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mf.sharedMesh = mesh;
            var mat = new Material(_litShader);
            mat.color = new Color(0.20f, 0.58f, 0.48f, 0.85f);
            mr.sharedMaterial = mat;
        }

        private void Update()
        {
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
            {
                var pos = Touchscreen.current.primaryTouch.position.ReadValue();
                if (pos.y > Screen.height * 0.14f && pos.y < Screen.height * 0.84f)
                {
                    if (!_dragging) { _dragging = true; _lastPointer = pos; }
                    else
                    {
                        var delta = pos - _lastPointer;
                        _lastPointer = pos;
                        _yaw -= delta.x * 0.006f;
                        _pitch = Mathf.Clamp(_pitch - delta.y * 0.006f, 0.15f, 1.45f);
                        UpdateCamera();
                    }
                }
            }
            else
            {
                _dragging = false;
            }
        }

        private void UpdateCamera()
        {
            if (_cam == null) return;
            var off = new Vector3(
                Mathf.Cos(_pitch) * Mathf.Sin(_yaw) * _dist,
                Mathf.Sin(_pitch) * _dist,
                Mathf.Cos(_pitch) * Mathf.Cos(_yaw) * _dist
            );
            _cam.transform.position = _target + off;
            _cam.transform.LookAt(_target, Vector3.up);
        }
    }
}