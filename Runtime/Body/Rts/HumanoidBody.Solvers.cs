using Ancient.Core;
using UnityEngine;

namespace Ancient.Rts
{
    // Step 4, the real solvers (docs/plans/anim-diagnosis-2026-11-23.md, 4.2). P1, the trunk: the steps that only TURN the spine, chest, upper chest, neck or head (the legs' turn, the capture's hip fix, lean, head nod, weight,
    // locomotion lean) no longer turn the bones one after another. Each adds its turn to ONE ledger (TrunkAdd, by bone); TrunkApply puts the sum on the bones once, parent first, before the next step that reads or sets the
    // trunk's pose (those call TrunkApply first, so they see exactly what the old order gave them) and before the 20 degree limit, which stays the last word.
    // (Its switch ANCIENT_ANIM_SOLVERS, on in play and in a batch run since November and read by no test, was retired on 2026-12-10: stage A3 group 2 of docs/plans/anim-pipeline-streamline.md.) Cost: a few quaternion products; nothing allocated.
    public partial class HumanoidBody
    {
        // The ledger's bones, parent first: the trunk, the neck and head, and the arms hung on the upper chest. A turn on any of them goes to the ledger while a window is open; a turn on any other bone (the hips, the
        // legs, the hands) puts the ledger on first, so the order against the pelvis and the legs is the old one.
        static readonly HumanBodyBones[] trunkOrder =
        {
            HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest, HumanBodyBones.Neck, HumanBodyBones.Head,
            HumanBodyBones.LeftShoulder, HumanBodyBones.RightShoulder, HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm,
        };
        const int TS = 1, TC = 2, TU = 4, TN = 8, TH = 16, TLS = 32, TRS = 64, TLU = 128, TRU = 256, TLL = 512;
        // the slots above each slot (the humanoid's own hierarchy; a missing UpperChest is an identity slot and changes nothing)
        static readonly int[] trunkAbove = { 0, TS, TS | TC, TS | TC | TU, TS | TC | TU | TN, TS | TC | TU, TS | TC | TU, TS | TC | TU | TLS, TS | TC | TU | TRS, TS | TC | TU | TLS | TLU, TS | TC | TU | TRS | TRU };
        static readonly sbyte[] trunkSlotOf = BuildSlotOf();
        static sbyte[] BuildSlotOf()
        {
            var a = new sbyte[(int)HumanBodyBones.LastBone];
            for (int i = 0; i < a.Length; i++) a[i] = -1;
            for (int i = 0; i < trunkOrder.Length; i++) a[(int)trunkOrder[i]] = (sbyte)i;
            return a;
        }
        public const int TrunkSlots = 11;
        readonly Quaternion[] trunkAcc = NewAcc();
        static Quaternion[] NewAcc() { var a = new Quaternion[TrunkSlots]; for (int i = 0; i < a.Length; i++) a[i] = Quaternion.identity; return a; }
        bool trunkDefer, trunkPending;
        /// <summary>Turns added to the ledger and applications of it (counts, for the tests and the diagnostics: the applications are the solves).</summary>
        public int TrunkAdds, TrunkApplies;

        static int TrunkSlot(HumanBodyBones bone) => (int)bone < trunkSlotOf.Length ? trunkSlotOf[(int)bone] : -1;

        // Rotate() while the solver is gathering: a ledger bone's turn goes to the ledger; any other bone's turn first puts the ledger on (the order against the pelvis and the legs stays the old one).
        bool TrunkAdd(HumanBodyBones id, Vector3 axis, float degrees)
        {
            if (!trunkDefer) return false;
            int i = TrunkSlot(id);
            if (i < 0) { TrunkApply(); return false; }
            trunkAcc[i] = Quaternion.AngleAxis(degrees, axis) * trunkAcc[i];
            trunkPending = true; TrunkAdds++;
            return true;
        }

        void TrunkApply()
        {
            if (!trunkPending) return;
            trunkPending = false; TrunkApplies++;
            for (int i = 0; i < trunkOrder.Length; i++)
            {
                if (trunkAcc[i] == Quaternion.identity) continue;
                var b = Bone(trunkOrder[i]);
                if (b != null) b.rotation = trunkAcc[i] * b.rotation;
                trunkAcc[i] = Quaternion.identity;
            }
        }

        // What the bones WOULD be after the ledger is put on: a step that only measures (the shoulders' line, the neck against the hips, the way the head looks) reads these and the ledger stays open.
        // A point that hangs on the ledger bone `slot` (its own turn does not move it) is carried round each pivot above it, the pivots themselves carried the same way.
        Vector3 TrunkPoint(Vector3 p, int slot)
        {
            if (!trunkPending) return p;
            int above = trunkAbove[slot];
            for (int i = 0; i < slot; i++)
            {
                if ((above & (1 << i)) == 0 || trunkAcc[i] == Quaternion.identity) continue;
                var b = Bone(trunkOrder[i]);
                if (b == null) continue;
                Vector3 pivot = TrunkPoint(b.position, i);
                p = pivot + trunkAcc[i] * (p - pivot);
            }
            return p;
        }

        Vector3 TrunkPoint(HumanBodyBones id, int slot) { var b = Bone(id); return b != null ? TrunkPoint(b.position, slot) : Vector3.zero; }

        // The same for a ledger bone's own world rotation.
        Quaternion TrunkRotation(Quaternion q, int slot)
        {
            if (!trunkPending) return q;
            int above = trunkAbove[slot] | (1 << slot);
            for (int i = 0; i <= slot; i++) if ((above & (1 << i)) != 0) q = trunkAcc[i] * q;
            return q;
        }
    }
}
