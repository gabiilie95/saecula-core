using System.Collections.Generic;
using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The owner's animation downloads of 2026-11-11 for everyday life (docs/plans/anim-everyday-findings.md): Mixamo packs from his account (Locomotion, Female Basic Locomotion, Farming, Male Injured,
    // Male Drunk, Gestures Basic) and six more actions of the UAL2 Source he bought (a second small export, AnimationLibrary2_Unity_Idles.fbx: tools/blender/ual2_trim_export.py). Each pack is a Resources folder
    // of its own beside the other Mixamo clips (Assets/ThirdParty/Mixamo/Resources/Mixamo<Pack>/<name>.fbx, private repository only, see THIRD_PARTY.md), imported as they are (Humanoid, the clip named
    // after its file, height and turning kept in the pose) and read lazily, a folder at a time, the first time one of its clips is asked for by name (`HumanoidBody.Clip`), as GunClips and Ual2Clips do:
    // a game in which nobody is wounded never reads the injured set. Animation is local to a machine: nothing here is saved or sent.
    // The one switch left (default off, for the turn clips; the other packs have no switch since the flip-and-compare switches were retired on 2026-11-24):
    //   ANCIENT_ANIM_TURNS     real turn clips for a turn on the spot (HumanoidBody.TurnClips). DEFAULT OFF: the stepped turn of the loco pass 2 measured better (the standing foot moves 5 to 9 cm
    //                          and pivots 16 to 30 degrees in a quarter turn, faced in 0.4 s; with a clip 28 to 45 cm, 55 to 115 degrees, 0.8 to 1.1 s), so it stays; the clips are there to look at
    public static class EverydayClips
    {
        public static bool Turns = Switches.Bool("ANCIENT_ANIM_TURNS", false, false);          // (off: measured worse than the stepped turn, see the findings)
        public const string Swimming = "Swim_Loop", TreadingWater = "Swim_Tread", SwimmingToEdge = "Swim_ToEdge";

        public enum Pack { Loco, Farm, Injured, Drunk, Gestures, Ual2Idles, Swim }
        static readonly string[] Folders = { "MixamoLoco", "MixamoFarm", "MixamoInjured", "MixamoDrunk", "MixamoGestures", "Quaternius/Animations/AnimationLibrary2_Unity_Idles", "MixamoSwim" };
        public static string FolderOf(Pack pack) => Folders[(int)pack];

        public enum Use { Loop, Whole, Upper }          // a loop of the legs' layer; an action of the whole body; an action of the upper body over the legs

        public struct Info
        {
            public string name; public Pack pack; public Use use; public bool loop;
            public Info(string name, Pack pack, Use use, bool loop = false) { this.name = name; this.pack = pack; this.use = use; this.loop = loop; }
        }

        // Every clip of the folders (the smoke section `animeveryday` checks the import against this table).
        public static readonly Info[] All =
        {
            new Info("LocoF_Idle", Pack.Loco, Use.Loop, true),
            new Info("LocoF_Run", Pack.Loco, Use.Loop, true),
            new Info("LocoF_Walk", Pack.Loco, Use.Loop, true),
            new Info("TurnF_L", Pack.Loco, Use.Whole),
            new Info("TurnF_R", Pack.Loco, Use.Whole),
            new Info("Turn_L", Pack.Loco, Use.Whole),
            new Info("Turn_L90", Pack.Loco, Use.Whole),
            new Info("Turn_R", Pack.Loco, Use.Whole),
            new Info("Turn_R90", Pack.Loco, Use.Whole),
            new Info("Farmer_DigPlant", Pack.Farm, Use.Whole),
            new Info("Farmer_PlantPlant", Pack.Farm, Use.Whole),
            new Info("Farmer_PullPlant", Pack.Farm, Use.Whole),
            new Info("Farmer_PullPlant2", Pack.Farm, Use.Whole),
            new Info("Farmer_Watering", Pack.Farm, Use.Whole),
            new Info("Injured_HurtIdle", Pack.Injured, Use.Whole, true),
            new Info("Injured_Idle", Pack.Injured, Use.Loop, true),
            new Info("Injured_Run", Pack.Injured, Use.Loop, true),
            new Info("Injured_StumbleIdle", Pack.Injured, Use.Whole, true),
            new Info("Injured_Walk", Pack.Injured, Use.Loop, true),
            new Info("Drunk_Idle", Pack.Drunk, Use.Loop, true),
            new Info("Drunk_Idle2", Pack.Drunk, Use.Whole, true),
            new Info("Drunk_Idle3", Pack.Drunk, Use.Whole, true),
            new Info("Drunk_Walk", Pack.Drunk, Use.Loop, true),
            new Info("Gesture_Acknowledging", Pack.Gestures, Use.Upper),
            new Info("Gesture_AngryGesture", Pack.Gestures, Use.Upper),
            new Info("Gesture_AnnoyedHeadShake", Pack.Gestures, Use.Upper),
            new Info("Gesture_BeingCocky", Pack.Gestures, Use.Upper),
            new Info("Gesture_DismissingGesture", Pack.Gestures, Use.Upper),
            new Info("Gesture_HappyHandGesture", Pack.Gestures, Use.Upper),
            new Info("Gesture_HardHeadNod", Pack.Gestures, Use.Upper),
            new Info("Gesture_HeadNodYes", Pack.Gestures, Use.Upper),
            new Info("Gesture_LengthyHeadNod", Pack.Gestures, Use.Upper),
            new Info("Gesture_LookAwayGesture", Pack.Gestures, Use.Upper),
            new Info("Gesture_RelievedSigh", Pack.Gestures, Use.Upper),
            new Info("Gesture_SarcasticHeadNod", Pack.Gestures, Use.Upper),
            new Info("Gesture_ShakingHeadNo", Pack.Gestures, Use.Upper),
            new Info("Gesture_ThoughtfulHeadShake", Pack.Gestures, Use.Upper),
            new Info("Gesture_WeightShift", Pack.Gestures, Use.Whole),
            new Info("Idle_FoldArms_Loop", Pack.Ual2Idles, Use.Whole, true),
            new Info("Swim_Loop", Pack.Swim, Use.Whole, true),          // (whole-body actions for now: whoever wires swimming decides whether they become loops of the legs' layer)
            new Info("Swim_Tread", Pack.Swim, Use.Whole, true),
            new Info("Swim_ToEdge", Pack.Swim, Use.Whole),
        };

        static Dictionary<string, Info> byName;
        static readonly bool[] loaded = new bool[Folders.Length];
        public static int Loads { get; private set; }

        static void Index() { if (byName == null) { byName = new Dictionary<string, Info>(); foreach (var i in All) byName[i.name] = i; } }

        // Is this a clip of one of the folders? The clip lookup asks when a name is not found.
        public static bool Has(string clipName) { Index(); return byName.ContainsKey(clipName); }
        public static bool IsLoop(string clipName) { Index(); return byName.TryGetValue(clipName, out var i) && i.loop; }
        public static bool WholeBody(string clipName) { Index(); return byName.TryGetValue(clipName, out var i) && i.use == Use.Whole; }

        // Reads the clip's folder into the lookup of HumanoidBody.Clip (once a folder).
        public static void Ensure(string clipName)
        {
            Index();
            if (!byName.TryGetValue(clipName, out var i) || loaded[(int)i.pack]) return;
            loaded[(int)i.pack] = true;
            Loads++;
            using (CoreWatch.Watch("load the " + Folders[(int)i.pack] + " animations", 60)) HumanoidBody.AddClips(Folders[(int)i.pack]);
        }
        public static bool Loaded(Pack pack) => loaded[(int)pack];

        // The clips a body can play as actions, for its action layers (listed without loading: a folder is read the first time one of them plays).
        public static void AddActions(List<string> to)
        {
            foreach (var i in All) if (i.use != Use.Loop) to.Add(i.name);
        }

        public static AnimationClip Get(string clipName) => Has(clipName) ? HumanoidBody.Clip(clipName) : null;

#if UNITY_EDITOR
        internal static void ForgetForTests()
        {
            var names = new List<string>();
            foreach (var i in All) names.Add(i.name);
            HumanoidBody.ForgetClips(names);
            for (int k = 0; k < loaded.Length; k++) loaded[k] = false;
            Loads = 0;
        }
#endif
    }
}
