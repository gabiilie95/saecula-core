using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Ancient.Rts
{
    // The body's part of the starts and stops (Rts/MocapStarts.cs; the leader's motor is Combat/CommanderController.StartStop): a start or a stop clip on the whole-body layer, the step phase the loops take over at,
    // and which stop variant is nearest the step the body is in.
    public partial class HumanoidBody
    {
        public bool SsArmed => gripTarget[(int)Hand.Right] > 0.5f;          // (a weapon in the hand: the clips' arms do not know it, the sword stance has its own)
        public int SsStartsPlayed { get; private set; }
        public int SsStopsPlayed { get; private set; }

        // The loop a gait hands over to (the civil stance's walk and jog; the run's own loop when the leader has one beside the jog).
        Loop SsLoop(int gait)
        {
            if (loops == null || stanceLoops == null) return null;
            if (gait == 2 && jgFast >= 0) return loops[jgFast];
            return loops[stanceLoops[0, gait == 0 ? 1 : 2]];
        }

        // How far through its loop the stride is for a gait (0..1 of the loop's own time: the clips are matched against it).
        public float SsLoopFraction(int gait)
        {
            var l = SsLoop(gait);
            return l == null ? 0f : Mathf.Repeat(phase + l.down, 1f);
        }

        public bool SsPlay(string clip, float seconds, bool start)
        {
            if (!Play(clip, seconds, false, 0f, 1f)) return false;
            if (start) SsStartsPlayed++; else SsStopsPlayed++;
            return true;
        }

        // Whether a start or a stop clip is the whole-body action now, and the seconds it has left.
        public bool SsPlaying(string clip) => fullCh != null && fullCh.Active && ActionClip(true, out _) == clip;
        public float SsLeft => ActionTimeLeft(true);

        // The stride goes on from where a start clip ended: the shared step phase set so that the loop of the gait is at `fraction` of its time.
        public void SsSetLoopFraction(int gait, float fraction)
        {
            var l = SsLoop(gait);
            if (l != null) phase = Mathf.Repeat(fraction - l.down, 1f);
        }

        // The stop variant nearest the stride: the clips' first frames are matched to the loop's time (measured), the body's stride is at SsLoopFraction.
        public int SsStopVariant(int gait, float pace)
        {
            float u = SsLoopFraction(gait);
            int best = 0; float bestGap = 9f;
            for (int v = 0; v < 3; v++)
            {
                var i = MocapStarts.Get(MocapStarts.Stop(gait, v));
                if (i == null || (v > 0 && i.SpeedAt(0f) * ScaleY < pace * 0.5f)) continue;          // (a variant that begins nearly at rest is not for a body at a run)
                float gap = Mathf.Abs(Mathf.DeltaAngle(u * 360f, i.matchStart * 360f)) / 360f;
                if (gap < bestGap) { bestGap = gap; best = v; }
            }
            return best;
        }

        // Whether the mocap start or stop holds the feet (the stop step of HumanoidBody.Stop must not hold a foot the clip is moving).
        bool SsHoldsFeet => MocapStarts.Active && legsFollow && fullCh != null && fullCh.Active && fullCh.weight > 0.02f && SsIsOurs(ActionClipName());
        string ActionClipName() => ActionClip(true, out _);
        static bool SsIsOurs(string n) => n != null && n.StartsWith("MOB1_") && (n.Contains("_To_"));

#if UNITY_EDITOR
        // The measure of the section startsmeasure (ANCIENT_SMOKE_ONLY=startsmeasure): every clip of the table on the game's figure, the lines to paste into Rts/MocapStartData.cs.
        // Pace: the body goes the way the planted foot comes back (a foot is planted while its toe is within 4 cm of the lowest it comes), smoothed over a tenth of a second. Match: the time of the loop whose feet
        // (toes against the hips, forward and up) are nearest the clip's first frames, and its last. Turns: the line between the hips' joints gives the heading; the part played is where the heading moves.
        struct SsFrame { public Vector3 hips, toeL, toeR; public float yaw; }

        static SsFrame[] SsSample(AnimationClip clip, Animator anim, int n)
        {
            var root = anim.transform;
            anim.applyRootMotion = false; anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Transform lt = anim.GetBoneTransform(HumanBodyBones.LeftToes), rt = anim.GetBoneTransform(HumanBodyBones.RightToes), hips = anim.GetBoneTransform(HumanBodyBones.Hips);
            Transform ll = anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg), rl = anim.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            var r = new SsFrame[n + 1];
            var graph = PlayableGraph.Create("start stop measure");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var play = AnimationClipPlayable.Create(graph, clip);
            play.SetApplyFootIK(false);
            AnimationPlayableOutput.Create(graph, "out", anim).SetSourcePlayable(play);
            graph.Play();
            for (int i = 0; i <= n; i++)
            {
                play.SetTime(clip.length * i / n); graph.Evaluate(0f);
                r[i].hips = root.InverseTransformPoint(hips.position); r[i].toeL = root.InverseTransformPoint(lt.position); r[i].toeR = root.InverseTransformPoint(rt.position);
                Vector3 line = root.InverseTransformPoint(rl.position) - root.InverseTransformPoint(ll.position);
                Vector3 fwd = Vector3.Cross(new Vector3(line.x, 0f, line.z), Vector3.up);
                r[i].yaw = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;
            }
            graph.Destroy();
            return r;
        }

        static float[] SsPace(SsFrame[] s, float dt)
        {
            int n = s.Length - 1; float ymin = 9f;
            for (int i = 0; i <= n; i++) ymin = Mathf.Min(ymin, s[i].toeL.y, s[i].toeR.y);
            var v = new float[n]; float last = 0f;
            for (int i = 0; i < n; i++)
            {
                bool l = s[i].toeL.y < ymin + 0.04f && s[i + 1].toeL.y < ymin + 0.04f, r = s[i].toeR.y < ymin + 0.04f && s[i + 1].toeR.y < ymin + 0.04f;
                float dl = -(s[i + 1].toeL.z - s[i].toeL.z) / dt, dr = -(s[i + 1].toeR.z - s[i].toeR.z) / dt;
                if (l && r) last = 0.5f * (dl + dr); else if (l) last = dl; else if (r) last = dr;          // (neither: the stride's flight, the last pace goes on)
                v[i] = Mathf.Max(0f, last);
            }
            var sm = new float[n];
            for (int i = 0; i < n; i++)
            {
                float a = 0f; int c = 0;
                for (int k = Mathf.Max(0, i - 4); k <= Mathf.Min(n - 1, i + 4); k++) { a += v[k]; c++; }
                sm[i] = a / c;
            }
            return sm;
        }

        static float SsMatch(SsFrame[] loop, AnimationClip loopClip, SsFrame[] clip, AnimationClip c, float t0, float dirSign)
        {
            // the loop time (0..1) whose pose at u and at u + dirSign * 0.1 s is nearest the clip's at t0 and t0 + dirSign * 0.1 s
            int nl = loop.Length - 1, nc = clip.Length - 1;
            float Feat(SsFrame f, int k) => k == 0 ? f.toeL.z - f.hips.z : k == 1 ? f.toeR.z - f.hips.z : k == 2 ? f.toeL.y * 1.5f : f.toeR.y * 1.5f;
            float best = 1e9f, bu = 0f;
            for (int j = 0; j < nl; j++)
            {
                float u = (float)j / nl, cost = 0f;
                for (int pass = 0; pass < 2; pass++)
                {
                    float dt = pass == 0 ? 0f : dirSign * 0.1f;
                    int ic = Mathf.Clamp(Mathf.RoundToInt((t0 + dt) / c.length * nc), 0, nc);
                    float uu = Mathf.Repeat(u + dt / loopClip.length, 1f);
                    int il = Mathf.RoundToInt(uu * nl) % nl;
                    for (int k = 0; k < 4; k++) { float d = Feat(loop[il], k) - Feat(clip[ic], k); cost += d * d; }
                }
                if (cost < best) { best = cost; bu = u; }
            }
            return bu;
        }

        public static string StartStopMeasure()
        {
            var sb = new System.Text.StringBuilder();
            var prefab = Resources.Load<GameObject>("Quaternius/Characters/Superhero_Male_FullBody");
            if (prefab == null) return "SSDATA: no figure";
            var go = Object.Instantiate(prefab, new Vector3(0f, 900f, 0f), Quaternion.identity);
            var anim = go.GetComponent<Animator>();
            var loopFrames = new SsFrame[3][]; var loopClips = new AnimationClip[3];
            string[] loopNames = { MocapSet.Walk, MocapSet.Jog, MocapSet.Run };
            for (int g = 0; g < 3; g++)
            {
                loopClips[g] = Clip(loopNames[g]);
                if (loopClips[g] == null) { sb.AppendLine("SSDATA missing loop " + loopNames[g]); continue; }
                loopFrames[g] = SsSample(loopClips[g], anim, Mathf.Clamp(Mathf.RoundToInt(loopClips[g].length * 60f), 12, 600));
            }
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            string Join(IEnumerable<float> a, string fmt) { var l = new List<string>(); foreach (var x in a) l.Add(x.ToString(fmt, inv)); return string.Join(" ", l); }
            foreach (var name in MocapStarts.Names())
            {
                var clip = Clip(name);
                if (clip == null) { sb.AppendLine("SSDATA missing " + name); continue; }
                int n = Mathf.Clamp(Mathf.RoundToInt(clip.length * 60f), 12, 600);
                float dt = clip.length / n;
                var s = SsSample(clip, anim, n);
                int gait = name.Contains("Walk_F") ? 0 : name.Contains("Jog_F") ? 1 : 2;
                float dist = 0f, ms = 0f, me = 0f, from = 0f, to = 1f, angle = 0f; string paces = "", shares = "";
                if (true)
                {
                    var v = SsPace(s, dt);
                    var rs = new List<float>();
                    for (int k = 0; k < 13; k++) rs.Add(v[Mathf.Min(v.Length - 1, Mathf.RoundToInt(k / 12f * (v.Length - 1)))]);
                    for (int i = 0; i < v.Length; i++) dist += v[i] * dt;
                    paces = Join(rs, "0.00");
                    if (loopFrames[gait] != null)
                    {
                        ms = SsMatch(loopFrames[gait], loopClips[gait], s, clip, 0f, 1f);
                        me = SsMatch(loopFrames[gait], loopClips[gait], s, clip, clip.length, -1f);
                    }
                }
                sb.AppendLine(string.Format(inv, "SSDATA \"{0}|{1:0.000}|{2:0.000}|{3:0.000}|{4:0.000}|{5:0.000}|{6:0.000}|{7:0.0}|{8}|{9}\",", name, clip.length, dist, ms, me, from, to, angle, paces, shares));
            }
            Object.DestroyImmediate(go);
            return sb.ToString();
        }
#endif
    }
}
