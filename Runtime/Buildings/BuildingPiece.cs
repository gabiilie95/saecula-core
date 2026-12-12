// Stands one shared building in a game's world (Documentation~/BUILDINGS.md): the model turned into the manifest's frame (door side
// on +z), its atlas on a copy of the game's own lit material (render pipelines differ: the game passes the material), box colliders
// from the manifest's solids, and, when the building has a hand-made room and the game asks, the interior: its meshes, the walls'
// and furniture's collision boxes, the stair and floor slabs as mesh colliders, lamps, and the doorways cut through the model's wall
// so they are real openings. Ancient Empires keeps its own loader (plots, tiers, its room code); this one is for a game without one.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Saecula.Core.Buildings
{
    public sealed class BuildOptions
    {
        public Material BaseLit;                // the game's lit material to copy (URP Lit in a URP game); required in a player build
        public bool Interior = true;            // build the hand-made room when the model has one
        public bool Colliders = true;
        public bool Lamps = true;               // the sidecar's lamps and hearths as point lights (the daylight hints are left to the game)
        public int MaxLamps = 4;
        public float LampScale = 1f;            // on every lamp's brightness (the sidecars' numbers suit the Built-in pipeline's capped falloff: a URP game passes about 0.3)
        public float LampReach = 1f;            // on every lamp's range
        public bool Windows = true;             // the room's windows are cut through the model's wall too (not where the model's openings are real)
        public Material Glow;                   // an unlit material for the windows lit at night (the manifest's `windows`); null: none are made
        public int GlowShare = 38;              // of a hundred open windows, how many have a lamp behind them
        public bool ShellShadows = true;        // the shell shades its room from the sun: its faces cast shadows from both sides, the room's own meshes cast none
        public bool Occlusion = true;           // the broad occlusion map, when the base material's shader has one (`_OcclusionMap`)
        public int Layer = 0;
    }

    public sealed class BuiltBuilding
    {
        public string Id;
        public GameObject Root;                 // at the plot's middle on the ground; +z the street
        public BuildingManifest Manifest;       // may be null
        public InteriorSidecar Sidecar;         // null when no room was built
        public bool DoorCut;                    // the model's wall was opened at its doorways
        public int WindowsCut;                  // and at this many of the room's windows
        public MeshRenderer Glow;               // the windows lit at night, one mesh; off until SetGlow turns it up
        public int GlowWindows;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), PlainColor = Shader.PropertyToID("_Color");
        MaterialPropertyBlock block;
        /// <summary>The lit windows' brightness, 0 (day: not drawn) to 1 (night), in a lamp's colour.</summary>
        public void SetGlow(float k, Color colour)
        {
            if (Glow == null) return;
            bool on = k > 0.02f;
            if (Glow.enabled != on) Glow.enabled = on;
            if (!on) return;
            if (block == null) block = new MaterialPropertyBlock();
            var c = new Color(colour.r * k, colour.g * k, colour.b * k, 1f);
            block.SetColor(BaseColor, c); block.SetColor(PlainColor, c);
            Glow.SetPropertyBlock(block);
        }
        public Bounds LocalBounds;
        public readonly List<Light> Lamps = new List<Light>();

        public Vector3 World(float x, float y, float z) => Root.transform.TransformPoint(new Vector3(x, y, z));
        /// <summary>A place people use (the sidecar's `spawns`: Work_Bar, Seat_Bench, Bed_...), in the world; false when there is none.</summary>
        public bool Spawn(string name, out Vector3 at, out float yaw)
        {
            at = default; yaw = 0;
            if (Sidecar == null) return false;
            foreach (var s in Sidecar.Spawns)
                if (s.Name == name) { at = World(s.X, s.Y, s.Z); yaw = Root.transform.eulerAngles.y + s.Yaw; return true; }
            return false;
        }
        /// <summary>A step outside the main door, in the world.</summary>
        public Vector3 DoorStep(float outBy = 1.2f)
        {
            if (Manifest != null && Manifest.HasDoor) return World(Manifest.DoorX, Manifest.DoorFloor, Manifest.DoorZ + outBy);
            return World(0, 0, LocalBounds.max.z + outBy);
        }
    }

    public static class BuildingPiece
    {
        static readonly Quaternion Turn = Quaternion.Euler(0f, 180f, 0f);          // the FBX's door side is on -z; the manifest's on +z
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static readonly Dictionary<string, Mesh> shells = new Dictionary<string, Mesh>();

        /// <summary>Builds `id` under `parent` at `position` (the plot's middle on the ground) turned `yaw` degrees about y. Null when the
        /// library has no such model.</summary>
        public static BuiltBuilding Build(string id, Transform parent, Vector3 position, float yaw, BuildOptions o = null)
        {
            o = o ?? new BuildOptions();
            var item = BuildingLibrary.Find(id);
            if (item == null || item.model == null) { Debug.LogWarning("SAECULA BUILDINGS: no model '" + id + "' in the library"); return null; }
            var b = new BuiltBuilding { Id = id, Manifest = BuildingLibrary.ManifestOf(id) };
            b.Root = new GameObject(id);
            b.Root.layer = o.Layer;
            b.Root.transform.SetParent(parent, false);
            b.Root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));

            var side = o.Interior && item.interior != null ? BuildingLibrary.SidecarOf(id) : null;
            if (side != null && !Readable(item.interior)) { Debug.LogWarning($"SAECULA BUILDINGS: {id}: the interior's meshes are not readable: no room"); side = null; }
            var mat = MaterialFor(id, item.atlas, item.ao, o);

            // ---- the shell
            List<BBox> cuts = side != null && (b.Manifest == null || !b.Manifest.RealDoor) ? side.ShellCuts() : null;
            if (cuts != null && o.Windows) { var win = side.WindowCuts(); b.WindowsCut = win.Count; cuts.AddRange(win); }
            Mesh shell = cuts != null && cuts.Count > 0 ? CutShell(id, item.model, cuts) : null;
            if (shell != null)
            {
                var go = Child(b.Root, "Shell", o.Layer);
                go.AddComponent<MeshFilter>().sharedMesh = shell;
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
                if (o.ShellShadows && side != null) mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
                b.DoorCut = true;
                b.LocalBounds = shell.bounds;
            }
            else
            {
                var inst = UnityEngine.Object.Instantiate(item.model, b.Root.transform, false);
                inst.name = "Shell";
                inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Turn; inst.transform.localScale = Vector3.one;
                bool first = true;
                foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                {
                    r.sharedMaterial = mat; r.gameObject.layer = o.Layer;
                    if (o.ShellShadows && side != null) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
                    var lb = LocalOf(b.Root.transform, r.bounds);
                    if (first) { b.LocalBounds = lb; first = false; } else b.LocalBounds.Encapsulate(lb);
                }
            }

            // ---- the interior
            if (side != null)
            {
                b.Sidecar = side;
                BuildInterior(b, item, side, o);
            }

            // ---- the windows lit at night: a pane just proud of the dark at the back of the reveal, for a fixed share of the open windows
            if (o.Glow != null && b.Manifest != null && b.Manifest.Windows.Count > 0)
            {
                var vs = new List<Vector3>(); var tr = new List<int>();
                foreach (var w in b.Manifest.Windows)
                {
                    if (w.W < 0.2f || w.H < 0.2f || w.Lot >= o.GlowShare) continue;
                    Vector3 n = new Vector3(w.OutX, 0f, w.OutZ), t = new Vector3(w.OutZ, 0f, -w.OutX), c = new Vector3(w.X, w.Y, w.Z) + n * 0.006f;
                    float hw = w.W * 0.5f - 0.01f, hh = w.H * 0.5f - 0.01f;
                    int at = vs.Count;
                    vs.Add(c - t * hw - Vector3.up * hh); vs.Add(c + t * hw - Vector3.up * hh); vs.Add(c + t * hw + Vector3.up * hh); vs.Add(c - t * hw + Vector3.up * hh);
                    tr.Add(at); tr.Add(at + 1); tr.Add(at + 2); tr.Add(at); tr.Add(at + 2); tr.Add(at + 3);          // (both windings: seen whatever the material culls)
                    tr.Add(at); tr.Add(at + 2); tr.Add(at + 1); tr.Add(at); tr.Add(at + 3); tr.Add(at + 2);
                    b.GlowWindows++;
                }
                if (b.GlowWindows > 0)
                {
                    var mesh = new Mesh { name = id + " window glow" };
                    mesh.SetVertices(vs); mesh.SetTriangles(tr, 0); mesh.RecalculateBounds();
                    var go = Child(b.Root, "Window glow", o.Layer);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    b.Glow = go.AddComponent<MeshRenderer>();
                    b.Glow.sharedMaterial = o.Glow;
                    b.Glow.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; b.Glow.receiveShadows = false;
                    b.Glow.enabled = false;
                }
            }

            // ---- collision: the manifest's solids (a solid that holds the room is left out when the room stands: its walls collide instead)
            if (o.Colliders)
            {
                var col = Child(b.Root, "Solids", o.Layer);
                int n = 0;
                if (b.Manifest != null)
                    foreach (var s in b.Manifest.Solids)
                    {
                        if (side != null && HoldsARoom(s.Box, side)) continue;
                        AddBox(col, s.Box); n++;
                    }
                if (n == 0 && side == null) AddBox(col, new BBox(b.LocalBounds.center.x, b.LocalBounds.center.y, b.LocalBounds.center.z, b.LocalBounds.size.x, b.LocalBounds.size.y, b.LocalBounds.size.z));
            }
            return b;
        }

        static bool HoldsARoom(BBox solid, InteriorSidecar side)
        {
            foreach (var r in side.Rooms)
                if (solid.Holds((r.MinX + r.MaxX) / 2, Mathf.Clamp((r.MinY + r.MaxY) / 2, solid.MinY, solid.MaxY), (r.MinZ + r.MaxZ) / 2)) return true;
            return false;
        }

        static void BuildInterior(BuiltBuilding b, BuildingLibrary.Item item, InteriorSidecar side, BuildOptions o)
        {
            var root = Child(b.Root, "Interior", o.Layer);
            var mat = MaterialFor(b.Id + " interior", item.interiorAtlas, null, o);
            var toRoot = item.interior.transform.worldToLocalMatrix;
            var turn = Matrix4x4.Rotate(Turn);
            foreach (var mf in item.interior.GetComponentsInChildren<MeshFilter>(true))
            {
                var m = mf.sharedMesh;
                if (m == null) continue;
                var baked = Bake(m, turn * toRoot * mf.transform.localToWorldMatrix, mf.name);
                var go = Child(root, mf.name, o.Layer);
                go.AddComponent<MeshFilter>().sharedMesh = baked;
                var imr = go.AddComponent<MeshRenderer>(); imr.sharedMaterial = mat;
                if (o.ShellShadows) imr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                string n = mf.name;
                bool walked = n.StartsWith("Stair_", StringComparison.Ordinal) || n.StartsWith("UpperFloor", StringComparison.Ordinal) || n.StartsWith("Landing", StringComparison.Ordinal) || n.StartsWith("Rail_", StringComparison.Ordinal);
                if (o.Colliders && walked) go.AddComponent<MeshCollider>().sharedMesh = baked;
            }
            if (o.Colliders)
            {
                var walls = Child(root, "Wall colliders", o.Layer);
                foreach (var w in side.WallColliders) AddBox(walls, w);
                var things = Child(root, "Furniture colliders", o.Layer);
                foreach (var ob in side.Objects) foreach (var c in ob.Colliders) AddBox(things, c);
                var floors = Child(root, "Floor colliders", o.Layer);          // a slab under each ground room, its top at the room's floor
                foreach (var r in side.Rooms)
                    if (r.MinY < side.FloorY + 0.6f) AddBox(floors, BBox.MinMax(r.MinX, r.MinY - 0.3f, r.MinZ, r.MaxX, r.MinY, r.MaxZ));
            }
            if (o.Lamps)
            {
                var lamps = Child(root, "Lamps", o.Layer);
                int n = 0;
                foreach (var l in side.Lights)
                {
                    if (l.Daylight || n >= o.MaxLamps) continue;
                    var lg = Child(lamps, l.Name ?? "Lamp", o.Layer).AddComponent<Light>();
                    lg.type = LightType.Point; lg.range = l.Range * o.LampReach; lg.intensity = l.Intensity * o.LampScale; lg.color = new Color(l.R, l.G, l.B); lg.shadows = LightShadows.None;
                    lg.transform.localPosition = new Vector3(l.X, l.Y, l.Z);
                    b.Lamps.Add(lg); n++;
                }
            }
        }

        // ---- meshes

        static bool Readable(GameObject model)
        {
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh != null && !mf.sharedMesh.isReadable) return false;
            return true;
        }

        static Mesh Bake(Mesh src, Matrix4x4 m, string name)
        {
            var vs = src.vertices; var ns = src.normals;
            for (int i = 0; i < vs.Length; i++) vs[i] = m.MultiplyPoint3x4(vs[i]);
            for (int i = 0; i < ns.Length; i++) ns[i] = m.MultiplyVector(ns[i]).normalized;
            var outp = new Mesh { name = name, indexFormat = vs.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            outp.vertices = vs; if (ns.Length == vs.Length) outp.normals = ns; outp.uv = src.uv; outp.triangles = src.triangles;
            outp.RecalculateBounds();
            return outp;
        }

        /// <summary>The model's parts joined in the manifest's frame with the boxes cut out; null when a part is not readable.</summary>
        static Mesh CutShell(string id, GameObject model, List<BBox> cuts)
        {
            if (shells.TryGetValue(id, out var cached) && cached != null) return cached;
            if (!Readable(model)) { Debug.LogWarning($"SAECULA BUILDINGS: {id}: the model's meshes are not readable: its doorway stays a painted door"); return null; }
            var verts = new List<MeshCut.Vert>(); var tris = new List<int>();
            var toRoot = model.transform.worldToLocalMatrix; var turn = Matrix4x4.Rotate(Turn);
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>(true))
            {
                var m = mf.sharedMesh;
                if (m == null) continue;
                var mx = turn * toRoot * mf.transform.localToWorldMatrix;
                var vs = m.vertices; var ns = m.normals; var us = m.uv; var tr = m.triangles;
                int at = verts.Count;
                for (int i = 0; i < vs.Length; i++)
                {
                    var p = mx.MultiplyPoint3x4(vs[i]);
                    var n = ns.Length == vs.Length ? mx.MultiplyVector(ns[i]).normalized : Vector3.up;
                    var u = us.Length == vs.Length ? us[i] : Vector2.zero;
                    verts.Add(new MeshCut.Vert { Px = p.x, Py = p.y, Pz = p.z, Nx = n.x, Ny = n.y, Nz = n.z, U = u.x, V = u.y });
                }
                for (int i = 0; i < tr.Length; i++) tris.Add(at + tr[i]);
            }
            var soup = MeshCut.Cut(verts, tris, cuts);
            int count = soup.Verts.Count;
            var ov = new Vector3[count]; var on = new Vector3[count]; var ou = new Vector2[count];
            for (int i = 0; i < count; i++) { var v = soup.Verts[i]; ov[i] = new Vector3(v.Px, v.Py, v.Pz); on[i] = new Vector3(v.Nx, v.Ny, v.Nz); ou[i] = new Vector2(v.U, v.V); }
            var mesh = new Mesh { name = id + " (doorways cut)", indexFormat = count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.vertices = ov; mesh.normals = on; mesh.uv = ou; mesh.triangles = soup.Tris.ToArray();
            mesh.RecalculateBounds();
            return shells[id] = mesh;
        }

        // ---- materials

        /// <summary>One material per (model, base material): the base's copy with the atlas on it, matte, the occlusion map when asked.</summary>
        public static Material MaterialFor(string id, Texture2D atlas, Texture2D ao, BuildOptions o)
        {
            string key = id + "|" + (o.BaseLit != null ? o.BaseLit.name : "") + (o.Occlusion && ao != null ? "|ao" : "");
            if (materials.TryGetValue(key, out var m) && m != null) return m;
            if (o.BaseLit != null) m = new Material(o.BaseLit);
            else
            {
                // No base material: a primitive's default (right in the editor and on the Built-in pipeline; a URP player must pass BaseLit).
                var prim = GameObject.CreatePrimitive(PrimitiveType.Quad);
                m = new Material(prim.GetComponent<Renderer>().sharedMaterial);
                UnityEngine.Object.Destroy(prim);
            }
            m.name = "Building " + id;
            m.mainTexture = atlas;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.05f);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.05f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            if (o.Occlusion && ao != null && m.HasProperty("_OcclusionMap"))
            {
                m.SetTexture("_OcclusionMap", ao);
                if (m.HasProperty("_OcclusionStrength")) m.SetFloat("_OcclusionStrength", 0.8f);
                m.EnableKeyword("_OCCLUSIONMAP");
            }
            m.enableInstancing = true;
            return materials[key] = m;
        }

        // ---- small things

        static GameObject Child(GameObject parent, string name, int layer)
        {
            var go = new GameObject(name);
            go.layer = layer;
            go.transform.SetParent(parent.transform, false);
            return go;
        }

        static void AddBox(GameObject on, BBox b)
        {
            if (b.Sx <= 0 || b.Sy <= 0 || b.Sz <= 0) return;
            var c = on.AddComponent<BoxCollider>();
            c.center = new Vector3(b.Cx, b.Cy, b.Cz);
            c.size = new Vector3(b.Sx, b.Sy, b.Sz);
        }

        static Bounds LocalOf(Transform root, Bounds world)
        {
            var c = root.InverseTransformPoint(world.center);
            var e = world.extents;
            var ax = root.InverseTransformVector(new Vector3(e.x, 0, 0)); var ay = root.InverseTransformVector(new Vector3(0, e.y, 0)); var az = root.InverseTransformVector(new Vector3(0, 0, e.z));
            var ext = new Vector3(Mathf.Abs(ax.x) + Mathf.Abs(ay.x) + Mathf.Abs(az.x), Mathf.Abs(ax.y) + Mathf.Abs(ay.y) + Mathf.Abs(az.y), Mathf.Abs(ax.z) + Mathf.Abs(ay.z) + Mathf.Abs(az.z));
            return new Bounds(c, ext * 2f);
        }
    }
}
