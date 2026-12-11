using Ancient.Core;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // Layer 3 of the animation pipeline (docs/plans/anim-diagnosis-2026-11-23.md, section 4.2): the ADDITIVE reactions. A man in Combat who is struck while he is in a blow or on the move cannot play the pack's
    // get-hit on the whole body (the legs belong to the gait, the arm to the blow) and could not play it in the upper mask without the take's trunk replacing the gait's (it used to show only the flinch, HumanoidBody.Flinch).
    // Here the same pack get-hit (RM_get_hit_01..04, chosen by the direction as YummySwap chooses it) is played in an additive layer over the pelvis and the spine: its movement from its own first frame is added to
    // whatever plays, so the blow, the gait and the board go on under it and the hit has its weight. The clips carry m_HasAdditiveReferencePose (the first frame). A man standing and idle still takes the whole-body hit
    // (HumanoidBody.StandReact). With ANCIENT_ANIM_LAYERS=0 the old paths: the flinch for a blow, the upper-mask clip on the move. Cost: nothing while no hit plays; one clip, one mixer weight, a frame.
    public partial class HumanoidBody
    {
        public static bool AnimLayersOn = Switches.Bool("ANCIENT_ANIM_LAYERS", true, true);
        public static float AdditiveHitSeconds = Ancient.Combat.ResponseTable.HitAdditive, AdditiveHitIn = Ancient.Combat.ResponseTable.HitAdditiveIn, AdditiveHitMax = 0.8f;
        public static long AdditiveHitsBegun;                  // what was done (the tests count)

        const int AddLayer = 3;
        static readonly string[] AdditiveHitClips = { "RM_get_hit_01", "RM_get_hit_02", "RM_get_hit_03", "RM_get_hit_04" };
        static AvatarMask addMask;
        AnimationMixerPlayable addMix; AnimationClipPlayable[] addSlots; bool addBuilt;
        int addCur = -1; float addT, addS;

        public bool AdditiveHitActive => addCur >= 0;
        public float AdditiveHitWeight => addCur < 0 ? 0f : AddEnvelope() * addS;

        // A wound asked for now: in Combat with the sword, in a blow or on the move (a man standing still takes the whole-body reaction).
        public bool AdditiveHitWanted => AnimLayersOn && YummyPack.On && !mounted && animator != null && stance == Stance.Sword && ready == Readiness.Combat && !InWork && !OnLadder
                                         && (Acting || speedNow > StandReactMaxSpeed);

        // The pack's get-hit for an old wound clip's name (YummySwap's table), null for any other.
        static string PackHitFor(string clip)
        {
            switch (clip)
            {
                case "Sword_Impact1": return "RM_get_hit_01";
                case "Sword_Impact2": case "Hit_Chest": return "RM_get_hit_02";
                case "Sword_Impact3": return "RM_get_hit_03";          // (the heavy blow from the front: the longest step back)
                case "Hit_Head": return "RM_get_hit_04";               // (from behind: the pack's stumble forward)
            }
            return null;
        }

        static AvatarMask AddMask()
        {
            if (addMask != null) return addMask;
            addMask = new AvatarMask();
            foreach (AvatarMaskBodyPart part in System.Enum.GetValues(typeof(AvatarMaskBodyPart)))
            {
                if (part == AvatarMaskBodyPart.LastBodyPart) continue;
                addMask.SetHumanoidBodyPartActive(part, part == AvatarMaskBodyPart.Root || part == AvatarMaskBodyPart.Body);
            }
            return addMask;
        }

        bool AddBuild()
        {
            if (addBuilt) return addSlots != null;
            addBuilt = true;
            if (!graph.IsValid()) return false;
            var mix = AnimationMixerPlayable.Create(graph, AdditiveHitClips.Length);
            var slots = new AnimationClipPlayable[AdditiveHitClips.Length];
            for (int i = 0; i < AdditiveHitClips.Length; i++)
            {
                var clip = Clip(AdditiveHitClips[i]);
                if (clip == null) { mix.Destroy(); return false; }
                slots[i] = AnimationClipPlayable.Create(graph, clip);
                slots[i].Pause();
                graph.Connect(slots[i], 0, mix, i);
                mix.SetInputWeight(i, 0f);
            }
            addMix = mix; addSlots = slots;
            graph.Connect(addMix, 0, layers, AddLayer);
            layers.SetInputWeight(AddLayer, 0f);
            layers.SetLayerMaskFromAvatarMask(AddLayer, AddMask());
            layers.SetLayerAdditive(AddLayer, true);
            return true;
        }

        // Starts the pack's get-hit for the wound clip `old` as an additive layer, `strength` 0..1. False when it cannot (no such clip): the caller plays the old way.
        public bool PlayAdditiveHit(string old, float strength)
        {
            string pack = PackHitFor(old);
            if (pack == null || !AdditiveHitWanted || !AddBuild()) return false;
            bool eyes = EyesNow(out _, out _);
            if (eyes && !FpReactOn) return false;
            int i = System.Array.IndexOf(AdditiveHitClips, pack);
            if (addCur >= 0) { addMix.SetInputWeight(addCur, 0f); addSlots[addCur].Pause(); }
            addCur = i; addT = 0f;
            addS = Mathf.Lerp(0.5f, AdditiveHitMax, Mathf.Clamp01(strength)) * (eyes ? FpReactScale : 1f);
            var p = addSlots[i];
            p.SetTime(0); p.SetSpeed(Clip(pack).length / AdditiveHitSeconds); p.Play();
            addMix.SetInputWeight(i, 1f);
            layers.SetInputWeight(AddLayer, 0f);
            AdditiveHitsBegun++;
            return true;
        }

        float AddEnvelope() => Mathf.Min(Mathf.Clamp01(addT / AdditiveHitIn), Mathf.Clamp01((AdditiveHitSeconds - addT) / (AdditiveHitSeconds * 0.3f)));

        void AdditiveTick(float dt)
        {
            if (addCur < 0) return;
            addT += dt;
            if (addT >= AdditiveHitSeconds || mounted)
            {
                addMix.SetInputWeight(addCur, 0f); addSlots[addCur].Pause(); addCur = -1;
                layers.SetInputWeight(AddLayer, 0f);
                return;
            }
            layers.SetInputWeight(AddLayer, AddEnvelope() * addS);
        }
    }
}
