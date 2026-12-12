// The shared buildings a game can stand in its world (Documentation~/BUILDINGS.md): one item per model, naming the model, its atlas,
// the broad occlusion map on the same UVs, the manifest, and (when the building has a hand-made room) the interior's model, atlas
// and sidecar. A model reaches a built player by being referenced here: nothing is loaded by path. The asset is
// Resources/SaeculaBuildings/Library.asset in the art package (com.saecula.buildings), rewritten by its Tools~/make_library.py.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Saecula.Core.Buildings
{
    public sealed class BuildingLibrary : ScriptableObject
    {
        [Serializable]
        public sealed class Item
        {
            public string id;                   // the model's file name without extension (RomanTavern)
            public GameObject model;
            public Texture2D atlas;
            public Texture2D ao;                // may be null
            public TextAsset manifest;          // may be null (a model older than the manifests: bounds are measured from the mesh)
            public string interiorId;           // "" when the building has no hand-made room
            public GameObject interior;
            public Texture2D interiorAtlas;
            public TextAsset sidecar;
        }

        public List<Item> items = new List<Item>();

        static BuildingLibrary loaded;
        static Dictionary<string, Item> byId;

        public static BuildingLibrary Load()
        {
            if (loaded == null)
            {
                loaded = Resources.Load<BuildingLibrary>("SaeculaBuildings/Library");
                byId = null;
                if (loaded == null) Debug.LogError("SAECULA BUILDINGS: Resources/SaeculaBuildings/Library not found (is the package com.saecula.buildings in Packages?)");
            }
            return loaded;
        }

        public static Item Find(string id)
        {
            var lib = Load();
            if (lib == null || string.IsNullOrEmpty(id)) return null;
            if (byId == null)
            {
                byId = new Dictionary<string, Item>(StringComparer.Ordinal);
                foreach (var it in lib.items) if (it != null && !string.IsNullOrEmpty(it.id)) byId[it.id] = it;
            }
            return byId.TryGetValue(id, out var item) ? item : null;
        }

        static readonly Dictionary<string, BuildingManifest> manifests = new Dictionary<string, BuildingManifest>();
        static readonly Dictionary<string, InteriorSidecar> sidecars = new Dictionary<string, InteriorSidecar>();

        /// <summary>The model's manifest, parsed once; null when it has none or it does not parse (logged once).</summary>
        public static BuildingManifest ManifestOf(string id)
        {
            if (manifests.TryGetValue(id, out var m)) return m;
            var item = Find(id);
            if (item != null && item.manifest != null)
            {
                try { m = BuildingManifest.Parse(item.manifest.text); }
                catch (Exception e) { Debug.LogWarning($"SAECULA BUILDINGS: {id}: the manifest does not parse ({e.Message})"); }
            }
            return manifests[id] = m;
        }

        public static InteriorSidecar SidecarOf(string id)
        {
            if (sidecars.TryGetValue(id, out var s)) return s;
            var item = Find(id);
            if (item != null && item.sidecar != null)
            {
                try { s = InteriorSidecar.Parse(item.sidecar.text); }
                catch (Exception e) { Debug.LogWarning($"SAECULA BUILDINGS: {id}: the interior's sidecar does not parse ({e.Message})"); }
            }
            return sidecars[id] = s;
        }
    }
}
