using Ancient.Combat;
using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The rider clips of the owner's Unreal horse pack (Assets/ThirdParty/Hivemind/Resources/HorseRider, imported by Editor/HorseRiderImport.cs; a placeholder: docs/placeholders.md). The folder is
    // read the first time one of its clips is asked for (HumanoidBody.Clip), as the owner's own capture is; the names are listed in the action layers whatever the switch says.
    public static class RiderClips
    {
        static bool loaded;
        public static void Ensure()
        {
            if (loaded) return;
            loaded = true;
            using (CoreWatch.Watch("load the rider animations", 40)) HumanoidBody.AddClips(LeaderMountClip.Folder);
        }

        /// <summary>Both clips are there and came in as Humanoid motion (a clip that did not retarget plays nothing on our bodies).</summary>
        public static bool Ready()
        {
            foreach (var n in LeaderMountClip.All) { AnimationClip c = HumanoidBody.Clip(n); if (c == null || !c.humanMotion) return false; }
            return true;
        }
    }
}
