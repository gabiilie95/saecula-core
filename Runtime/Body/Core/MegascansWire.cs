using System.Collections.Generic;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Core
{
    // Quixel Megascans scans from Fab (downloaded 2026-11-25, one 1K colour / normal / roughness set each, Assets/ThirdParty/Megascans; THIRD_PARTY.md). They replace the Poly Haven walls and roofs for the Roman
    // look: old plaster, limestone and stone walls, the rubble-stone wall, and dry gravel for the ground (terrain earth and the earth floors). One switch, ANCIENT_MEGASCANS (on in play, off in a batch run):
    // off, none of this is asked for and every surface keeps the scan it had. The ruins of Rome's buildings are also dressed with a broken column, a capital and heaps of limestone rubble (the models are in
    // Resources/Megascans/Models; they are loaded the first time a ruin is made). New code here; the hooks are one line each in ProcTex (Real, Tile), Land.Material and Ruins.Create.
    public static class MegascansWire
    {
        public static bool On = Switches.Bool("ANCIENT_MEGASCANS", true, false);

        public const string Folder = "Megascans/";
        public struct Scan { public string id; public float repeat, nominal; public Scan(string id, float repeat, float nominal) { this.id = id; this.repeat = repeat; this.nominal = nominal; } }

        // The kinds taken over, with the repeat (real metres one tile covers) and the nominal repeat the building surfaces were tuned with (the same pair the scan before it had).
        static readonly Dictionary<TexKind, Scan> scans = new Dictionary<TexKind, Scan>
        {
            { TexKind.Plaster, new Scan("roman_old_plaster", 2f, 3f) },
            { TexKind.Ashlar, new Scan("roman_limestone_wall", 1.9f, 1.6f) },
            { TexKind.Stone, new Scan("roman_stone_wall", 1.5f, 1.4f) },
            { TexKind.Polygonal, new Scan("roman_cobblestone_wall", 2.1f, 1.7f) },
            { TexKind.Soil, new Scan("dry_gravel", 3.15f, 1.8f) },
        };
        public static readonly string[] AllIds = { "roman_old_plaster", "roman_limestone_wall", "roman_stone_wall", "roman_cobblestone_wall", "ground_gravel", "dry_gravel" };
        public static readonly string[] ModelIds = { "capital", "column", "rubble", "rocks" };

        public static bool TryGet(TexKind kind, out Scan scan)
        {
            scan = default;
            return On && scans.TryGetValue(kind, out scan);
        }

        // The terrain's earth: [colour, normal] (null when off or when the files are missing).
        public static bool TerrainDirt(out Texture2D color, out Texture2D bump)
        {
            color = bump = null;
            if (!On) return false;
            color = Resources.Load<Texture2D>(Folder + "ground_gravel_Color");
            bump = Resources.Load<Texture2D>(Folder + "ground_gravel_Normal");
            return color != null;
        }

        // ------------------------------------------------------------ the models

        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        // Height in metres each model is stood at (the scans come in the scanner's own units: the size is set here, from the mesh's own bounds).
        static float HeightOf(string id) => id == "column" ? 1.7f : id == "capital" ? 0.7f : id == "rocks" ? 0.8f : 0.45f;

        public static Mesh Mesh(string id)
        {
            if (meshes.TryGetValue(id, out var m)) return m;
            var go = Resources.Load<GameObject>(Folder + "Models/" + id);
            var mf = go != null ? go.GetComponentInChildren<MeshFilter>() : null;
            m = mf != null ? mf.sharedMesh : null;
            meshes[id] = m;
            return m;
        }

        public static Material Material(string id)
        {
            if (materials.TryGetValue(id, out var mat) && mat != null) return mat;
            var color = Resources.Load<Texture2D>(Folder + "Models/" + id + "_Color");
            if (color == null) return null;
            mat = Prims.Textured(color);
            var normal = Resources.Load<Texture2D>(Folder + "Models/" + id + "_Normal");
            if (normal != null && mat.HasProperty("_BumpMap")) { mat.SetTexture("_BumpMap", normal); mat.EnableKeyword("_NORMALMAP"); }
            mat.name = "Megascans " + id;
            materials[id] = mat;
            return mat;
        }

        // One scaled, stood-up piece as a child of `parent` (the model's own bottom on the ground: its bounds' lowest point is lifted to y).
        static GameObject Piece(Transform parent, string id, Vector3 local, float yaw, float height, float lean = 0f)
        {
            var mesh = Mesh(id); var mat = Material(id);
            if (mesh == null || mat == null) return null;
            var b = mesh.bounds;
            float s = b.size.y > 0.0001f ? height / b.size.y : 1f;
            var go = new GameObject("Megascans " + id);
            go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.Euler(lean, yaw, 0f);
            go.transform.localScale = Vector3.one * s;
            go.transform.localPosition = local + Vector3.up * (-b.min.y * s);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        // The extra things lying about the ruin of a Roman building (the footprint's width and depth in metres; `seed` makes the same ruin look the same everywhere, on a mirror too). Returns how many pieces.
        public static int DressRuin(Transform ruin, Vector2 footprint, int seed)
        {
            if (!On || ruin == null) return 0;
            // The pieces hang on a root of their own beside the ruin (not under it: a ruin is one renderer on one mesh, and the ruins section counts them), which follows the ruin down when it sinks and goes with it.
            var rootGo = new GameObject("Megascans dress");
            rootGo.transform.SetParent(ruin.parent, false);
            rootGo.transform.SetPositionAndRotation(ruin.position, ruin.rotation);
            var follow = ruin.gameObject.AddComponent<MegascansRuinFollow>();
            follow.root = rootGo.transform;
            int made = DressInto(rootGo.transform, footprint, seed);
            if (made == 0) { Object.Destroy(rootGo); Object.Destroy(follow); }
            return made;
        }

        static int DressInto(Transform ruin, Vector2 footprint, int seed)
        {
            var rng = new System.Random(seed * 31 + 7);
            float w = Mathf.Max(footprint.x, 2f) * 0.32f, d = Mathf.Max(footprint.y, 2f) * 0.32f;
            int n = 0;
            int heaps = footprint.x * footprint.y > 60f ? 2 : 1;
            for (int i = 0; i < heaps; i++)
                if (Piece(ruin, i == 0 ? "rubble" : "rocks", new Vector3(Rand(rng, w), 0f, Rand(rng, d)), rng.Next(360), HeightOf(i == 0 ? "rubble" : "rocks") * (0.8f + 0.5f * (float)rng.NextDouble())) != null) n++;
            if (footprint.x * footprint.y > 90f && rng.Next(100) < 70)
                if (Piece(ruin, "column", new Vector3(Rand(rng, w), 0f, Rand(rng, d)), rng.Next(360), HeightOf("column") * (0.7f + 0.4f * (float)rng.NextDouble())) != null) n++;
            if (footprint.x * footprint.y > 120f && rng.Next(100) < 50)
                if (Piece(ruin, "capital", new Vector3(Rand(rng, w), 0f, Rand(rng, d)), rng.Next(360), HeightOf("capital"), 80f) != null) n++;
            return n;
        }
        static float Rand(System.Random rng, float half) => ((float)rng.NextDouble() * 2f - 1f) * half;

        // Tests: forget what was loaded.
        public static void Forget() { meshes.Clear(); materials.Clear(); }
    }
    // Keeps a ruin's dressing where the ruin is (it sinks away before it is gone) and takes it away with it.
    public sealed class MegascansRuinFollow : MonoBehaviour
    {
        public Transform root;
        void LateUpdate() { if (root != null && (root.position != transform.position)) root.position = transform.position; }
        void OnDestroy() { if (root != null) Object.Destroy(root.gameObject); }
    }
}
