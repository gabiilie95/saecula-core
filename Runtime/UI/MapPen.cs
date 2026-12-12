using UnityEngine;
using UnityEngine.UIElements;

namespace Ancient.Rts
{
    // Shapes for the minimap's marks on Painter2D (the vector painter of a UI Toolkit element), in the element's own units: discs, rings, lines, polygons and a soft glow. The marks of the IMGUI map were
    // textures tinted by GUI.color; here they are drawn as shapes, so they stay sharp at any scale and need no texture.
    public static class MapPen
    {
        public static void Disc(Painter2D p, Vector2 c, float r, Color col)
        {
            if (col.a <= 0.004f || r <= 0f) return;
            p.fillColor = col; p.BeginPath(); p.Arc(c, r, Angle.Degrees(0f), Angle.Degrees(360f)); p.ClosePath(); p.Fill();
        }

        public static void Ring(Painter2D p, Vector2 c, float r, float width, Color col)
        {
            if (col.a <= 0.004f || r <= 0f) return;
            p.strokeColor = col; p.lineWidth = width; p.BeginPath(); p.Arc(c, r, Angle.Degrees(0f), Angle.Degrees(360f)); p.Stroke();
        }

        public static void Line(Painter2D p, Vector2 a, Vector2 b, float width, Color col)
        {
            if (col.a <= 0.004f || (b - a).sqrMagnitude < 1e-4f) return;
            p.strokeColor = col; p.lineWidth = width; p.lineCap = LineCap.Round; p.BeginPath(); p.MoveTo(a); p.LineTo(b); p.Stroke();
        }

        public static void Poly(Painter2D p, Vector2 a, Vector2 b, Vector2 c, Color col)
        {
            if (col.a <= 0.004f) return;
            p.fillColor = col; p.BeginPath(); p.MoveTo(a); p.LineTo(b); p.LineTo(c); p.ClosePath(); p.Fill();
        }

        public static void Box(Painter2D p, Rect r, Color col)
        {
            if (col.a <= 0.004f) return;
            p.fillColor = col; p.BeginPath();
            p.MoveTo(new Vector2(r.xMin, r.yMin)); p.LineTo(new Vector2(r.xMax, r.yMin)); p.LineTo(new Vector2(r.xMax, r.yMax)); p.LineTo(new Vector2(r.xMin, r.yMax));
            p.ClosePath(); p.Fill();
        }

        // A soft disc: four discs, each fainter and wider, so the edge falls off.
        public static void Glow(Painter2D p, Vector2 c, float r, Color col)
        {
            for (int i = 0; i < 4; i++)
            {
                float k = 1f - i * 0.22f;
                Disc(p, c, r * k, new Color(col.r, col.g, col.b, col.a * (0.18f + 0.22f * i)));
            }
        }

        public static Color A(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }
}
