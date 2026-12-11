#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.Playables;

namespace Ancient.Rts
{
    public partial class HumanoidBody
    {
        // Where the pack has a shield strike (smoke section yummyshield, lines `YUMMYSHD`): per candidate clip the LEFT (shield) hand's fastest moment, its speed, its reach ahead of the hips, and the same for the right hand,
        // so a clip in which the board drives forward (left reach and speed high, right quiet) stands out.
        public static string YummyShieldMeasure()
        {
            var sb = new System.Text.StringBuilder();
            var prefab = Resources.Load<GameObject>("Quaternius/Characters/Superhero_Male_FullBody");
            if (prefab == null) return "YUMMYSHD: no figure";
            var go = Object.Instantiate(prefab, new Vector3(0f, 900f, 0f), Quaternion.identity);
            AddClips(YummyPack.Folder);
            var an = go.GetComponent<Animator>(); an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var hips = an.GetBoneTransform(HumanBodyBones.Hips);
            var hands = new[] { an.GetBoneTransform(HumanBodyBones.LeftHand), an.GetBoneTransform(HumanBodyBones.RightHand) };
            var names = new System.Collections.Generic.List<string>(YummyPack.AttackNames());
            for (int i = 1; i <= 7; i++) names.Add("RM_finisher_attack_0" + i);
            for (int i = 1; i <= 4; i++) names.Add("RM_skill_0" + i);
            names.Add("IP_skill_05"); names.Add("IP_skill_06");
            foreach (var n in names)
            {
                if (!clipsByName.TryGetValue(n, out var clip)) { sb.AppendLine("YUMMYSHD " + n + ": missing"); continue; }
                var graph = UnityEngine.Playables.PlayableGraph.Create("yummy shield"); graph.SetTimeUpdateMode(UnityEngine.Playables.DirectorUpdateMode.Manual);
                var play = UnityEngine.Animations.AnimationClipPlayable.Create(graph, clip);
                UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "out", an).SetSourcePlayable(play); graph.Play();
                int N = Mathf.Max(20, Mathf.RoundToInt(clip.length * 60f));
                float pitchMax = 0f, hipsMin = 9f, hips0 = 0f; var neckT = an.GetBoneTransform(HumanBodyBones.Neck);
                var best = new float[2]; var at = new int[2]; var reach = new float[2]; var prev = new Vector3[2];
                for (int i = 0; i <= N; i++)
                {
                    play.SetTime(clip.length * i / N * 0.999f); graph.Evaluate(0f);
                    float dt = clip.length / N;
                    { Vector3 tv = neckT.position - hips.position; float pt = Mathf.Abs(Mathf.Atan2(Vector3.Dot(tv, an.transform.forward), Vector3.Dot(tv, an.transform.up)) * Mathf.Rad2Deg); pitchMax = Mathf.Max(pitchMax, pt); float hy = an.transform.InverseTransformPoint(hips.position).y; if (i == 0) hips0 = hy; hipsMin = Mathf.Min(hipsMin, hy); }
                    for (int h = 0; h < 2; h++)
                    {
                        Vector3 p = an.transform.InverseTransformPoint(hands[h].position);
                        reach[h] = Mathf.Max(reach[h], Vector3.Dot(p - an.transform.InverseTransformPoint(hips.position), Vector3.forward));
                        if (i > 0) { float v = (p - prev[h]).magnitude / dt; if (v > best[h]) { best[h] = v; at[h] = i; } }
                        prev[h] = p;
                    }
                }
                graph.Destroy();
                float d = clip.length / N;
                sb.AppendLine($"YUMMYSHD {n}: {clip.length:0.00} s, LEFT {best[0]:0.0} m/s at {at[0] * d:0.00} s reach {reach[0]:0.00} m; RIGHT {best[1]:0.0} m/s at {at[1] * d:0.00} s reach {reach[1]:0.00} m; TRUNK max {pitchMax:0} deg, hips down {(hips0 - hipsMin) * 100f:0} cm");
            }
            Object.DestroyImmediate(go);
            return sb.ToString();
        }
    }
}
#endif
