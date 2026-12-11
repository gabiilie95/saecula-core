#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using Ancient.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The MoCap Online trial (stage G1, the owner, 2026-11-19; docs/plans/mco-trial-findings.md): real motion capture on the leader, to judge it, not to ship it. ANCIENT_MCO_TRIAL=1, editor runs only, and only in a
    // project into which the trial clips were imported as Humanoid under Assets/McoTrial (Editor/McoTrialImport.cs makes them Humanoid; the packs' files are local and are NEVER in git: their licence is not
    // confirmed). Nothing here is in a player build and nothing happens without the switch.
    //   MCO_Idle / MCO_Walk / MCO_Jog   MOB1_Stand_Relaxed_Idle, MOB1_Walk_F, MOB1_Jog_F (in place): the civil stance's idle, walk and run slot, so the leader jogs at 3.6 m/s on the capture
    //   KBS_*                           KBS_Ready_Idle, KBS_Walk_F, KBS_Run_F: the sword stance (drawn weapon) in the same three slots
    //   MCO_Start                       MOB1_Stand_Relaxed_to_Walk_F: not in the leader's graph (his start is code); the picture run shows it on a bare figure
    // The pace and the heel of each moving clip are measured here on the game's own figure (the planted feet's travel, and where the left foot is furthest ahead), as Editor/RunClipReport does.
    public partial class HumanoidBody
    {
        public static bool McoTrialOn = Switches.Raw("ANCIENT_MCO_TRIAL") == "1";
        // (our name, file in Assets/McoTrial without .fbx, slot: 0 idle 1 walk 2 run, stance row)
        static readonly (string name, string file, int slot, int row)[] McoSpec =
        {
            ("MCO_Idle", "MOB1_Stand_Relaxed_Idle", 0, 0), ("MCO_Walk", "MOB1_Walk_F_IPC", 1, 0), ("MCO_Jog", "MOB1_Jog_F_IPC", 2, 0), ("MCO_Start", "MOB1_Stand_Relaxed_to_Walk_F_IPC", -1, -1),
            ("KBS_Idle", "KBS_Ready_Idle_001", 0, 1), ("KBS_Walk", "KBS_Walk_F_001_IP", 1, 1), ("KBS_Run", "KBS_Run_F_001_IP", 2, 1),
        };
        static bool mcoDone;
        public static readonly Dictionary<string, string> McoNotes = new Dictionary<string, string>();
        bool mcoApplied;

        public static AnimationClip McoClip(string name) => Clip(name);

        static void McoRegister()
        {
            if (mcoDone) return;
            mcoDone = true;
            LoadClips();
            var prefab = Resources.Load<GameObject>("Quaternius/Characters/Superhero_Male_FullBody");
            GameObject go = prefab != null ? Object.Instantiate(prefab, new Vector3(0f, 900f, 0f), Quaternion.identity) : null;
            var sb = new StringBuilder();
            foreach (var s in McoSpec)
            {
                AnimationClip clip = null;
                foreach (var guid in AssetDatabase.FindAssets(s.file + " t:Model", new[] { "Assets/McoTrial" }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (System.IO.Path.GetFileNameWithoutExtension(path) != s.file) continue;
                    foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path)) if (o is AnimationClip c && !c.name.StartsWith("__")) { clip = c; break; }
                }
                if (clip == null) { sb.AppendLine($"MCO missing {s.name} ({s.file})"); continue; }
                clipsByName[s.name] = clip;
                string note = $"{s.name}: {clip.length:0.00} s, {(clip.isHumanMotion ? "humanoid" : "NOT humanoid")}";
                if (s.slot > 0 && go != null)
                {
                    McoMeasure(clip, go.GetComponent<Animator>(), out float pace, out float heel);
                    Loops[s.name] = new Vector2(pace, heel);
                    note += $", pace {pace:0.00} m/s, left heel at {heel:0.00}";
                }
                McoNotes[s.name] = note; sb.AppendLine("MCO " + note);
            }
            if (go != null) Object.DestroyImmediate(go);
            Debug.Log(sb.ToString());
        }

        // The planted feet's travel (the pace, m/s at scale 1) and the share of the loop at which the left foot is furthest ahead (its heel comes down).
        static void McoMeasure(AnimationClip clip, Animator anim, out float pace, out float heel)
        {
            var root = anim.transform;
            anim.applyRootMotion = false; anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Transform lt = anim.GetBoneTransform(HumanBodyBones.LeftToes), rt = anim.GetBoneTransform(HumanBodyBones.RightToes);
            int n = Mathf.Clamp(Mathf.RoundToInt(clip.length * 60f), 12, 600);
            var l = new Vector3[n + 1]; var r = new Vector3[n + 1];
            var graph = PlayableGraph.Create("mco measure");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var play = AnimationClipPlayable.Create(graph, clip);
            play.SetApplyFootIK(true);
            AnimationPlayableOutput.Create(graph, "out", anim).SetSourcePlayable(play);
            graph.Play();
            for (int i = 0; i <= n; i++) { play.SetTime(clip.length * i / n); graph.Evaluate(0f); l[i] = root.InverseTransformPoint(lt.position); r[i] = root.InverseTransformPoint(rt.position); }
            graph.Destroy();
            float dt = clip.length / n;
            float Travel(Vector3[] toe)
            {
                float min = float.MaxValue;
                foreach (var p in toe) min = Mathf.Min(min, p.y);
                var v = new List<float>();
                for (int i = 0; i < n; i++) if (toe[i].y < min + 0.035f && toe[i + 1].y < min + 0.035f) v.Add(-(toe[i + 1].z - toe[i].z) / dt);
                if (v.Count == 0) return 0f;
                v.Sort(); return v[v.Count / 2];
            }
            pace = Mathf.Abs(0.5f * (Travel(l) + Travel(r)));
            int best = 0; for (int i = 1; i < n; i++) if (l[i].z > l[best].z) best = i;
            heel = (float)best / n;
        }

        // From Loco (the leader's body only): his civil and sword rows take the capture's idle, walk and run, once.
        void McoTrialTick()
        {
            if (!McoTrialOn || mcoApplied || !legsFollow || loops == null || stanceLoops == null || !graph.IsValid()) return;
            McoRegister();
            mcoApplied = true;
            foreach (var s in McoSpec)
            {
                if (s.slot < 0 || Clip(s.name) == null) continue;
                int at = AddLoop(s.name);
                stanceLoops[s.row, s.slot] = at;
                if (s.row == 0) for (int st = 3; st < Stances; st++) stanceLoops[st, s.slot] = at;
            }
            Debug.Log("MCO the leader's rows: civil " + LoopNameOf(Stance.Civil, 0) + ", " + LoopNameOf(Stance.Civil, 1) + ", " + LoopNameOf(Stance.Civil, 2) + "; sword " + LoopNameOf(Stance.Sword, 0) + ", " + LoopNameOf(Stance.Sword, 1) + ", " + LoopNameOf(Stance.Sword, 2));
        }
    }
}
#else
namespace Ancient.Rts
{
    public partial class HumanoidBody { public const bool McoTrialOn = false; }          // (the motion-capture trial is the editor's: HumanoidBody.McoTrial)
}
#endif
