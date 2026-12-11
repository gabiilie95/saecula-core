using System.Collections.Generic;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Core
{
    public static class Prims
    {
        static readonly Dictionary<Color, Material> sharedMaterials = new Dictionary<Color, Material>();
        static Material baseMaterial;
        static Shader triplanar;
        static readonly Dictionary<string, Material> surfaceMaterials = new Dictionary<string, Material>();

        // The game's own lit material to copy, when it has one (Subura, URP: a primitive's material in a player build is the Built-in default, which URP cannot
        // draw); unset, the pipeline's default lit material is borrowed once from a throwaway primitive, as Ancient Empires always did.
        public static System.Func<Material> BaseLit;

        // The pipeline's default lit material, borrowed once from a throwaway primitive.
        static Material BaseMaterial
        {
            get
            {
                if (baseMaterial == null && BaseLit != null) baseMaterial = BaseLit();
                if (baseMaterial == null)
                {
                    var probe = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    baseMaterial = probe.GetComponent<Renderer>().sharedMaterial;
                    Object.Destroy(probe);
                }
                return baseMaterial;
            }
        }

        // A material for a Surface: plain tint, or a procedural texture projected from world space
        // so it lines up at a consistent scale on any shape. Falls back to plain colour if the shader is missing.
        public static Material ForSurface(Surface s, bool objectSpace = false)
        {
            if (s.kind == TexKind.None) return Shared(s.tint);
            string key = $"{s.kind}|{s.tint}|{s.tile:0.##}|{objectSpace}";
            if (surfaceMaterials.TryGetValue(key, out var m) && m != null) return m;

            if (triplanar == null) triplanar = ShaderLib.Find("Ancient/Triplanar");
            if (triplanar == null) return Shared(s.tint);

            var maps = ProcTex.Real(s.kind);
            m = new Material(triplanar) { color = maps != null ? ProcTex.EaseTint(s.kind, s.tint) : s.tint, mainTexture = ProcTex.Get(s.kind), enableInstancing = true };
            if (maps != null && maps[1] != null && maps[2] != null)
            {
                // A real material: its normal and roughness maps give depth and a believable sheen.
                m.SetTexture("_BumpMap", maps[1]);
                m.SetTexture("_RoughTex", maps[2]);
                m.SetFloat("_HasMaps", 1f);
            }
            m.SetFloat("_Tile", ProcTex.Tile(s.kind, s.tile));
            m.SetFloat("_ObjSpace", objectSpace ? 1f : 0f);
            m.SetFloat("_Glossiness", 0.04f);
            surfaceMaterials[key] = m;
            if (!objectSpace) tints[m] = new Tint { family = $"{s.kind}|{s.tile:0.##}", tint = m.color };          // (an object-space texture is not merged: StructureBatcher)
            return m;
        }

        // Nothing in antiquity was glossy: keep every material matte so colours read true.
        static void Matte(Material m)
        {
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.06f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.06f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        }

        static readonly Dictionary<Color, Material> skinMaterials = new Dictionary<Color, Material>();

        // Skin has a faint sheen, unlike cloth and wood.
        public static Material Skin(Color color)
        {
            if (!skinMaterials.TryGetValue(color, out var mat) || mat == null)
            {
                mat = new Material(BaseMaterial) { color = color, enableInstancing = true };
                float smooth = PeopleMatte.SkinProcedural(PeopleMatte.On);          // (0.32 before ANCIENT_PEOPLE_MATTE)
                if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smooth);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smooth);
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
                skinMaterials[color] = mat;
            }
            return mat;
        }

        // Metal catches the light.
        public static Material Metal(Color color)
        {
            var key = new Color(color.r, color.g, color.b, 0.5f);
            if (!skinMaterials.TryGetValue(key, out var mat) || mat == null)
            {
                mat = new Material(BaseMaterial) { color = color, enableInstancing = true };
                if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.55f);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.55f);
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.6f);
                skinMaterials[key] = mat;
            }
            return mat;
        }

        // A fresh lit material (the pipeline's standard shader) for models that bring their own textures.
        public static Material NewLit() => new Material(BaseMaterial);

        // The shared mesh of a primitive, for code that merges shapes straight into a mesh without an object for each (Rts/RuinArt.cs). Never destroy it.
        public static Mesh PrimitiveMeshOf(PrimitiveType type) => PrimitiveMesh(type);

        // One material per colour: cheap for hundreds of trees and building parts.
        public static Material Shared(Color color)
        {
            if (!sharedMaterials.TryGetValue(color, out var mat) || mat == null)
            {
                mat = new Material(BaseMaterial) { color = color, enableInstancing = true };
                Matte(mat);
                sharedMaterials[color] = mat;
                tints[mat] = new Tint { family = "flat", tint = color };
            }
            return mat;
        }

        // ---- twins: one material for all the colours of a kind of surface (docs/PERF_PASS.md)
        // A building's flat-coloured parts used a material each (one for every colour, a dozen to a house) and its textured ones one for every tint of every texture, and each material was a draw of its own in
        // every pass. The parts of a kind of surface differ only in colour, so StructureBatcher merges them into one mesh with the colour in the mesh (vertex colours) and draws it with the kind's twin: the same
        // shader with the colour taken from the vertex (Ancient/VertexTint for the flat ones, Ancient/Triplanar with _VertexTint for the textured ones). ANCIENT_TINT_MERGE=1 turns it on.
        // OFF unless ANCIENT_TINT_MERGE=1: it saves 9 per cent of the processor in the overview (-19 % draw calls, -33 % set-pass calls) and 4 per cent on foot, but a merged mesh is lit by the lights chosen for its
        // bounds and the colour has eight bits, so some faces near a lantern come out a few per cent darker (docs/PERF_PASS.md has the pictures): the owner's call.
        public static bool TintMerge = Switches.Raw("ANCIENT_TINT_MERGE") == "1";
        sealed class Tint { public string family; public Color tint; }
        static readonly Dictionary<Material, Tint> tints = new Dictionary<Material, Tint>();
        static readonly Dictionary<string, Material> twins = new Dictionary<string, Material>();
        static Shader vertexTintShader;

        // The twin of a material made by Shared or ForSurface, and the colour it had (what goes in the vertices); false for any other material, which merges by itself as ever.
        public static bool TryTwin(Material m, out Material twin, out Color tint)
        {
            twin = null; tint = default;
            if (!TintMerge || m == null || !tints.TryGetValue(m, out var t)) return false;
            if (!twins.TryGetValue(t.family, out twin) || twin == null)
            {
                if (t.family == "flat")
                {
                    if (vertexTintShader == null) vertexTintShader = ShaderLib.Find("Ancient/VertexTint");
                    if (vertexTintShader == null) return false;
                    twin = new Material(vertexTintShader) { name = "Tint flat", enableInstancing = true };
                    twin.SetFloat("_Glossiness", 0.06f); twin.SetFloat("_Metallic", 0f);
                }
                else
                {
                    if (!m.HasProperty("_VertexTint")) return false;
                    twin = new Material(m) { name = "Tint " + t.family, color = Color.white, enableInstancing = true };
                    twin.SetFloat("_VertexTint", 1f);
                }
                twins[t.family] = twin;
            }
            tint = t.tint;
            return true;
        }

        // A lit material showing a texture, e.g. the painted terrain.
        public static Material Textured(Texture2D texture)
        {
            var m = new Material(BaseMaterial) { mainTexture = texture, color = Color.white };
            Matte(m);
            return m;
        }


#if UNITY_EDITOR
        // Editor only (Dev/BuildingClip): when this is set, every part made is entered with the place in the art code that asked for it ("Window < Storehouse BuildingArt.cs:1004"),
        // so a clip in a report can be found in the code. Null (off) everywhere else.
        public static Dictionary<GameObject, string> Sites;

        static void Note(GameObject go)
        {
            if (Sites == null || go == null) return;
            var trace = new System.Diagnostics.StackTrace(1, true);
            string kit = null, owner = null;
            for (int i = 0; i < trace.FrameCount; i++)
            {
                var f = trace.GetFrame(i);
                var m = f.GetMethod();
                var type = m != null ? m.DeclaringType : null;
                if (type == null || type == typeof(Prims)) continue;
                if (type.Name == "Kit" || type.Name == "Mk") { kit = m.Name; continue; }                           // the outermost Kit call wins: Window, not the Box it is made of
                string file = f.GetFileName();
                owner = m.Name + (file != null ? " " + System.IO.Path.GetFileName(file) + ":" + f.GetFileLineNumber() : "");
                break;
            }
            Sites[go] = (kit != null ? kit + " < " : "") + (owner ?? "?");
        }
#endif

        public static bool FastParts = Switches.Raw("ANCIENT_FAST_PARTS") != "0";          // (=0: the old way, for comparison)
        static readonly System.Collections.Generic.Dictionary<PrimitiveType, Mesh> primitiveMeshes = new System.Collections.Generic.Dictionary<PrimitiveType, Mesh>();
        static Mesh PrimitiveMesh(PrimitiveType type)
        {
            if (primitiveMeshes.TryGetValue(type, out var m) && m != null) return m;
            var tmp = GameObject.CreatePrimitive(type);
            m = tmp.GetComponent<MeshFilter>().sharedMesh;
            if (Application.isPlaying) Object.Destroy(tmp); else Object.DestroyImmediate(tmp);
            primitiveMeshes[type] = m;
            return m;
        }

        // By default a primitive has no collider (most spatial queries are done by hand). Pass
        // solid = true for things the player's hero walks on or into. Cylinders and capsules get
        // a box collider so their tops are flat and walkable. `shared` uses one material per
        // colour instead of a private copy.
        public static GameObject Make(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, Color color,
                                      bool solid = false, bool shared = false)
        {
            GameObject go;
            if (!solid && FastParts)
            {
                // No collider is wanted: make the object by hand with the primitive's mesh. CreatePrimitive makes a collider (and registers it with the physics) only for it to be destroyed at the end of the
                // frame, and a person is some 200 of these (the rest of the weapons, helmets and armour of his people, hidden until his look needs them): 20 to 40 ms of a spawn.
                go = new GameObject(type.ToString());
                go.AddComponent<MeshFilter>().sharedMesh = PrimitiveMesh(type);
                go.AddComponent<MeshRenderer>();
            }
            else
            {
                go = GameObject.CreatePrimitive(type);
                var collider = go.GetComponent<Collider>();
                if (!solid)
                {
                    Object.Destroy(collider);
                }
                else if (type == PrimitiveType.Cylinder || type == PrimitiveType.Capsule)
                {
                    Object.Destroy(collider);
                    var box = go.AddComponent<BoxCollider>();
                    box.center = Vector3.zero;
                    box.size = new Vector3(1f, 2f, 1f);
                }
            }

            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;

            // Every part of one colour shares one material (code that wants its own copy to change reads renderer.material, which makes one):
            // a material per part would stop the engine drawing them together and cost a state change each.
            go.GetComponent<Renderer>().sharedMaterial = Shared(color);
#if UNITY_EDITOR
            Note(go);
#endif
            return go;
        }

        public static GameObject Make(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, Surface surface,
                                      bool solid = false)
        {
            var go = Make(type, parent, localPos, localScale, surface.tint, solid, true);
            go.GetComponent<Renderer>().sharedMaterial = ForSurface(surface);
            return go;
        }

        // A procedural mesh (see MeshFactory) with a shared material and no collider.
        public static GameObject MakeMesh(Mesh mesh, Transform parent, Vector3 localPos, Vector3 localEuler, Surface surface)
        {
            var go = new GameObject(mesh.name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = ForSurface(surface);
#if UNITY_EDITOR
            Note(go);
#endif
            return go;
        }
    }
}
