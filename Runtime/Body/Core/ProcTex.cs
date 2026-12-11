using System.Collections.Generic;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Core
{
    // Generates tiling surface textures in code: masonry, plaster, planks, roof tiles, thatch,
    // timber framing and bark. They are light greys so the surface's tint decides the final colour.
    public static class ProcTex
    {
        const int Size = 256;
        static readonly Dictionary<TexKind, Texture2D> cache = new Dictionary<TexKind, Texture2D>();

        // Real (CC0 ambientCG) textures for the surfaces that have one; the rest stay procedural.
        static readonly Dictionary<TexKind, string> real = new Dictionary<TexKind, string>
        {
            { TexKind.Plaster, "Plaster001" }, { TexKind.Tiles, "RoofingTiles014A" }, { TexKind.Slate, "RoofingTiles003" },
            { TexKind.Stone, "Bricks075A" }, { TexKind.Sandstone, "Bricks084" }, { TexKind.Ashlar, "Bricks066" },
            { TexKind.Planks, "Planks037A" }, { TexKind.Thatch, "ThatchedRoof001A" }, { TexKind.Brick, "Bricks101" }, { TexKind.Paving, "Tiles143" },
        };
        // Poly Haven scans (CC0), tried before the ambientCG set: the id, the real-world metres one repeat covers, and the repeat the buildings'
        // Surfaces were tuned to with the old texture, so a Surface keeps its place in the scale (a shingle roof finer than a trim board)
        // while the typical one lands on the real size. A kind whose files are missing falls back to ambientCG, then to the procedural look.
        struct Photo { public string id; public float repeat, nominal; public Photo(string id, float repeat, float nominal) { this.id = id; this.repeat = repeat; this.nominal = nominal; } }
        static readonly Dictionary<TexKind, Photo> photo = new Dictionary<TexKind, Photo>
        {
            { TexKind.Thatch, new Photo("reed_roof_04", 2.5f, 2.2f) },           { TexKind.Tiles, new Photo("roof_09", 4f, 1.6f) },
            { TexKind.Plaster, new Photo("white_stucco", 2f, 3f) },              { TexKind.Sandstone, new Photo("sandstone_blocks_08", 3f, 2.4f) },
            { TexKind.Ashlar, new Photo("japanese_stone_wall", 1.9f, 1.6f) },       { TexKind.Stone, new Photo("rustic_stone_wall_02", 1.5f, 1.4f) },
            { TexKind.Planks, new Photo("weathered_planks", 2f, 1.3f) },         { TexKind.Bark, new Photo("bark_brown_02", 1f, 1.5f) },
            { TexKind.Rock, new Photo("lichen_rock", 2f, 2.4f) },                { TexKind.Daub, new Photo("clay_plaster", 2f, 2.3f) },
            { TexKind.Timber, new Photo("rough_wood", 0.5f, 1.6f) },             { TexKind.Signinum, new Photo("old_mosaic_floor", 2f, 2f) },
            { TexKind.Hessian, new Photo("hessian_230", 0.27f, 0.27f) },         { TexKind.Polygonal, new Photo("stone_block_wall", 2.1f, 1.7f) },
            // Timber-framed walls are limewashed daub (the procedural frame looked Tudor); the ground of fields and earth floors is soil.
            { TexKind.Timberframe, new Photo("white_stucco", 2f, 2.4f) },        { TexKind.Soil, new Photo("forest_ground_04", 3.15f, 1.8f) },
        };
        static readonly HashSet<TexKind> photoKinds = new HashSet<TexKind>();
        static readonly HashSet<TexKind> megaKinds = new HashSet<TexKind>();          // (the kinds a Megascans scan stands in for)
        public static void ForgetReal() { realCache.Clear(); photoKinds.Clear(); megaKinds.Clear(); }          // (tests: after the switch is turned)
        // ANCIENT_NO_PHOTOS=1 skips the scans (the ambientCG and procedural look), to photograph a before and after from the same camera.
        static readonly bool usePhotos = Switches.Raw("ANCIENT_NO_PHOTOS") == null;
        // A scan's albedo is not the old texture's: the factor that brings its average brightness to the one the buildings were tuned with
        // (measured from the files: ratio of the old texture's mean linear luminance to the scan's), or to a mid tone where there was none.
        static readonly Dictionary<TexKind, float> brighten = new Dictionary<TexKind, float>
        {
            { TexKind.Thatch, 0.8f }, { TexKind.Sandstone, 1.2f }, { TexKind.Stone, 1.2f }, { TexKind.Ashlar, 1.2f }, { TexKind.Bark, 1.5f },
            { TexKind.Rock, 3f }, { TexKind.Daub, 2.2f }, { TexKind.Timber, 1.3f }, { TexKind.Polygonal, 4f },
        };
        // How far the surface's tint is eased toward white, so the real texture's own colours show through.
        static readonly Dictionary<TexKind, float> tintEase = new Dictionary<TexKind, float>
        {
            { TexKind.Plaster, 0.25f }, { TexKind.Tiles, 0.4f }, { TexKind.Slate, 0.45f }, { TexKind.Stone, 0.5f }, { TexKind.Sandstone, 0.5f },
            { TexKind.Ashlar, 0.45f }, { TexKind.Planks, 0.7f }, { TexKind.Thatch, 0.65f }, { TexKind.Brick, 0.6f }, { TexKind.Paving, 0.4f },
            { TexKind.Bark, 0.6f }, { TexKind.Rock, 0.5f }, { TexKind.Daub, 0.4f }, { TexKind.Timber, 0.6f }, { TexKind.Signinum, 0.5f },
            { TexKind.Hessian, 0.5f }, { TexKind.Polygonal, 0.45f }, { TexKind.Timberframe, 0.2f }, { TexKind.Soil, 0.35f },
        };
        static readonly Dictionary<TexKind, Texture2D[]> realCache = new Dictionary<TexKind, Texture2D[]>();

        static Texture2D[] Load(string path)
        {
            using var watch = CoreWatch.Watch("load textures " + path, 30);
            var color = Resources.Load<Texture2D>(path + "_Color");
            return color == null ? null : new[] { color, Resources.Load<Texture2D>(path + "_Normal"), Resources.Load<Texture2D>(path + "_Rough") };
        }

        // [color, normal, roughness] for a kind, or null when it is procedural (or the files are missing).
        public static Texture2D[] Real(TexKind kind)
        {
            if (realCache.TryGetValue(kind, out var set)) return set;
            Texture2D[] found = null;
            if (usePhotos && MegascansWire.TryGet(kind, out var mg)) { found = Load(MegascansWire.Folder + mg.id); if (found != null) megaKinds.Add(kind); }          // (Quixel scans from Fab, Core/MegascansWire.cs: ANCIENT_MEGASCANS)
            if (found == null && usePhotos && photo.TryGetValue(kind, out var ph)) { found = Load("PolyHaven/" + ph.id); if (found != null) photoKinds.Add(kind); }
            if (found == null && real.TryGetValue(kind, out var id)) found = Load("AmbientCG/" + id);
            realCache[kind] = found;
            return found;
        }

        // Metres per repeat for a Surface of this kind: its own tile, moved to the scan's real scale when a scan is in use.
        public static float Tile(TexKind kind, float tile)
        {
            Real(kind);
            if (megaKinds.Contains(kind) && MegascansWire.TryGet(kind, out var mg)) return tile * mg.repeat / mg.nominal;
            return photoKinds.Contains(kind) ? tile * photo[kind].repeat / photo[kind].nominal : tile;
        }

        public static Color EaseTint(TexKind kind, Color tint)
        {
            var c = tintEase.TryGetValue(kind, out var e) ? Color.Lerp(tint, Color.white, e) : tint;
            if (photoKinds.Contains(kind) && brighten.TryGetValue(kind, out var b)) c = new Color(c.r * b, c.g * b, c.b * b, c.a);
            return c;
        }

        public static Texture2D Get(TexKind kind)
        {
            var r = Real(kind);
            if (r != null) return r[0];
            if (cache.TryGetValue(kind, out var t) && t != null) return t;
            t = Make(kind);
            cache[kind] = t;
            return t;
        }

        static Texture2D Make(TexKind kind)
        {
            var px = new Color[Size * Size];
            var rng = new System.Random((int)kind * 7919 + 13);
            switch (kind)
            {
                case TexKind.Stone: case TexKind.Ashlar: case TexKind.Brick: case TexKind.Paving: case TexKind.Signinum: case TexKind.Polygonal: Masonry(px, rng, 8, 0.78f, 0.1f); break;
                case TexKind.Sandstone: Masonry(px, rng, 5, 0.86f, 0.06f); break;
                case TexKind.Plaster: case TexKind.Daub: case TexKind.Hessian: case TexKind.Soil: Plaster(px, rng); break;
                case TexKind.Birch: Birch(px, rng); break;
                case TexKind.Planks: Planks(px, rng); break;
                case TexKind.Tiles: case TexKind.Slate: Tiles(px, rng); break;
                case TexKind.Thatch: Thatch(px, rng); break;
                case TexKind.Timberframe: Timberframe(px, rng); break;
                case TexKind.Bark: case TexKind.Timber: Bark(px, rng); break;
                case TexKind.Mail: Mail(px); break;
                case TexKind.Foliage: Foliage(px); break;
                case TexKind.Rock: Rock(px); break;
                default: for (int i = 0; i < px.Length; i++) px[i] = Color.white; break;
            }
            var tex = new Texture2D(Size, Size, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            tex.SetPixels(px);
            tex.Apply(true);
            return tex;
        }

        // ------------------------------------------------------------ helpers

        // Noise that wraps seamlessly so tiles don't show seams.
        static float Noise(float x, float y, float freq, float seed)
        {
            float p = Size * freq;
            float fx = x * freq + seed, fy = y * freq + seed * 1.7f;
            float a = Mathf.PerlinNoise(fx, fy);
            float b = Mathf.PerlinNoise(fx - p, fy);
            float c = Mathf.PerlinNoise(fx, fy - p);
            float d = Mathf.PerlinNoise(fx - p, fy - p);
            float u = x / Size, v = y / Size;
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        static void Fill(Color[] px, System.Func<int, int, Color> f)
        {
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++) px[y * Size + x] = f(x, y);
        }

        static Color Grey(float v) => new Color(v, v, v, 1f);

        // ------------------------------------------------------------ kinds

        // Masses of leaves: clumps of light and shade with dark gaps between them, so a canopy reads as foliage and not paint.
        static void Foliage(Color[] px)
        {
            Fill(px, (x, y) =>
            {
                float clump = Noise(x, y, 0.045f, 4f);
                float leaves = Noise(x, y, 0.22f, 8f) * 0.6f + Noise(x, y, 0.55f, 15f) * 0.4f;
                float tone = 0.45f + 0.55f * (clump * 0.45f + leaves * 0.55f);
                float gap = Mathf.Clamp01((0.34f - Noise(x, y, 0.09f, 23f)) * 5f);     // dark pockets between clumps
                return Grey(Mathf.Clamp01(tone * (1f - gap * 0.45f)));
            });
        }

        // Natural, rough stone: veined, cracked and weathered, nothing like cut masonry.
        // Birch bark: chalk white with grey shading, short dark lenticels across the trunk and black patches where it has cracked.
        static void Birch(Color[] px, System.Random rng)
        {
            Fill(px, (x, y) => Grey(0.86f + 0.1f * Noise(x, y, 0.04f, 3f) - 0.06f * Noise(x, y, 0.15f, 9f)));
            for (int i = 0; i < 90; i++)
            {
                int cx = rng.Next(Size), cy = rng.Next(Size), len = 6 + rng.Next(18), th = 1 + rng.Next(2);
                float dark = 0.12f + (float)rng.NextDouble() * 0.25f;
                for (int dx = 0; dx < len; dx++)
                    for (int dy = 0; dy < th; dy++)
                        px[((cy + dy) % Size) * Size + (cx + dx) % Size] = Grey(dark + 0.1f * dx / len);
            }
            for (int i = 0; i < 7; i++)
            {
                int cx = rng.Next(Size), cy = rng.Next(Size), r = 4 + rng.Next(9);
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r * 2; dx <= r * 2; dx++)
                        if (dx * dx / 4 + dy * dy <= r * r && Noise(cx + dx, cy + dy, 0.3f, 5f) > 0.4f)
                            px[((cy + dy + Size) % Size) * Size + (cx + dx + Size) % Size] = Grey(0.08f);
            }
        }

        static void Rock(Color[] px)
        {
            Fill(px, (x, y) =>
            {
                float tone = 0.72f + 0.2f * (Noise(x, y, 0.03f, 6f) - 0.5f) * 2f;
                tone *= 0.88f + 0.24f * Noise(x, y, 0.18f, 11f);
                float vein = Mathf.Abs(Noise(x, y, 0.04f, 31f) - 0.5f);
                if (vein < 0.018f) tone *= 0.6f;                                        // cracks
                float lichen = Mathf.Clamp01((Noise(x, y, 0.05f, 41f) - 0.66f) * 5f);
                return new Color(tone * (1f - lichen * 0.12f), tone * (1f + lichen * 0.05f), tone * (1f - lichen * 0.2f), 1f);
            });
        }

        // Courses of dressed blocks with staggered joints and dark mortar.
        static void Masonry(Color[] px, System.Random rng, int rows, float baseTone, float variation)
        {
            int rowH = Size / rows;
            var blockTone = new float[rows, 8];
            var blockStart = new int[rows];
            for (int r = 0; r < rows; r++)
            {
                blockStart[r] = rng.Next(0, 64);
                for (int b = 0; b < 8; b++) blockTone[r, b] = 1f + ((float)rng.NextDouble() - 0.5f) * 2f * variation;
            }
            int blockW = Size / (rows >= 8 ? 4 : 3);
            Fill(px, (x, y) =>
            {
                int r = y / rowH, ry = y % rowH;
                int bx = (x + blockStart[r % rows]) % Size;
                int b = bx / blockW, bxx = bx % blockW;
                float tone = baseTone * blockTone[r % rows, b % 8];
                tone *= 0.9f + 0.2f * Noise(x, y, 0.08f, 3f);                 // weathering
                tone *= 0.93f + 0.14f * Noise(x, y, 0.35f, 9f);                // grain
                bool mortar = ry < 2 || bxx < 2;
                if (mortar) tone *= 0.55f;
                else if (ry < 4 || bxx < 4 || ry > rowH - 3) tone *= 0.9f;      // bevelled block edges
                return Grey(tone);
            });
        }

        static void Plaster(Color[] px, System.Random rng)
        {
            Fill(px, (x, y) =>
            {
                float tone = 0.9f + 0.08f * (Noise(x, y, 0.05f, 1f) - 0.5f) * 2f;
                tone *= 0.95f + 0.1f * Noise(x, y, 0.5f, 5f);
                float stain = Mathf.Clamp01((Noise(x, y, 0.025f, 17f) - 0.62f) * 4f);
                return Grey(tone * (1f - stain * 0.18f));
            });
        }

        // Horizontal boards with grain and dark seams.
        static void Planks(Color[] px, System.Random rng)
        {
            const int boards = 8;
            int h = Size / boards;
            var tone = new float[boards];
            for (int i = 0; i < boards; i++) tone[i] = 0.8f + (float)rng.NextDouble() * 0.2f;
            Fill(px, (x, y) =>
            {
                int b = y / h, by = y % h;
                float t = tone[b];
                t *= 0.88f + 0.24f * Noise(x * 0.12f, y * 1.4f, 0.12f, b * 3f);   // long grain
                t *= 0.95f + 0.1f * Noise(x, y, 0.6f, 2f);
                if (by < 2) t *= 0.45f;                                            // seam
                if (x % 128 < 2 && b % 2 == 0 || (x + 64) % 128 < 2 && b % 2 == 1) t *= 0.55f; // butt joints
                return Grey(t);
            });
        }

        // Overlapping rows of curved clay or slate tiles.
        static void Tiles(Color[] px, System.Random rng)
        {
            const int rows = 8, perRow = 8;
            int h = Size / rows, w = Size / perRow;
            var tone = new float[rows, perRow];
            for (int r = 0; r < rows; r++) for (int c = 0; c < perRow; c++) tone[r, c] = 0.82f + (float)rng.NextDouble() * 0.18f;
            Fill(px, (x, y) =>
            {
                int r = y / h, ry = y % h;
                int off = (r % 2) * (w / 2);
                int cx = (x + off) % Size;
                int c = cx / w, cxx = cx % w;
                float t = tone[r, c];
                float lengthShade = 0.7f + 0.3f * (ry / (float)h);                     // each tile darkens toward its lower lip
                float curve = 0.85f + 0.15f * Mathf.Sin(cxx / (float)w * Mathf.PI);    // ridge across the tile
                t *= lengthShade * curve;
                if (ry < 2) t *= 0.5f;                                                 // shadow under the row above
                if (cxx < 2) t *= 0.6f;
                t *= 0.93f + 0.14f * Noise(x, y, 0.4f, 4f);
                return Grey(t);
            });
        }

        // Dense straw: streaks with horizontal binding courses.
        static void Thatch(Color[] px, System.Random rng)
        {
            Fill(px, (x, y) =>
            {
                float streak = Noise(x * 1.8f, y * 0.12f, 0.5f, 8f);
                float t = 0.55f + 0.45f * streak;
                t *= 0.8f + 0.2f * Noise(x, y, 0.3f, 4f);
                if (y % 64 < 3) t *= 0.62f;                                            // binding course
                return Grey(t);
            });
        }

        // Plaster panels between dark timber posts, rails and braces.
        static void Timberframe(Color[] px, System.Random rng)
        {
            Fill(px, (x, y) =>
            {
                float panel = 0.9f * (0.95f + 0.1f * Noise(x, y, 0.4f, 6f)) * (0.93f + 0.1f * Noise(x, y, 0.04f, 2f));
                bool post = x % 128 < 12;
                bool rail = y % 128 < 12;
                int dx = (x % 128), dy = (y % 128);
                bool brace = Mathf.Abs(dx - dy) < 7 && dx > 12 && dy > 12;
                if (post || rail || brace)
                {
                    float wood = 0.32f * (0.8f + 0.4f * Noise(x * 0.15f, y * 1.2f, 0.15f, 7f));
                    return Grey(wood);
                }
                return Grey(panel);
            });
        }

        // Interlocking rings, as on a mail shirt.
        static void Mail(Color[] px)
        {
            const int cell = 8;
            Fill(px, (x, y) =>
            {
                // Rows of rings, every other row shifted half a ring.
                int row = y / cell;
                int xx = (x + (row % 2) * (cell / 2)) % cell, yy = y % cell;
                float dx = xx - cell * 0.5f + 0.5f, dy = yy - cell * 0.5f + 0.5f;
                float ring = Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - cell * 0.38f);
                float t = ring < 0.9f ? 0.95f : 0.35f;
                t *= 0.85f + 0.15f * Noise(x, y, 0.4f, 3f);
                return Grey(t);
            });
        }

        static void Bark(Color[] px, System.Random rng)
        {
            Fill(px, (x, y) =>
            {
                float t = 0.4f + 0.6f * Noise(x * 2.5f, y * 0.1f, 0.35f, 5f);
                t *= 0.9f + 0.1f * Noise(x, y, 0.5f, 11f);
                if (x % 40 < 2) t *= 0.5f;
                return Grey(t);
            });
        }
    }
}
