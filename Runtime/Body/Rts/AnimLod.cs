using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // Animation and skinning levels for people and beasts (performance pass 3, job 3; docs/plans/perf-anim-levels-findings.md). A body far from the camera, or out of its view, does not need its pose worked
    // out every frame. Unity's animator runs a graph a body (65 bones, three layers) and in the late town 440 to 470 of them were evaluated every frame (7 to 9 ms of processor, most of it for people
    // the camera could not see: CullUpdateTransforms keeps the graph running when nobody looks). Each body has a level:
    //   Full  the leader, the nearest KeepNearest bodies, those beside the leader, a fight near the camera, riders, selected men, and everyone within MidM of the camera: as it always was
    //   Mid   MidM to FarM from the camera: the graph is worked out every MidEvery-th frame (the time between kept: the graph is stopped on the frames between and runs at that many times the speed on the
    //         frame it is worked out, so the clips are where they would have been) and the cosmetic fix-ups (feet, hands, knees, lean) only after a pose that was worked out
    //   Far   beyond FarM: every FarEvery-th frame
    //   Off   drawn as one far mesh (BodyVisuals.FarMesh): no animator at all (it was drawn for nothing), the walk cycle's step phase still runs every UnseenEvery-th frame (the footfalls)
    // and a body nobody sees (no camera shows it) is worked out like Off. Beasts the same by distance (AnimalModel.Lod.cs). The simulation is not touched: nothing here reads a pose back (a blow lands at the
    // time the clip's window says, Combatant.strikeDelay, on the game's clock). ANCIENT_ANIMLOD=0 is the old way exactly (every graph, every frame); in a batch test run it is off unless asked (the tests
    // were written for bodies that are always worked out, and nothing is seen there).
    public static partial class AnimLod
    {
        public const byte Full = 0, Mid = 1, Far = 2, Off = 3;
        static bool on = Switches.Bool("ANCIENT_ANIMLOD", true, false);
        public static int Epoch;          // bumped when the switch changes: every body and animal goes back to the old way (or into the levels) at its next frame
        public static bool On { get => on; set { if (on == value) return; on = value; Epoch++; } }

        // People: metres from the camera. A body leaves a level HysteresisM past its edge, so one standing on the line does not flicker.
        public static float MidM = Switches.Float("ANCIENT_ANIMLOD_MID", 24f);
        public static float FarM = Switches.Float("ANCIENT_ANIMLOD_FAR", 45f);
        public static float HysteresisM = 3f;
        public static int MidEvery = 2, FarEvery = 4;          // frames between two pose updates
        public static int ActingEvery = 2;                     // a body in the middle of an action that is seen is worked out at least this often
        public static int UnseenEvery = 4;                     // script ticks of a body nobody sees (no graph)
        public static float MaxGapSeconds = 0.12f;             // a seen body is never left longer than this (a slow frame rate)
        public static float MaxGapCap = 0.5f;                  // ...but at a slow frame rate the gap is `every` frames long, not 0.12 s, up to this (at 5 fps 0.12 s was less than one frame, so every body was due every frame: pass 6)
        public static bool FrameAware = Switches.Bool("ANCIENT_ANIMLOD_FRAME", true, false);          // false: the gap and the distances are the fixed ones of pass 3

        // The longest a seen body at a level that works its pose out every `every` frames goes without: the old 0.12 s, or `every` frames of the present frame rate when those take longer.
        public static float MaxGap(int every)
        {
            if (!FrameAware) return MaxGapSeconds;
            float frames = every * Time.deltaTime * 1.02f;
            return frames <= MaxGapSeconds ? MaxGapSeconds : frames >= MaxGapCap ? MaxGapCap : frames;
        }

        // The edges of the levels shrink when frames are slow: a frame over 33 ms (real time, smoothed) pulls the Mid and Far edges in, down to half at 66 ms: the nearest bodies stay Full whatever.
        public static float DistScale = 1f;
        static float smoothFrame = 0.016f; static int scaleFrame = -1;
        static void ScaleTick()
        {
            if (scaleFrame == Time.frameCount) return;
            scaleFrame = Time.frameCount;
            if (!FrameAware) { DistScale = 1f; return; }
            smoothFrame = Mathf.Lerp(smoothFrame, Mathf.Min(Time.unscaledDeltaTime, 0.25f), 0.05f);
            DistScale = Mathf.Clamp(0.033f / Mathf.Max(0.033f, smoothFrame), 0.5f, 1f);
        }
        public static int KeepNearest = 24;                    // the nearest bodies to the camera stay Full, whatever the distance
        public static float FightFullM = 45f;                  // a body in a fight this close to the camera stays Full
        public static float HeroNearM = 20f;                   // so do those this close to the leader
        public static bool LevelsIgnoreAlwaysAnimate;          // the dev tools force an animator on (AlwaysAnimate) and then the levels leave the body alone; a test of the levels itself needs the bones written AND the levels

        // Beasts: metres from the camera.
        public static float BeastNearM = Switches.Float("ANCIENT_ANIMLOD_BEAST", 60f);
        public static float BeastFarM = 110f;
        public static int BeastMidEvery = 2;

        // What was done, for the perf guard's census and the tests: graph updates worked out and skipped, by level (people, then beasts).
        public static readonly long[] Ticked = new long[4], Skipped = new long[4], BeastTicked = new long[4], BeastSkipped = new long[4];

        // The level of a body at distance `d` that was at `was` (people), with the hysteresis.
        public static byte Classify(float d, byte was)
        {
            float h = HysteresisM, mid = MidM * DistScale, far = FarM * DistScale;
            if (was == Full) return d <= mid ? Full : d <= far ? Mid : Far;
            if (was == Mid) return d < mid - h ? Full : d <= far ? Mid : Far;
            return d < far - h ? (d < mid - h ? Full : Mid) : Far;          // (Far, or Off after the far mesh ended)
        }

        // The same for a beast: near (Full) or far (Off: the graph stops).
        public static byte ClassifyBeast(float d, byte was)
        {
            return was == Full ? (d <= BeastNearM ? Full : d <= BeastFarM ? Mid : Off)
                 : was == Mid ? (d < BeastNearM - HysteresisM ? Full : d <= BeastFarM ? Mid : Off)
                 : d < BeastFarM - HysteresisM ? (d < BeastNearM - HysteresisM ? Full : Mid) : Off;
        }

        // ---- the camera, once a frame
        static int camFrame = -1;
        static Vector3 camPos;
        static bool haveCam;
        public static bool CameraPosition(out Vector3 p)
        {
            if (camFrame != Time.frameCount)
            {
                camFrame = Time.frameCount;
                ScaleTick();
                var cam = Camera.main;
                haveCam = cam != null;
                if (haveCam) camPos = cam.transform.position;
            }
            p = camPos;
            return haveCam;
        }

        // ---- the nearest KeepNearest people to the camera (squared distance of the farthest of them), found every half second without allocating
        static readonly float[] nearest = new float[64];
        static readonly System.Collections.Generic.List<Vector3> people = new System.Collections.Generic.List<Vector3>(256);
        static float nearestCut2 = float.MaxValue, nearestAt = -10f;
        public static float NearestCut2 => nearestCut2;
        public static bool NearestStale => Ancient.Combat.FeelClock.Now - nearestAt > 0.5f;
        public static void RefreshNearest(Vector3 cam)
        {
            nearestAt = Ancient.Combat.FeelClock.Now;
            int keep = Mathf.Clamp(KeepNearest, 0, nearest.Length), n = 0;
            if (keep == 0) { nearestCut2 = -1f; return; }
            people.Clear();
            OnFootHost.CollectPeople(people);          // (the shown people: Rts/OnFootHost.cs)
            for (int i = 0; i < people.Count; i++)
            {
                float d2 = (people[i] - cam).sqrMagnitude;
                if (n == keep && d2 >= nearest[keep - 1]) continue;
                int at = n < keep ? n++ : keep - 1;
                while (at > 0 && nearest[at - 1] > d2) { nearest[at] = nearest[at - 1]; at--; }
                nearest[at] = d2;
            }
            nearestCut2 = n < keep ? float.MaxValue : nearest[keep - 1];
        }

        // The census bands (metres from the camera): the perf guard counts animators by these (Rts/PerfPlay.Anim.cs).
        public static readonly float[] CensusEdges = { 12f, 24f, 45f, 70f };
        public static int CensusBand(float d)
        {
            int b = 0;
            while (b < CensusEdges.Length && d >= CensusEdges[b]) b++;
            return b;
        }
    }
}
