using System.Collections.Generic;
using Ancient.Core;
using Ancient.Data;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // TownsFolk MoCap 02 (Morro Motion, bought by the owner 2026-11-08, Unity Asset Store EULA; docs/plans/townsfolk-wiring-findings.md): five single strokes of the villagers' trades cut from the pack's mocap
    // takes (tools/blender/townsfolk_trim_export.py; Assets/ThirdParty/MorroMotion). They replace the stroke a villager makes at a trade: the woodcutter's chop, the miner's pick, the builder's and the smith's hammer.
    // The tool in the hand is the game's own (BodyVisuals), held the way the clip holds it: a two-handed tool lies along the line from one fist to the other (HumanoidBody.PoseTool), a hammer sits in the right
    // fist's grip; the strike time of the job is the clip's contact (the head's speed fallen to a quarter after its peak: the smoke section `townsfolk` measures it for every clip).
    // The clips are read from their folder the first time one is asked for (HumanoidBody.Clip), like the UAL2 file. ANCIENT_TOWNSFOLK=0 switches all of it off; ANCIENT_TOWNSFOLK_CHOP / _MINE / _BUILD / _SMITH = 0 or 1
    // switches one trade (unset: the default below, on only where the clip is plainly better than the stroke it replaces). The founder's hand-work blows are not touched. Animation is local: nothing here is saved or sent.
    public static class TownsfolkClips
    {
        public enum Job { Chop, Mine, Build, Smith, Kneel, Dig, Stone, Armour }
        public const string Folder = "MorroMotion/Animations";
        public static bool On = Switches.Raw("ANCIENT_TOWNSFOLK") != "0";

        // The work set (job workers-tf: carpenters on the floor, diggers, stonecutters, smiths at the forge, armourers; 26 more clips in their own folder, read only when asked for).
        // ANCIENT_TF_WORK=1 on, =0 off; unset: on in play, off in a batch run (tests and pictures ask for it by name). Off keeps the strokes above and the keyed ones.
        public const string WorkFolder = "MorroMotion/Work";
        public static bool WorkOn = Switches.Raw("ANCIENT_TF_WORK") == "1" || (Switches.Raw("ANCIENT_TF_WORK") != "0" && !Application.isBatchMode);
        public static readonly string[] WorkNames =
        {
            "Townsfolk_Carpenter_Floor_01", "Townsfolk_Carpenter_Floor_02", "Townsfolk_Carpenter_Floor_03_Loop", "Townsfolk_Carpenter_Floor_04_Loop", "Townsfolk_Carpenter_Crouch", "Townsfolk_Carpenter_02", "Townsfolk_Carpenter_03",
            "Townsfolk_Carpenter_01_Loop_01", "Townsfolk_Carpenter_01_Loop_03", "Townsfolk_Shoveling_02", "Townsfolk_Shoveling_03", "Townsfolk_Shoveling_04", "Townsfolk_Shoveling_Heavy_01", "Townsfolk_Shoveling_Heavy_02",
            "Townsfolk_Shoveling_Finish_01", "Townsfolk_Shoveling_Finish_02", "Townsfolk_Stonecutter_02", "Townsfolk_Stonecutter_03", "Townsfolk_Stonecutter_04", "Townsfolk_Blacksmith_Forge_01", "Townsfolk_Blacksmith_Forge_02",
            "Townsfolk_Blacksmith_Forge_03", "Townsfolk_Blacksmith_Forge_04", "Townsfolk_Armoursmith_01", "Townsfolk_Armoursmith_02", "Townsfolk_Armoursmith_03",
        };
        static HashSet<string> workSet;
        public static bool HasWork(string clipName)
        {
            if (!On || !WorkOn) return false;
            if (workSet == null) workSet = new HashSet<string>(WorkNames);
            return workSet.Contains(clipName);
        }
        static bool workLoaded;
        public static void EnsureWork()
        {
            if (workLoaded) return;
            workLoaded = true;
            using (CoreWatch.Watch("load the Townsfolk work animations", 100)) HumanoidBody.AddClips(WorkFolder);
        }

        // The default of each trade: see the findings doc for what each was judged on.
        static readonly bool[] Default = { true, true, false, true, true, true, true, true };                // (the builder's carpenter clip is a small tap at the height of the head: not better than the keyed hammer, so off until the owner asks)
        static readonly string[] JobEnv = { "ANCIENT_TOWNSFOLK_CHOP", "ANCIENT_TOWNSFOLK_MINE", "ANCIENT_TOWNSFOLK_BUILD", "ANCIENT_TOWNSFOLK_SMITH", null, null, null, null };          // (the work set's four jobs follow ANCIENT_TF_WORK)
        static bool[] jobs;
        static bool[] Jobs
        {
            get
            {
                if (jobs != null) return jobs;
                jobs = new bool[Default.Length];
                for (int i = 0; i < jobs.Length; i++) { string e = JobEnv[i] == null ? null : Switches.Raw(JobEnv[i]); jobs[i] = e == "1" || (e != "0" && Default[i]); }
                return jobs;
            }
        }
        public static bool JobOn(Job j) => On && Jobs[(int)j] && ((int)j < 4 || WorkOn);
        public static void SetJob(Job j, bool on) { Jobs[(int)j] = on; }

        // One clip: which trade and stroke it serves, where it strikes (a fraction of the clip), how the tool sits.
        public sealed class Take
        {
            public string clip;
            public Job job;
            public HumanoidBody.Work work;
            public float blow;                          // the strike, a fraction of the clip (measured: smoke `townsfolk`)
            public bool twoHands;                       // an axe or a pick: the tool lies along the line between the fists, the left fist stays on the shaft
            public Quaternion turn = Quaternion.identity;   // a one-handed tool: its turn from the grip read off the fingers (HumanoidBody.WorkGrip)
            public Vector3 seed, seedFemale;            // where the head is at the blow in the body's own frame at scale 1 (measured on each build: the smoke section `townsfolk` prints it); the aim is fitted from it, nothing is learnt
            public int variant;                         // the number the learnt strikes are kept under
            public bool isWork;                         // one of the work set (WorkNames): only while ANCIENT_TF_WORK is on
            public WeaponKind? tool;                    // the tool this clip holds, when it is not the kind's own (a shovel, a rock hammer, tongs in the LEFT fist, a bellows)
            public Vector3? strikeAt;                   // the tool's striking part in its own frame (the tool's tip), when it is not the keyed one's
            public HumanoidBody.WorkInfo Info(HumanoidBody.WorkInfo keyed) => new HumanoidBody.WorkInfo { clip = clip, blow = blow, quick = 0f, leftGrip = twoHands ? keyed.leftGrip : float.NaN, strike = strikeAt ?? keyed.strike, seed = seed };
        }

        static Take T(string clip, Job job, HumanoidBody.Work work, float blow, bool two, Vector3 seed, Vector3 seedFemale, int variant) =>
            new Take { clip = clip, job = job, work = work, blow = blow, twoHands = two, seed = seed, seedFemale = seedFemale, variant = variant };

        public static readonly Take[] Takes =
        {
            T("Townsfolk_Woodcutter_04", Job.Chop, HumanoidBody.Work.Chop, 0.500f, true, new Vector3(0.15f, 1.08f, 1.11f), new Vector3(-0.16f, 0.94f, 1.05f), 1),
            T("Townsfolk_Miner_03", Job.Mine, HumanoidBody.Work.Mine, 0.373f, true, new Vector3(0.11f, 0.76f, 1.24f), new Vector3(-0.26f, 0.55f, 1.08f), 2),
            T("Townsfolk_Carpenter_01_Loop_02", Job.Build, HumanoidBody.Work.Hammer, 0.319f, false, new Vector3(-0.02f, 1.50f, 0.47f), new Vector3(-0.08f, 1.42f, 0.49f), 3),
            T("Townsfolk_Blacksmith_02", Job.Smith, HumanoidBody.Work.Hammer, 0.330f, false, new Vector3(0.06f, 1.00f, 0.68f), new Vector3(-0.01f, 0.89f, 0.64f), 4),
            T("Townsfolk_Blacksmith_01", Job.Smith, HumanoidBody.Work.Hammer, 0.684f, false, new Vector3(-0.07f, 1.17f, 0.72f), new Vector3(-0.13f, 1.08f, 0.68f), 5),
        };

        // The work set (job workers-tf): the numbers are measured by the smoke section `workerstf` (the head at the blow, in the body's frame at scale 1; it prints the lines to paste).
        static Take W(string clip, Job job, HumanoidBody.Work work, WeaponKind? tool, bool two, Vector3? strikeAt, float blow, Vector3 seed, Vector3 seedFemale, int variant) =>
            new Take { clip = clip, job = job, work = work, blow = blow, twoHands = two, tool = tool, strikeAt = strikeAt, seed = seed, seedFemale = seedFemale, variant = variant, isWork = true };
        static readonly Vector3 ShovelTip = new Vector3(0f, 0f, 1.12f), HammerHead = new Vector3(0f, 0f, 0.28f), TongsTip = new Vector3(0f, 0f, 0.58f), NozzleTip = new Vector3(0f, 0f, 0.5f);
        public static readonly Take[] WorkTakes =
        {
            W("Townsfolk_Carpenter_Floor_01", Job.Kneel, HumanoidBody.Work.Hammer, null, false, null, 0.790f, new Vector3(0.22f, 0.09f, 1.11f), new Vector3(0.18f, 0.04f, 1.05f), 10),
            W("Townsfolk_Carpenter_Floor_02", Job.Kneel, HumanoidBody.Work.Hammer, null, false, null, 0.816f, new Vector3(0.13f, 0.08f, 1.06f), new Vector3(0.08f, 0.05f, 0.99f), 11),
            W("Townsfolk_Carpenter_Floor_03_Loop", Job.Kneel, HumanoidBody.Work.Hammer, null, false, null, 0.595f, new Vector3(0.20f, -0.02f, 1.17f), new Vector3(0.15f, -0.05f, 1.07f), 12),
            W("Townsfolk_Carpenter_Floor_04_Loop", Job.Kneel, HumanoidBody.Work.Hammer, null, false, null, 0.914f, new Vector3(-0.07f, 0.19f, 0.56f), new Vector3(-0.13f, 0.16f, 0.54f), 13),
            W("Townsfolk_Carpenter_Crouch", Job.Kneel, HumanoidBody.Work.Hammer, null, false, null, 0.906f, new Vector3(0.02f, 0.80f, 0.58f), new Vector3(-0.04f, 0.74f, 0.58f), 14),
            W("Townsfolk_Carpenter_02", Job.Kneel, HumanoidBody.Work.Hammer, null, false, null, 0.739f, new Vector3(-0.06f, 1.39f, 0.32f), new Vector3(-0.12f, 1.32f, 0.34f), 15),
            W("Townsfolk_Carpenter_03", Job.Kneel, HumanoidBody.Work.Hammer, null, false, null, 0.292f, new Vector3(-0.20f, 1.60f, 0.43f), new Vector3(-0.25f, 1.52f, 0.41f), 16),
            W("Townsfolk_Carpenter_01_Loop_01", Job.Kneel, HumanoidBody.Work.Hammer, null, false, null, 0.841f, new Vector3(-0.06f, 1.52f, 0.37f), new Vector3(-0.11f, 1.46f, 0.39f), 17),
            W("Townsfolk_Carpenter_01_Loop_03", Job.Kneel, HumanoidBody.Work.Hammer, null, false, null, 0.500f, new Vector3(-0.05f, 1.49f, 0.35f), new Vector3(-0.10f, 1.43f, 0.37f), 18),
            W("Townsfolk_Shoveling_02", Job.Dig, HumanoidBody.Work.Mine, WeaponKind.Shovel, true, ShovelTip, 0.047f, new Vector3(0.26f, 0.51f, 0.40f), new Vector3(0.16f, 0.47f, 0.38f), 19),
            W("Townsfolk_Shoveling_03", Job.Dig, HumanoidBody.Work.Mine, WeaponKind.Shovel, true, ShovelTip, 0.199f, new Vector3(0.14f, 0.52f, 0.91f), new Vector3(0.04f, 0.55f, 0.90f), 20),
            W("Townsfolk_Shoveling_04", Job.Dig, HumanoidBody.Work.Mine, WeaponKind.Shovel, true, ShovelTip, 0.424f, new Vector3(-0.66f, 0.76f, 0.96f), new Vector3(-0.82f, 0.71f, 0.80f), 21),
            W("Townsfolk_Shoveling_Heavy_01", Job.Dig, HumanoidBody.Work.Mine, WeaponKind.Shovel, true, ShovelTip, 0.507f, new Vector3(1.12f, 1.13f, 1.06f), new Vector3(1.04f, 1.17f, 1.01f), 22),
            W("Townsfolk_Shoveling_Heavy_02", Job.Dig, HumanoidBody.Work.Mine, WeaponKind.Shovel, true, ShovelTip, 0.481f, new Vector3(0.96f, 1.01f, 0.72f), new Vector3(0.89f, 1.07f, 0.75f), 23),
            W("Townsfolk_Shoveling_Finish_01", Job.Dig, HumanoidBody.Work.Mine, WeaponKind.Shovel, true, ShovelTip, 0.044f, new Vector3(0.49f, 0.55f, 0.71f), new Vector3(0.35f, 0.47f, 0.69f), 24),
            W("Townsfolk_Shoveling_Finish_02", Job.Dig, HumanoidBody.Work.Mine, WeaponKind.Shovel, true, ShovelTip, 0.826f, new Vector3(0.59f, 0.29f, 0.86f), new Vector3(0.49f, 0.24f, 0.77f), 25),
            W("Townsfolk_Stonecutter_02", Job.Stone, HumanoidBody.Work.Mine, WeaponKind.RockHammer, false, HammerHead, 0.433f, new Vector3(-0.09f, 0.93f, 0.45f), new Vector3(-0.15f, 0.86f, 0.44f), 26),
            W("Townsfolk_Stonecutter_03", Job.Stone, HumanoidBody.Work.Mine, WeaponKind.RockHammer, false, HammerHead, 0.895f, new Vector3(0.49f, 0.97f, 0.32f), new Vector3(0.42f, 0.93f, 0.35f), 27),
            W("Townsfolk_Stonecutter_04", Job.Stone, HumanoidBody.Work.Mine, WeaponKind.RockHammer, false, HammerHead, 0.792f, new Vector3(-0.08f, 1.00f, 0.24f), new Vector3(-0.14f, 0.95f, 0.25f), 28),
            W("Townsfolk_Blacksmith_Forge_01", Job.Smith, HumanoidBody.Work.Hammer, WeaponKind.Tongs, false, TongsTip, 0.362f, new Vector3(-0.88f, 0.82f, 0.39f), new Vector3(-0.87f, 0.82f, 0.43f), 29),
            W("Townsfolk_Blacksmith_Forge_02", Job.Smith, HumanoidBody.Work.Hammer, WeaponKind.Tongs, false, TongsTip, 0.167f, new Vector3(-1.05f, 1.06f, 0.33f), new Vector3(-1.01f, 1.01f, 0.40f), 30),
            W("Townsfolk_Blacksmith_Forge_03", Job.Smith, HumanoidBody.Work.Hammer, WeaponKind.Tongs, false, TongsTip, 0.920f, new Vector3(-0.96f, 0.91f, 0.33f), new Vector3(-0.92f, 0.88f, 0.40f), 31),
            W("Townsfolk_Blacksmith_Forge_04", Job.Smith, HumanoidBody.Work.Hammer, WeaponKind.Bellows, false, NozzleTip, 0.202f, new Vector3(-0.64f, 0.77f, -0.71f), new Vector3(-0.56f, 0.68f, -0.76f), 32),
            W("Townsfolk_Armoursmith_01", Job.Armour, HumanoidBody.Work.Hammer, null, false, null, 0.500f, new Vector3(0.09f, 1.27f, 0.21f), new Vector3(0.03f, 1.23f, 0.22f), 33),
            W("Townsfolk_Armoursmith_02", Job.Armour, HumanoidBody.Work.Hammer, null, false, null, 0.611f, new Vector3(-0.08f, 1.22f, 0.33f), new Vector3(-0.14f, 1.14f, 0.33f), 34),
            W("Townsfolk_Armoursmith_03", Job.Armour, HumanoidBody.Work.Hammer, null, false, null, 0.729f, new Vector3(-0.15f, 1.56f, 0.30f), new Vector3(-0.20f, 1.48f, 0.28f), 35),
        };

        static HashSet<string> inFolder;
        public static bool Has(string clipName)
        {
            if (!On) return false;
            if (HasWork(clipName)) return true;
            if (inFolder == null) { inFolder = new HashSet<string>(); foreach (var t in Takes) inFolder.Add(t.clip); }
            return inFolder.Contains(clipName);
        }

        public static bool Loaded { get; private set; }
        public static int Loads { get; private set; }

        // Reads the folder into the lookup of HumanoidBody.Clip once (the first time one of its clips is asked for).
        public static void Ensure()
        {
            if (Loaded) return;
            Loaded = true;
            Loads++;
            using (CoreWatch.Watch("load the Townsfolk animations", 60)) HumanoidBody.AddClips(Folder);
            if (WorkOn) EnsureWork();
        }

        // The trade a stroke belongs to: a chop, a pick, or a hammer for the builder or the smith (a hammer with no trade is the old stroke).
        public static bool JobFor(HumanoidBody.Work w, int trade, out Job job)
        {
            job = Job.Chop;
            if (w == HumanoidBody.Work.Chop) job = Job.Chop;
            else if (w == HumanoidBody.Work.Mine && trade == (int)Ancient.Combat.TownTrade.Digger) job = Job.Dig;
            else if (w == HumanoidBody.Work.Mine && trade == (int)Ancient.Combat.TownTrade.Mason) job = Job.Stone;
            else if (w == HumanoidBody.Work.Mine) job = Job.Mine;
            else if (w == HumanoidBody.Work.Hammer && trade == 1) job = Job.Build;
            else if (w == HumanoidBody.Work.Hammer && trade == 2) job = Job.Smith;
            else if (w == HumanoidBody.Work.Hammer && trade == (int)Ancient.Combat.TownTrade.Kneeler) job = Job.Kneel;
            else if (w == HumanoidBody.Work.Hammer && trade == (int)Ancient.Combat.TownTrade.Armourer) job = Job.Armour;
            else if (w == HumanoidBody.Work.Mine && trade == (int)Ancient.Combat.TownTrade.Digger) job = Job.Dig;
            else if (w == HumanoidBody.Work.Mine && trade == (int)Ancient.Combat.TownTrade.Mason) job = Job.Stone;
            else return false;
            return true;
        }

        // The buildings whose crafters are smiths (the Armourer, the forges, the bloomery and the Smithy Row).
        public static bool IsSmithy(string buildingKey) => buildingKey == "blacksmith" || buildingKey == "toolsmith" || buildingKey == "smithyrow" || buildingKey == "bloomery" || buildingKey == "goldsmith" || buildingKey == "armory";

        // The clip for a villager's stroke at a trade: one of the trade's, by his number (so he keeps his own, and the same man has the same on every machine).
        public static Take Pick(HumanoidBody.Work w, int trade, uint who)
        {
            if (!On || !JobFor(w, trade, out var job) || !JobOn(job)) return null;
            int n = 0;
            foreach (var t in Takes) if (t.job == job) n++;
            if (WorkOn) foreach (var t in WorkTakes) if (t.job == job) n++;
            if (n == 0) return null;
            int k = (int)(who % (uint)n);
            foreach (var t in Takes) if (t.job == job && k-- == 0) return t;
            if (WorkOn) foreach (var t in WorkTakes) if (t.job == job && k-- == 0) return t;
            return null;
        }

        public static IEnumerable<string> ClipNames() { foreach (var t in Takes) yield return t.clip; }
        public static IEnumerable<Take> AllTakes() { foreach (var t in Takes) yield return t; foreach (var t in WorkTakes) yield return t; }

#if UNITY_EDITOR
        internal static void ForgetForTests()
        {
            var names = new List<string>(ClipNames());
            HumanoidBody.ForgetClips(names);
            Loaded = false;
            Loads = 0;
        }
#endif
    }
}
