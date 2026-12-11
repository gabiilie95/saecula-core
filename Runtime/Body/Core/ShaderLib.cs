using System.Collections.Generic;
using UnityEngine;

namespace Ancient.Core
{
    // Finds a shader by its name: Shader.Find first (the engine's own and the ones a player includes), then the copy in Resources (the "Ancient/..." ones are shipped as Resources/Ancient/<Name>, which a
    // player always includes), then the optional fallback name. A hit is cached for the run; a miss is reported once (AssetLookup.Missing) and returns null, as the direct calls did.
    public static class ShaderLib
    {
        static readonly Dictionary<string, Shader> cache = new Dictionary<string, Shader>();

        public static Shader Find(string name, string fallback = null)
        {
            if (!AssetLookup.On) return Direct(name) ?? (fallback != null ? Direct(fallback) : null);
            string key = fallback == null ? name : name + "|" + fallback;          // (the fallback is part of the key: a hit through it must not answer a later ask for the name alone)
            if (cache.TryGetValue(key, out var hit) && hit != null) return hit;
            var sh = Direct(name);
            if (sh == null && fallback != null) sh = Direct(fallback);
            if (sh != null) cache[key] = sh;
            else AssetLookup.Missing("shader", name + (fallback != null ? " (or " + fallback + ")" : ""), "materials made from it draw pink (or fall back to the ghost's); the shader must be in a Resources folder or the Always Included list");
            return sh;
        }

        static Shader Direct(string name)
        {
            var sh = Shader.Find(name);
            if (sh == null && name.StartsWith("Ancient/")) sh = Resources.Load<Shader>(name);
            return sh;
        }
    }
}
