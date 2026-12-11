using UnityEngine;

namespace Ancient.Rts
{
    // A measuring tool's look inside the frame (the shot set `npcaudit`, docs/plans/npc-audit-run.md): the thighs' and shins' turns, in the figure's frame, after each stage of the legs' pass, so a
    // one-frame turn of a leg (a knee that flips in a knock-down) can be laid at one stage's door or at the clip's own. The stages are the foot trace's (HumanoidBody.Foreign: 1 before the legs' pass,
    // 2 the knees steadied, 3 the feet straightened, 4 the ground, the steps and the locks, 5 a foreign figure's legs, 6 the foot IK, 7 the run's feet). Nothing is read, kept or changed unless a tool
    // turns it on for one body; no game rule reads it.
    public partial class HumanoidBody
    {
        public const int LegTraceStages = 8;
        public static HumanoidBody LegTraceOf;                      // the one body traced (null: none)
        readonly Quaternion[] legTrace = new Quaternion[LegTraceStages * 4];
        int legTraceSeen;                                           // the stages marked this frame, as bits

        void LegTraceMark(int stage)
        {
            if (!ReferenceEquals(LegTraceOf, this) || stage < 0 || stage >= LegTraceStages || animator == null || !FindLegs()) return;
            var inv = Quaternion.Inverse(transform.rotation);
            legTrace[stage * 4] = inv * hipL.rotation; legTrace[stage * 4 + 1] = inv * kneeL.rotation; legTrace[stage * 4 + 2] = inv * hipR.rotation; legTrace[stage * 4 + 3] = inv * kneeR.rotation;
            legTraceSeen |= 1 << stage;
        }

        // The frame's marks (thigh L, shin L, thigh R, shin R for each stage) and which stages were marked; the marks are cleared for the next frame.
        public int LegTraceTake(Quaternion[] into)
        {
            int seen = legTraceSeen; legTraceSeen = 0;
            if (into != null) for (int i = 0; i < legTrace.Length && i < into.Length; i++) into[i] = legTrace[i];
            return seen;
        }

        // The walking loop that has most of the stride now, and its share of the legs' layer (null: he stands).
        public string TopMovingLoop(out float weight)
        {
            weight = 0f; string name = null;
            if (loops == null) return null;
            foreach (var l in loops) if (l.moving && l.weight > weight) { weight = l.weight; name = l.name; }
            return name;
        }

        // Each sole's two points over the land under them (heel, ball), as the ground fixes see them: which end of a foot stands off the ground.
        public bool SolePointHeights(bool left, out float heel, out float ball)
        {
            heel = ball = 0f;
            var s = Soles();
            if (s == null) return false;
            if (footL == null) FindFeet();
            var foot = left ? footL : footR; var toes = left ? toesL : toesR;
            if (foot == null || toes == null) return false;
            float thick = Sole * ScaleY;
            Vector3 h = foot.TransformPoint(left ? s.footL : s.footR), b = toes.TransformPoint(left ? s.toesL : s.toesR);
            heel = h.y - thick - FloorAt(h); ball = b.y - thick - FloorAt(b);
            return true;
        }

        public float GroundLiftHeld(bool left) => left ? liftHeldL : liftHeldR;          // the ground lift a foot is held up by (metres)
        public float BodyLiftHeld => bodyLiftHeld;                                       // and the whole body
    }
}
