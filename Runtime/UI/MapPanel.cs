using System;
using Saecula.Core.Map;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ancient.Rts
{
    // A map on the screen for either game (Saecula Core 0.26.0; Gabriel 12-12 "including UI such as inventory, compass, map"): the shared map's picture (MapRaster, painted once per region), the marks
    // over it (the game's, through `Marks`, painted with MapPen on Painter2D), the walker's wedge and the N, in the same framed look as Ancient Empires' minimap (Rts/Uitk/MinimapView: frame, box, image,
    // marks, north). Small: a square of `Span` metres around the walker in the screen's upper right. Big (M on foot): the whole region over a dark scrim, with a title. It only shows: no clicks.
    // Names: <prefix>root, <prefix>frame, <prefix>box, <prefix>image, <prefix>marks, <prefix>north (prefix "minimap." or "bigmap."), bigmap.scrim, bigmap.title.
    public sealed class MapPanel
    {
        const float Pad = 5f;
        public readonly bool Big;
        public float Size = 210f;                  // the small map's side, pixels
        public float Top = 64f, Right = 14f;       // where the small map stands (under a compass bar)
        public float Span = 160f;                  // metres across the small map
        public string Title = "Map   (M or Esc closes it)";
        public Action<Painter2D, Func<Vector3, Vector2>, Rect> Marks;          // the game's marks: the painter, world -> panel, the panel's rect
        public static Color Me = new Color(1f, 0.92f, 0.55f), MeEdge = new Color(0.15f, 0.1f, 0.05f);

        VisualElement root, frame, box, scrim;
        Image image; MarksEl marks; Label north, title;
        bool built; int gen = -1;
        MapPicture pic; Texture2D tex;
        MapWindow win; Vector3 me; float meYaw;
        public bool IsShown => built && root.parent != null && root.style.display != DisplayStyle.None;
        public MapWindow Window => win;
        public static int Shown;                   // (the tests read it)

        public MapPanel(bool big) { Big = big; }

        // A picture as a texture (RGBA32, rows from the south up, smooth, clamped).
        public static Texture2D ToTexture(MapPicture p)
        {
            var t = new Texture2D(p.Width, p.Height, TextureFormat.RGBA32, false) { name = "SaeculaMap", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            t.LoadRawTextureData(p.Rgba); t.Apply(false, false);
            return t;
        }

        // Shows the picture (`texture` its ToTexture, made once by the game) with the walker at `at` facing `yaw` (degrees, Unity's). Call every frame it is wanted; Hide when not.
        public void Tick(MapPicture picture, Texture2D texture, Vector3 at, float yaw)
        {
            if (picture == null || texture == null) { Hide(); return; }
            if (!built || gen != UitkHost.Generation || root.parent == null) Build();
            if (!IsShown) Shown++;
            root.style.display = DisplayStyle.Flex; if (scrim != null) scrim.style.display = DisplayStyle.Flex;
            pic = picture; tex = texture; me = at; meYaw = yaw;
            if (image.image != tex) image.image = tex;
            win = Big ? MapWindow.Whole(pic) : MapWindow.Around(pic, at.x, at.z, Span);
            win.Uv(pic, out double u, out double v, out double uw, out double vh);
            image.uv = new Rect((float)u, (float)v, (float)uw, (float)vh);
            if (Big)
            {
                var host = UitkHost.Instance;
                float sw = host != null && host.Root.layout.width > 10 ? host.Root.layout.width : Screen.width, sh = host != null && host.Root.layout.height > 10 ? host.Root.layout.height : Screen.height;
                float aspect = (float)(win.W / Math.Max(1e-6, win.D));
                float h = sh * 0.8f - 40f, w = h * aspect;
                if (w > sw * 0.9f) { w = sw * 0.9f; h = w / aspect; }
                frame.style.width = w + 2 * Pad; frame.style.height = h + 2 * Pad;
                frame.style.left = (sw - w) / 2 - Pad; frame.style.top = (sh - h) / 2 + 10f - Pad;
                title.style.top = (sh - h) / 2 - 26f;
            }
            else
            {
                frame.style.width = Size + 2 * Pad; frame.style.height = Size + 2 * Pad;
                frame.style.right = Right; frame.style.top = Top;
            }
            marks.MarkDirtyRepaint();
        }

        public void Hide()
        {
            if (!built) return;
            root.style.display = DisplayStyle.None;
            if (scrim != null) scrim.style.display = DisplayStyle.None;
        }

        void Build()
        {
            var host = UitkHost.Instance ?? UitkHost.Ensure(UitkTheme.Faction);
            gen = UitkHost.Generation;
            string p = Big ? "bigmap." : "minimap.";
            root = El.Box(p + "root"); root.style.position = Position.Absolute; El.Fill(root); root.pickingMode = PickingMode.Ignore;
            scrim = null;
            if (Big)
            {
                scrim = El.Box("bigmap.scrim"); El.Fill(scrim); scrim.style.backgroundColor = new Color(0, 0, 0, 0.7f); scrim.pickingMode = PickingMode.Ignore;
                root.Add(scrim);
                title = El.Text("bigmap.title", Title, "ae-title"); title.style.position = Position.Absolute; title.style.left = 0; title.style.right = 0; title.style.unityTextAlign = TextAnchor.MiddleCenter;
                root.Add(title);
            }
            frame = El.Panel(p + "frame"); frame.style.position = Position.Absolute; frame.pickingMode = PickingMode.Ignore;
            frame.style.paddingLeft = frame.style.paddingRight = frame.style.paddingTop = frame.style.paddingBottom = Pad;
            root.Add(frame);
            box = El.Box(p + "box"); box.style.flexGrow = 1; box.pickingMode = PickingMode.Ignore; box.style.overflow = Overflow.Hidden;
            frame.Add(box);
            image = new Image { name = p + "image", scaleMode = ScaleMode.StretchToFill, pickingMode = PickingMode.Ignore }; El.Fill(image); box.Add(image);
            marks = new MarksEl(this) { name = p + "marks", pickingMode = PickingMode.Ignore }; El.Fill(marks); box.Add(marks);
            north = El.Text(p + "north", "N", "ae-label"); north.style.position = Position.Absolute; north.style.left = 0; north.style.right = 0; north.style.top = 1; north.style.fontSize = 11;
            north.style.unityTextAlign = TextAnchor.UpperCenter; north.style.unityFontStyleAndWeight = FontStyle.Bold; north.pickingMode = PickingMode.Ignore;
            box.Add(north);
            host.Chrome.Add(root);
            built = true;
        }

        // world -> the marks element's own units
        Vector2 ToPanel(Vector3 w, Rect r) { win.ToPanel(w.x, w.z, r.width, r.height, out double x, out double y); return new Vector2((float)x, (float)y); }

        void Paint(Painter2D p, Rect r)
        {
            if (pic == null) return;
            Marks?.Invoke(p, w => ToPanel(w, r), r);
            // the walker's wedge: a point the way he faces, two back corners
            var c = ToPanel(me, r);
            float a = meYaw * Mathf.Deg2Rad, s = Big ? 9f : 7f;
            var f = new Vector2(Mathf.Sin(a), -Mathf.Cos(a)); var side = new Vector2(-f.y, f.x);
            MapPen.Poly(p, c + f * (s * 1.25f), c - f * (s * 0.7f) + side * (s * 0.75f), c - f * (s * 0.7f) - side * (s * 0.75f), MeEdge);
            MapPen.Poly(p, c + f * s, c - f * (s * 0.5f) + side * (s * 0.55f), c - f * (s * 0.5f) - side * (s * 0.55f), Me);
        }

        sealed class MarksEl : VisualElement
        {
            readonly MapPanel owner;
            public MarksEl(MapPanel o) { owner = o; generateVisualContent += Generate; }
            void Generate(MeshGenerationContext mgc) { if (contentRect.width > 1f) owner.Paint(mgc.painter2D, contentRect); }
        }
    }
}
