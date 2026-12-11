#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.Playables;

namespace Ancient.Rts
{
    public partial class HumanoidBody
    {
        // The pack's ring on the game's own figure (smoke section yummymeasure): per clip the pace (m/s at scale 1), the heading it travels, where the left heel comes down; the numbers for YummyPack's tables.
        // The hips-to-neck line's angle from upright over twelve moments of the clip: "min..max degrees".
        static string MeasureTilt(Animator an, AnimationClip clip)
        {
            var hips = an.GetBoneTransform(HumanBodyBones.Hips); var neck = an.GetBoneTransform(HumanBodyBones.Neck) ?? an.GetBoneTransform(HumanBodyBones.UpperChest);
            var graph = PlayableGraph.Create("yummy tilt"); graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var play = UnityEngine.Animations.AnimationClipPlayable.Create(graph, clip);
            UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "out", an).SetSourcePlayable(play); graph.Play();
            float lo = 999f, hi = 0f;
            for (int i = 0; i < 12; i++)
            {
                play.SetTime(clip.length * i / 12f); graph.Evaluate(0f);
                float t = Vector3.Angle(neck.position - hips.position, Vector3.up); lo = Mathf.Min(lo, t); hi = Mathf.Max(hi, t);
            }
            graph.Destroy();
            return $"{lo:0}..{hi:0} deg";
        }

        public static string YummyMeasure()
        {
            var sb = new System.Text.StringBuilder();
            var prefab = Resources.Load<GameObject>("Quaternius/Characters/Superhero_Male_FullBody");
            if (prefab == null) return "YUMMY measure: no figure";
            var go = Object.Instantiate(prefab, new Vector3(0f, 900f, 0f), Quaternion.identity);
            AddClips(YummyPack.Folder);
            var all = new System.Collections.Generic.List<string>(YummyPack.RingNames()); all.AddRange(YummyPack.JogNames()); all.AddRange(YummyPack.UprightJogNames());
            foreach (var n in all)
            {
                if (!clipsByName.TryGetValue(n, out var clip)) { sb.AppendLine("YUMMY " + n + ": missing"); continue; }
                MocapMeasureClip(clip, go.GetComponent<Animator>(), out float pace, out float heading, out float heel, out float bounce, out float hands, out float hyaw, out float hroll);
                string tiltText = "";
                if (n.StartsWith("IP_jog_") || n.StartsWith("IP_strafe_jog_")) tiltText = ", trunk " + MeasureTilt(go.GetComponent<Animator>(), clip);
                sb.AppendLine($"YUMMY {n}: {clip.length:0.00} s, pace {pace:0.00} m/s, heading {heading:0}, left heel {heel:0.00}, bounce {bounce:0.0} cm, hand sideways {hands:0.0} cm, head yaw {hyaw:0.0} roll {hroll:0.0} deg, {(clip.isHumanMotion ? "humanoid" : "NOT humanoid")}{tiltText}");
            }
            // The turns on the spot: the hips' line about the upright at nine equal moments of the clip (degrees, positive to the right), as the table of HumanoidBody.TurnClips wants them.
            var an = go.GetComponent<Animator>(); an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var hips = an.GetBoneTransform(HumanBodyBones.Hips);
            foreach (var n in YummyPack.TurnNames)
            {
                if (!clipsByName.TryGetValue(n, out var clip)) { sb.AppendLine("YUMMY " + n + ": missing"); continue; }
                var graph = UnityEngine.Playables.PlayableGraph.Create("yummy turn"); graph.SetTimeUpdateMode(UnityEngine.Playables.DirectorUpdateMode.Manual);
                var play = UnityEngine.Animations.AnimationClipPlayable.Create(graph, clip);
                UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "out", an).SetSourcePlayable(play); graph.Play();
                var yaw = new float[9];
                for (int i = 0; i < 9; i++)
                {
                    play.SetTime(clip.length * i / 8f * 0.999f); graph.Evaluate(0f);
                    Vector3 f = Vector3.Cross(hips.right, Vector3.up); if (Vector3.Dot(f, an.transform.forward) < 0f) f = -f;          // (the line across the hips, turned a quarter: the way he faces)
                    Vector3 fw = Vector3.ProjectOnPlane(hips.up, Vector3.up).sqrMagnitude > 0.01f ? hips.up : f;
                    yaw[i] = Mathf.Atan2(Vector3.Dot(fw, an.transform.right), Vector3.Dot(fw, an.transform.forward)) * Mathf.Rad2Deg;
                }
                graph.Destroy();
                float total = Mathf.DeltaAngle(yaw[0], yaw[8]);
                var share = new System.Text.StringBuilder();
                for (int i = 0; i < 9; i++) share.Append((Mathf.DeltaAngle(yaw[0], yaw[i]) / (Mathf.Abs(total) < 1f ? 1f : total)).ToString("0.000")).Append(i < 8 ? ", " : "");
                sb.AppendLine($"YUMMYTURN {n}: {clip.length:0.00} s, turns {total:0} degrees, share {{ {share} }}");
            }
            // The attacks: when the right hand moves fastest (the contact moment, as a fraction of the clip and in seconds), the speed it has there, the first moment it is above half that speed (the swing begins),
            // and how far ahead of the hips it gets (the reach), for the mapping to our blows.
            var hand = an.GetBoneTransform(HumanBodyBones.RightHand);
            foreach (var n in YummyPack.AttackNames())
            {
                if (!clipsByName.TryGetValue(n, out var clip)) continue;
                var graph = UnityEngine.Playables.PlayableGraph.Create("yummy attack"); graph.SetTimeUpdateMode(UnityEngine.Playables.DirectorUpdateMode.Manual);
                var play = UnityEngine.Animations.AnimationClipPlayable.Create(graph, clip);
                UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "out", an).SetSourcePlayable(play); graph.Play();
                int N = Mathf.Max(20, Mathf.RoundToInt(clip.length * 60f));
                var pos = new Vector3[N + 1]; float reach = 0f;
                for (int i = 0; i <= N; i++)
                {
                    play.SetTime(clip.length * i / N * 0.999f); graph.Evaluate(0f);
                    pos[i] = an.transform.InverseTransformPoint(hand.position);
                    reach = Mathf.Max(reach, Vector3.Dot(pos[i] - an.transform.InverseTransformPoint(hips.position), Vector3.forward));
                }
                graph.Destroy();
                float dt = clip.length / N, best = 0f; int at = 0;
                var v = new float[N + 1];
                for (int i = 1; i <= N; i++) { v[i] = (pos[i] - pos[i - 1]).magnitude / dt; if (v[i] > best) { best = v[i]; at = i; } }
                int from = at; while (from > 1 && v[from - 1] > best * 0.5f) from--;
                int to = at; while (to < N && v[to + 1] > best * 0.5f) to++;
                sb.AppendLine($"YUMMYATK {n}: {clip.length:0.00} s, contact {at * dt:0.00} s ({(float)at / N:0.00} of the clip), hand {best:0.0} m/s, fast from {from * dt:0.00} to {to * dt:0.00} s, reach {reach:0.00} m");
            }
            Object.DestroyImmediate(go);
            return sb.ToString();
        }
    }
}
#endif
