using Ancient.Rts;
using UnityEngine;

namespace Saecula.Core.Controls
{
    // The world side of the traversal on foot (moved from Ancient Empires' CommanderController.Traversal and .AnimSwaps into Saecula Core 0.23.0, the same casts in the same order): is there a ledge or a
    // low wall ahead that a man could go over, what is it (TraversalRules: a vault, the short or the long climb), where does he end up; and, where the ordinary look finds nothing, a kerb a little too low to
    // climb (a step up) or an edge with ground well below it (a controlled drop). The game's world is asked through OnFootWorld's hooks. One probe per walking body.
    public sealed class LedgeProbe
    {
        public const float StepMin = 0.3f, DropMin = 1.2f, DropMaxDepth = 2.6f;          // (the step up from 0.3 m to the walked step; the drop from 1.2 m to 2.6 m below)

        public TravRefusal LastRefusal { get; private set; }
        public Vector3 Dir;                                       // the way over the ledge found last (flat, set with a kind)

        // Is there a ledge or a wall ahead (`dir`, flat; `forward` when it is too short) of a man standing at `b`? `landing` is where he ends up, `top` how far above his feet the top is.
        // `inHub`: water does not refuse (a town's hub has none of the map's). Costs six rays and a capsule test.
        public TravKind Probe(Vector3 b, Vector3 forward, Vector3 dir, bool inHub, out Vector3 landing, out float top)
        {
            landing = b; top = 0f; LastRefusal = TravRefusal.None;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = forward; dir.y = 0f; dir.Normalize();
            if (!Physics.SphereCast(b + Vector3.up * 0.6f, 0.2f, dir, out var face, TraversalRules.ReachAhead + 0.2f, OnFootWorld.ReachMask, QueryTriggerInteraction.Ignore)) return TravKind.None;
            if (OnFootWorld.Person(face.collider)) return TravKind.None;          // (a man in the way is not a wall)
            if (face.normal.y > TraversalRules.FaceMaxNormalY) { LastRefusal = TravRefusal.Steep; return TravKind.None; }          // (a slope, a stair, a ramp is walked)
            Vector3 inward = new Vector3(-face.normal.x, 0f, -face.normal.z);
            inward = inward.sqrMagnitude > 0.09f ? inward.normalized : dir;
            if (Vector3.Dot(inward, dir) < 0.5f) inward = dir;
            Vector3 f = face.point;

            float y0 = TopAt(f, inward, 0.07f, b.y, out float topNormalY);          // (just over the face: a fence is a hand thick)
            if (float.IsNaN(y0)) { LastRefusal = TravRefusal.TooHigh; return TravKind.None; }          // (nothing below the ray's start: the wall is taller than the reach)
            top = y0 - b.y;
            if (top > TraversalRules.ClimbMax) { LastRefusal = TravRefusal.TooHigh; return TravKind.None; }
            if (top < TraversalRules.StepMax) { LastRefusal = TravRefusal.TooLow; return TravKind.None; }
            if (topNormalY < TraversalRules.TopMinNormalY) { LastRefusal = TravRefusal.Steep; return TravKind.None; }
            Vector3 topPt = f + inward * 0.07f;
            if (!inHub && OnFootWorld.Water(topPt.x, topPt.z) > TraversalRules.WaterMax && !OnFootWorld.Deck(topPt.x, topPt.z)) { LastRefusal = TravRefusal.Water; return TravKind.None; }

            float yFar = TopAt(f, inward, TraversalRules.ThinDepth, b.y, out _);
            bool thin = !float.IsNaN(yFar) && yFar < b.y + 0.5f;
            var kind = TraversalRules.Classify(top, thin, out var why);
            if (kind == TravKind.None) { LastRefusal = why; return kind; }

            // where he ends: over a thin wall, on the ground beyond it; on a ledge, a little way onto the top
            float depth = kind == TravKind.Vault ? 1.5f : 0.7f;
            float yl = TopAt(f, inward, depth, b.y, out float ln);
            if (float.IsNaN(yl) || ln < TraversalRules.TopMinNormalY || (kind != TravKind.Vault && Mathf.Abs(yl - y0) > 0.3f))
            {
                depth = 0.45f; yl = TopAt(f, inward, depth, b.y, out ln);                        // (a narrow top: nearer the edge)
                if (float.IsNaN(yl) || ln < TraversalRules.TopMinNormalY || Mathf.Abs(yl - y0) > 0.3f) { LastRefusal = TravRefusal.NoRoom; return TravKind.None; }
            }
            landing = new Vector3(f.x + inward.x * depth, yl + 0.02f, f.z + inward.z * depth);
            if (!inHub && OnFootWorld.Water(landing.x, landing.z) > TraversalRules.WaterMax * 3f && !OnFootWorld.Deck(landing.x, landing.z)) { LastRefusal = TravRefusal.Water; return TravKind.None; }
            if (Physics.CheckCapsule(landing + Vector3.up * 0.5f, landing + Vector3.up * 1.7f, 0.3f, OnFootWorld.ReachMask, QueryTriggerInteraction.Ignore)) { LastRefusal = TravRefusal.NoRoom; return TravKind.None; }
            Dir = inward;
            return kind;
        }

        // The height of the first surface found going down past the face `depth` metres in (NaN when none within the reach), with its normal's y.
        public static float TopAt(Vector3 face, Vector3 inward, float depth, float baseY, out float normalY)
        {
            normalY = 0f;
            float topY = baseY + TraversalRules.ClimbMax + 1.0f;
            Vector3 o = new Vector3(face.x + inward.x * depth, topY, face.z + inward.z * depth);
            if (!Physics.Raycast(o, Vector3.down, out var h, topY - baseY + 0.4f, OnFootWorld.ReachMask, QueryTriggerInteraction.Ignore))
            {
                if (OnFootWorld.GroundHeight == null) return float.NaN;
                var p = o; return OnFootWorld.GroundHeight(p.x, p.z) > topY ? float.NaN : OnFootWorld.GroundHeight(p.x, p.z);
            }
            normalY = h.normal.y;
            return h.point.y;
        }

        // Space where Probe found no ledge (call it right after Probe, with the same `b`, `forward` and `dir`): a kerb a little too low to climb is stepped up, an edge with a drop below is stepped off.
        // `moving`: the keys are pushed (the drop is for a man standing at an edge: running at a gap is a jump). Costs a few rays, and only the frame Space is pressed.
        public TravKind Swap(Vector3 b, Vector3 forward, Vector3 dir, bool moving, ref Vector3 landing, ref float top)
        {
            dir.y = 0f; if (dir.sqrMagnitude < 0.01f) dir = forward; dir.y = 0f; dir.Normalize();
            if (LastRefusal == TravRefusal.None || LastRefusal == TravRefusal.TooLow)
            {
                // a kerb is under the ordinary look's sphere: a low cast of its own finds the face, the top is read over it
                if (Physics.SphereCast(b + Vector3.up * 0.22f, 0.1f, dir, out var face, 1.0f, OnFootWorld.ReachMask, QueryTriggerInteraction.Ignore)
                    && !OnFootWorld.Person(face.collider) && face.normal.y <= TraversalRules.FaceMaxNormalY)
                {
                    float y0 = TopAt(face.point, dir, 0.07f, b.y, out float ny);
                    float h = y0 - b.y;
                    if (!float.IsNaN(y0) && h >= StepMin && h < TraversalRules.StepMax && ny >= TraversalRules.TopMinNormalY)
                    {
                        Vector3 to = new Vector3(face.point.x + dir.x * 0.4f, y0 + 0.02f, face.point.z + dir.z * 0.4f);
                        if (Physics.CheckCapsule(to + Vector3.up * 0.5f, to + Vector3.up * 1.7f, 0.3f, OnFootWorld.ReachMask, QueryTriggerInteraction.Ignore)) return TravKind.None;
                        landing = to; top = h; Dir = dir;
                        return TravKind.Step;
                    }
                }
            }
            if (LastRefusal != TravRefusal.None || moving) return TravKind.None;
            Vector3 edge = b + dir * 0.45f, beyond = b + dir * 0.95f;
            float DepthAt(Vector3 p, out Vector3 hit, out float ny)
            {
                hit = p; ny = 0f;
                if (!Physics.Raycast(p + Vector3.up * 0.4f, Vector3.down, out var h, DropMaxDepth + 1f, OnFootWorld.ReachMask, QueryTriggerInteraction.Ignore)) return float.PositiveInfinity;
                hit = h.point; ny = h.normal.y;
                return b.y - h.point.y;
            }
            float d0 = DepthAt(edge, out _, out _), d1 = DepthAt(beyond, out var land, out float ny1);
            if (d0 < DropMin || d1 < DropMin || d1 > DropMaxDepth || ny1 < TraversalRules.TopMinNormalY) return TravKind.None;
            if (OnFootWorld.Water(land.x, land.z) > TraversalRules.WaterMax) return TravKind.None;
            var at = new Vector3(land.x, land.y + 0.02f, land.z);
            if (Physics.CheckCapsule(at + Vector3.up * 0.5f, at + Vector3.up * 1.7f, 0.3f, OnFootWorld.ReachMask, QueryTriggerInteraction.Ignore)) return TravKind.None;
            landing = at; top = -d1; Dir = dir;
            return TravKind.Drop;
        }
    }
}
