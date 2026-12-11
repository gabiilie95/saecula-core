namespace Ancient.Rts
{
    // A living man's fall in physics (Combat/RagdollFall.cs; ANCIENT_RAGDOLL_FALL): the body's own part of it. While he is in physics `RagdollHold` keeps LateUpdate off the bones, as for a death; once the
    // animator has him back the fall's component blends the pose the ragdoll left into the get-up clip here, in a late step after the animator and before the trunk's, the legs' and the arms' fix-ups (they
    // then work on the blended pose as they would on the clip's). Nothing runs for a body with no fall (one null test a frame).
    public partial class HumanoidBody
    {
        [System.NonSerialized] public IBodyLatePose ragdollFall;          // the fall this body is in, or null

        void RagdollFallBlend() { if (ragdollFall is UnityEngine.Object o ? o != null : ragdollFall != null) ragdollFall.LatePose(); }          // (a destroyed component is null to Unity, not to the interface)
    }
}
