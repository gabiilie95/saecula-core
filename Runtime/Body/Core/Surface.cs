using UnityEngine;

namespace Ancient.Core
{
    public enum TexKind { None, Stone, Plaster, Planks, Tiles, Thatch, Sandstone, Timberframe, Bark, Mail, Foliage, Rock, Slate, Ashlar, Brick, Paving, Daub, Timber, Signinum, Hessian, Polygonal, Soil, Birch }

    // A surface: a tint plus an optional procedural texture and how many metres one repeat covers.
    public struct Surface
    {
        public Color tint;
        public TexKind kind;
        public float tile;

        public Surface(Color tint, TexKind kind = TexKind.None, float tile = 2f)
        {
            this.tint = tint; this.kind = kind; this.tile = tile;
        }

        public static implicit operator Surface(Color c) => new Surface(c);
        public static Surface operator *(Surface s, float f) => new Surface(new Color(s.tint.r * f, s.tint.g * f, s.tint.b * f, 1f), s.kind, s.tile);

        // A lighter or darker shade, rounded to eighths: parts that differ a little still share a handful of materials, so merged
        // meshes stay few (every distinct tint is a material of its own).
        public Surface Shade(float f) => this * (Mathf.Round(f * 8f) / 8f);
    }
}
