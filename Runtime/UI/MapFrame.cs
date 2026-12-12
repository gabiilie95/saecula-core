using UnityEngine;
using UnityEngine.UIElements;

namespace Ancient.Rts
{
    // The map's frame for either game (Saecula Core 0.27.0): the framed panel, the box the map fills, the picture and the N, built the way Ancient Empires' minimap built them (Rts/Uitk/MinimapView, moved here
    // with the same styles), so its minimap and MapPanel (Subura's small and big map) are one look by construction. The caller puts its own layers (a fog, the marks) into the box between Picture and North.
    // Names: <prefix>frame, <prefix>box, <prefix>image, <prefix>north.
    public static class MapFrame
    {
        public const float Pad = 5f;

        // The frame (absolute, padded) with its box (grows, takes the pointer) and the picture (fills the box, ignores the pointer). Add the frame to a root yourself.
        public static VisualElement Build(string prefix, out VisualElement box, out Image picture)
        {
            var frame = El.Panel(prefix + "frame"); frame.style.position = Position.Absolute; frame.style.paddingLeft = frame.style.paddingRight = frame.style.paddingTop = frame.style.paddingBottom = Pad;
            box = El.Box(prefix + "box"); box.style.flexGrow = 1; box.pickingMode = PickingMode.Position;
            frame.Add(box);
            picture = new Image { name = prefix + "image", scaleMode = ScaleMode.StretchToFill, pickingMode = PickingMode.Ignore }; El.Fill(picture); box.Add(picture);
            return frame;
        }

        // The N at the top of the box (add it after the layers, so it stands over them).
        public static Label North(VisualElement box, string prefix)
        {
            var north = El.Text(prefix + "north", "N", "ae-label"); north.style.position = Position.Absolute; north.style.left = 0; north.style.right = 0; north.style.top = 1; north.style.fontSize = 11; north.style.unityTextAlign = TextAnchor.UpperCenter; north.style.unityFontStyleAndWeight = FontStyle.Bold;
            box.Add(north);
            return north;
        }
    }
}
