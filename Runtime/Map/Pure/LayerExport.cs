// Gives back the records a game imported into the map (each kept whole under "src"), for a cut: the game's own file, rebuilt.
// Ancient Empires' hub uses it: the cut of a hub region, exported, is capital_slice_republic.json again (pure area 'hubroundtrip'),
// so the hub can load from the shared map without a single changed number.
using System.Collections.Generic;

namespace Saecula.Core.Map
{
    public static class LayerExport
    {
        /// <summary>The region's own record (its "src") plus one list per layer: streets with a src under `roadsKey`, things with a src
        /// under the key `layerKeys` names for their layer. Things and streets without a src (the shared map's own) are left out.</summary>
        public static Dictionary<string, object> Export(RomeMap cut, MapRegion region, string roadsKey, IDictionary<string, string> layerKeys)
        {
            var o = new Dictionary<string, object>();
            if (region.Src != null) foreach (var kv in region.Src) o[kv.Key] = kv.Value;
            var roads = new List<object>();
            foreach (var s in cut.Streets) if (s.Src != null) roads.Add(s.Src);
            o[roadsKey] = roads;
            foreach (var kv in layerKeys)
            {
                var list = new List<object>();
                foreach (var t in cut.Things) if (t.Layer == kv.Key && t.Src != null) list.Add(t.Src);
                o[kv.Value] = list;
            }
            return o;
        }

        /// <summary>Ancient Empires' capital file layout.</summary>
        public static readonly IDictionary<string, string> CapitalLayers = new Dictionary<string, string>
        {
            { "piece", "pieces" }, { "post", "posts" }, { "spot", "placeholders" }, { "prop", "props" },
        };
    }
}
