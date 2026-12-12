using Ancient.Rts;
using UnityEngine;

namespace Saecula.Core.Controls
{
    // A climb, a vault, a step up or a drop under way (moved from Ancient Empires' CommanderController.Traversal and .AnimSwaps into Saecula Core 0.23.0, the same path in the same sums): the clips have no
    // root motion, so the code carries the body along TraversalRules' path while the clip plays over it. The caller stops its own walking while `On`, begins it with Begin then Pose, steps it every frame,
    // and ends it on its own side (puts the character controller back where `To` is) when Step says it is done.
    public sealed class TraverseMove
    {
        public bool On;
        public TravKind Kind;
        public float T, Dur, Top;
        public Vector3 From, To, Dir;

        // The clip a move plays: the pack's vault where it has one (AnimSwaps, ANCIENT_PACK_SWAPS), else the rule's climb clip.
        public static string Clip(TravKind kind)
        {
            if (AnimSwaps.On && kind == TravKind.Vault && HumanoidBody.Clip(AnimSwaps.Vault) != null) return AnimSwaps.Vault;
            return TraversalRules.Clip(kind);
        }

        // The seconds a move takes: the rule's, but a vault on its own clip takes as long as the clip's useful part.
        public static float Seconds(TravKind kind)
        {
            float s = TraversalRules.Seconds(kind);
            if (AnimSwaps.On && kind == TravKind.Vault)
            {
                var c = HumanoidBody.Clip(AnimSwaps.Vault);
                if (c != null) s = Mathf.Clamp(c.length * 0.8f, s, 1.0f);
            }
            return s;
        }

        // Start a move of this kind from `from` to `landing` over a top `top` metres above his feet, going the way `dir`.
        public void Begin(TravKind kind, Vector3 from, Vector3 landing, float top, Vector3 dir)
        {
            On = true; Kind = kind; T = 0f; Top = top;
            Dur = Seconds(kind);
            From = from; To = landing; Dir = dir;
        }

        // The body's clip for the move begun (after Begin; `body` may be null).
        public void Pose(HumanoidBody body)
        {
            if (body != null) { body.PoseEnd(0.05f); body.Play(Clip(Kind), Dur, false, 0f, Kind == TravKind.Vault ? 0.8f : 1f); }
        }

        // One frame of the move: `tr` (the man's root) carried along the path and turned to the way over. True on the frame it ends (the caller then ends it on its side).
        public bool Step(float dt, Transform tr)
        {
            T += dt;
            float s = Mathf.Clamp01(T / Dur);
            Vector3 flat = Vector3.Lerp(From, To, TraversalRules.Forward(Kind, s));
            float y;
            if (Kind == TravKind.Vault) y = Mathf.Lerp(From.y, To.y, s) + TraversalRules.VaultY(s, Top);
            else y = Mathf.Lerp(From.y, To.y, TraversalRules.Rise(Kind, s));
            tr.position = new Vector3(flat.x, y, flat.z);
            tr.rotation = Quaternion.Slerp(tr.rotation, Quaternion.LookRotation(Dir, Vector3.up), Mathf.Clamp01(dt * 16f));
            return s >= 1f;
        }
    }
}
