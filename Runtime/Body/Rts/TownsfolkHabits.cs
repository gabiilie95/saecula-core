using System.Collections.Generic;

namespace Ancient.Rts
{
    // Where the townsfolk's own clips go (docs/plans/townsfolk-variety.md; the MoCap Central "MC Village Life" pack the owner asked about on 2026-12-08, docs/plans/village-life-animations-note.md:
    // stooped idles and walk, a 'big' stand, two more walk styles, stand-and-pray idles). Nothing here is an asset: every name is looked up with HumanoidBody.Clip, and a name the project does not have is
    // skipped, so the lists name the clips before they are in dev and the game is as before until they are. The stooped WALK for the old is the Village Life thread's (key it off HumanoidBody.FolkOld).
    // A new name goes here exactly as HumanoidBody.Clip knows it:
    //   OldBases       an old person's standing loop (one of them by his number), in place of his role's (HumanoidBody.Folk: FolkBase); BigBases the same for a heavy man;
    //   ManVariants, WomanVariants, WorkerVariants   fidgets added to the role's own variants (Rts/IdleRoles.cs), played now and then by everyone of that role, as often as his restlessness says.
    // A clip that comes with root motion must be baked in place first (the Mixamo route: docs/ANIMATION_AUDIT.md). Only with ANCIENT_TOWNSFOLK_VARIETY on.
    public static class TownsfolkHabits
    {
        // The Village Life pack's names (/mnt/project-files/clips.txt, the thread "Wire in Village Life animations", Rts/VillageLifeClips.cs on its branch serves them to HumanoidBody.Clip by these full names).
        public static readonly string[] OldBases = { "MCU_am_StandStoop_Idle_01", "MCU_am_StandStoop_Idle_02_LookAround" };
        public static readonly string[] BigBases = { "MCU_am_StandBig_Idle_01" };
        public const float BigGirth = 1.06f;                   // a man this wide or more stands in the 'big' stand (about one man in fourteen: Data/TownsfolkTraits.cs)
        public static readonly string[] ManVariants = { "MCU_am_Stand_Idle_01", "MCU_am_Stand_Idle_02", "MCU_am_Stand_Idle_03_LookAround" };
        public static readonly string[] WomanVariants = { "MCU_am_Stand_Idle_03_LookAround" };
        public static readonly string[] WorkerVariants = { "MCU_am_Stand_Idle_01", "MCU_am_Stand_Idle_03_LookAround" };

        // An old person's standing loop: one of OldBases the project has, by the person's number; null when there is none. A heavy man's: BigBases.
        public static string OldBase(uint who) => PickOf(OldBases, who, 41);
        public static string BigBase(uint who) => PickOf(BigBases, who, 43);

        static string PickOf(string[] set, uint who, int salt)
        {
            int n = 0;
            foreach (var c in set) if (HumanoidBody.Clip(c) != null) n++;
            if (n == 0) return null;
            int pick = System.Math.Min(n - 1, (int)(IdleRoles.Unit(who, salt) * n));
            foreach (var c in set) if (HumanoidBody.Clip(c) != null && pick-- == 0) return c;
            return null;
        }

        // The role's extra fidgets: only the clips the body can play (the list a role shows is all playable: the smoke section idlelife checks every name).
        public static void AddVariants(IdleRole role, List<string> into)
        {
            var extra = role == IdleRole.CivilMan ? ManVariants : role == IdleRole.CivilWoman ? WomanVariants : role == IdleRole.Worker ? WorkerVariants : null;
            if (extra == null) return;
            foreach (var c in extra) if (HumanoidBody.Clip(c) != null && HumanoidBody.IsListed(c) && !into.Contains(c)) into.Add(c);
        }
    }
}
