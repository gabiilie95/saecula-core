using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // Indoor workers stand on the room's floor, not on the land under it (Gabriel's picture of 2026-12-08: a hand at a table in a Roman house, his shins in the floor, his tunic short and its hem
    // a loose ring round his knees; docs/plans/indoor-tunic-floor.md). A hand who works inside a building's room (Rts/WorkInside.cs) is drawn at the room's floor, which may stand over the land
    // (RtsUnit.StepInside: "the room's floor may stand over the ground"). His work pose grounds its feet (HumanoidBody.GroundFeet) on the LAND's height, so where the floor stands over the land the
    // hips were pulled down by the whole difference and the feet pushed through the floor: in a house on a podium or on a slope the man sank 30 to 40 cm. The cloth simulation (Rts/ClothSway.cs)
    // also took its rest from the pose the body had when it first came near, so a man first seen sunk kept the cloth nodes of a sunk body.
    // With ANCIENT_INDOOR_FLOOR (on in play) the hand's body knows the floor he stands on while he is indoors (HumanoidBody.standingOn, as the founder's on a wall-walk) and the work pose grounds the
    // feet on it; a foot is never pushed more than MaxFootDrop under where it stands. Off: the land's height, as before. The rules are pure (tools/purelogic, area `indoorfloor`).
    public static class IndoorFloor
    {
        public static bool On = Switches.Bool("ANCIENT_INDOOR_FLOOR", true, false);
        public const float MaxFootDrop = 0.25f;          // metres (body scale 1): the most the work pose takes a foot down to the ground under it (a step down a slope; a room's floor never)

        // The floor a foot is grounded on: the land, or the floor the body stands on where that is higher (NaN: the land).
        public static float Floor(float land, float standingOn) => float.IsNaN(standingOn) ? land : Mathf.Max(land, standingOn);

        // How far the work pose moves a foot up (positive) or down to the ground under it, at the pose's weight w, the body at rootY: the floor's height over the root, never further down than MaxFootDrop.
        public static float FootShift(float floor, float rootY, float w, float scaleY)
        {
            float d = (floor - rootY) * w;
            float least = -MaxFootDrop * scaleY * Mathf.Clamp01(w);
            return d < least ? least : d;
        }
    }
}
