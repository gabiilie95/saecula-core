using Ancient.Core;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // A foreign figure's legs made LIKE ours, before the pose leaves the graph (docs/plans/meshy-humanoid.md, "Every rig, not one").
    // Unity carries the body and puts the feet by the figure's Humanoid scale (its hips' height). A figure whose legs are a smaller share of that height than our body's is then carried too high and asked to step
    // too far: Unity's foot IK pulls its legs straight (it cannot stretch them), and what the clip meant is lost, so no correction after the fact can be right for every rig (the legionary passed with a setting
    // tuned to him; five other Meshy rigs failed the walk at 15.6 to 29.9 degrees against 15). Here the clip's own foot goals are still known. With k = the legs' share of the scale against ours:
    //   * the body is set down by (1 - k) of the hips' height over the standing ankle, and
    //   * each foot's goal is brought toward its hip by k (reach, width and lift alike),
    // which is our body's leg triangle at his size: the same angles at hip and knee as ours, a straight leg where ours is straight. Then Unity solves the feet once more.
    // ANCIENT_FOREIGN_IKJOB=1 turns it on; without it the correction after the fact (HumanoidBody.ForeignLegs), as it landed 2026-11-29.
    public partial class HumanoidBody
    {
        public static bool ForeignIkJobOn = Switches.Raw("ANCIENT_FOREIGN_IKJOB") == "1";          // (OFF until it has run in Unity once: written blind 2026-11-30, superseded as the first choice by re-rigging onto our skeleton)

        struct ForeignLegJob : IAnimationJob
        {
            public TransformStreamHandle hipL, hipR;
            public float k, weight, rootY, ankleUp;          // (ankleUp: the standing ankle's height over the root, metres at its size)
            public void ProcessRootMotion(AnimationStream stream) { }
            public void ProcessAnimation(AnimationStream stream)
            {
                if (weight <= 0.001f || k >= 0.999f || !stream.isHumanStream) return;
                var human = stream.AsHuman();
                Vector3 sL = hipL.GetPosition(stream), sR = hipR.GetPosition(stream);
                Vector3 gL = human.GetGoalPosition(AvatarIKGoal.LeftFoot), gR = human.GetGoalPosition(AvatarIKGoal.RightFoot);
                Quaternion qL = human.GetGoalRotation(AvatarIKGoal.LeftFoot), qR = human.GetGoalRotation(AvatarIKGoal.RightFoot);
                float drop = Mathf.Max(0f, (1f - k) * ((sL.y + sR.y) * 0.5f - rootY - ankleUp)) * weight;
                Vector3 down = Vector3.down * drop;
                human.bodyPosition += down;
                float kk = Mathf.Lerp(1f, k, weight);
                human.SetGoalPosition(AvatarIKGoal.LeftFoot, sL + down + (gL - sL) * kk); human.SetGoalRotation(AvatarIKGoal.LeftFoot, qL);
                human.SetGoalPosition(AvatarIKGoal.RightFoot, sR + down + (gR - sR) * kk); human.SetGoalRotation(AvatarIKGoal.RightFoot, qR);
                human.SetGoalWeightPosition(AvatarIKGoal.LeftFoot, 1f); human.SetGoalWeightRotation(AvatarIKGoal.LeftFoot, 1f);
                human.SetGoalWeightPosition(AvatarIKGoal.RightFoot, 1f); human.SetGoalWeightRotation(AvatarIKGoal.RightFoot, 1f);
                human.SolveIK();
            }
        }

        AnimationScriptPlayable foreignJob; ForeignLegJob foreignJobData; bool foreignJobOn;
        public bool ForeignIkJobActive => foreignJobOn;

        // Put between the graph's last mixer and its output, once the graph is built (HumanoidBody.CreateFrom). Only for a figure whose legs are shorter for its scale than ours (legWarp under 1).
        void ForeignIkJobBegin()
        {
            foreignJobOn = false;
            if (!foreign || !ForeignIkJobOn || !ForeignFootIK || legWarp > 0.995f || animator == null || !graph.IsValid() || graph.GetOutputCountByType<AnimationPlayableOutput>() < 1) return;
            Transform hl = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg), hr = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            if (hl == null || hr == null) return;
            var output = (AnimationPlayableOutput)graph.GetOutputByType<AnimationPlayableOutput>(0);
            var source = output.GetSourcePlayable();
            if (!source.IsValid()) return;
            foreignJobData = new ForeignLegJob { hipL = animator.BindStreamTransform(hl), hipR = animator.BindStreamTransform(hr), k = legWarp, weight = 0f, rootY = transform.position.y, ankleUp = Mathf.Max(0f, fAnkleRest) };
            foreignJob = AnimationScriptPlayable.Create(graph, foreignJobData, 1);
            graph.Connect(source, 0, foreignJob, 0); foreignJob.SetInputWeight(0, 1f);
            output.SetSourcePlayable(foreignJob);
            foreignJobOn = true;
        }

        // Every frame (from ForeignLegs, after the pose: what it sets is for the next frame's): how much of the legs the walking loops own, and where the root stands.
        void ForeignIkJobTick()
        {
            if (!foreignJobOn || !foreignJob.IsValid()) return;
            foreignJobData.weight = mounted ? 0f : LoopLegWeight(); foreignJobData.rootY = transform.position.y; foreignJobData.k = legWarp;
            foreignJob.SetJobData(foreignJobData);
        }
    }
}
