namespace Ancient.Rts
{
    // L0 of the animation pipeline (docs/plans/anim-diagnosis-2026-11-23.md, 4.2): every locomotion loop carries a CONTRACT: its natural pace (m/s at body scale 1, the planted feet's travel), the band it may be played
    // in (a loop is never stretched past MaxStretch of its pace, or squeezed under MinStretch of it) and the trunk tilt it carries (degrees from upright, the hips-to-neck line, the worst of the cycle). The numbers are
    // MEASURED on the game's figure (smoke section mocapmeasure, 2026-11-24); MocapSet.Loops and the mocap rings read their paces from here, so there is one table. `PlayedTo` is the pace (m/s at scale 1) the code asks
    // the loop for at most; a row over its band is LEGACY (the eight-way rings give way to the sprint late) and is listed, not hidden: LocoContractChecks fails when a row is over its band without the flag and when the
    // number of flagged rows grows. Pure data (no engine), so the check runs in the pure-logic suite.
    public static class LocoContract
    {
        public const float MaxStretch = 1.25f, MinStretch = 0.7f, TiltMax = 25f;          // TiltMax: the smoke line of playprofile_moveblows (the limit is 20, HumanoidBody.TrunkLimitDeg)

        public struct Row
        {
            public string name, family;
            public float pace;                  // natural pace, m/s at scale 1
            public float tilt;                  // the worst trunk tilt of the cycle, degrees
            public float playedTo;              // the highest pace the code plays it at (0: not above its natural pace)
            public bool legacy;                 // played past its band: the gap the pipeline still owes
        }
        static Row R(string name, string family, float pace, float tilt, float playedTo = 0f, bool legacy = false) => new Row { name = name, family = family, pace = pace, tilt = tilt, playedTo = playedTo, legacy = legacy };

        // The mocap rings' paces, in the order F, FR, R, BR, B, BL, L, FL (HumanoidBody.MocapSet.RingSet).
        public static readonly float[] RingWalkPace = { 1.20f, 1.13f, 1.11f, 0.98f, 0.97f, 1.08f, 0.95f, 1.14f };
        public static readonly float[] RingJogPace = { 3.31f, 3.20f, 3.12f, 2.68f, 2.35f, 2.66f, 2.93f, 3.15f };
        static readonly float[] RingWalkTilt = { 9f, 9f, 9f, 8f, 8f, 8f, 10f, 9f }, RingJogTilt = { 17f, 14f, 16f, 12f, 11f, 12f, 17f, 14f };
        public const float RingWalkTop = 1.9f, RingJogTop = 4.2f;          // the paces the walk ring and the jog ring are played up to (RingSet.walkPace, maxSpeed)

        public static readonly Row[] Rows = Build();
        static Row[] Build()
        {
            var l = new System.Collections.Generic.List<Row>
            {
                R("MOB1_Walk_F_Loop_IPC", "civil walk", 1.27f, 9f),                                   // (the walk's pace is 1.27, not the measured 1.20: MocapSet.Loops notes why)
                R("MOB1_Jog_F_Loop_IPC", "civil jog", 3.31f, 17f, 3.31f * 1.45f, true),             // (a crowd's run is played up to JogStretch 1.45 of it before the sprint comes in: HumanoidBody.Gait)
                R("MOB1_Run_F_Loop_IPC", "civil run", 6.00f, 19f),
                R("KBS_Walk_F_001_IP", "sword walk", 1.41f, 17f),
                R("KBS_Run_F_001_IP", "sword run", 4.13f, 23f),
            };
            string[] dirs = { "F", "FR", "R", "BR", "B", "BL", "L", "FL" };
            for (int i = 0; i < 8; i++)
            {
                string d = dirs[i] + (dirs[i] == "BR" || dirs[i] == "BL" ? "_BkPd" : "");
                l.Add(R("MOB1_Walk_" + d + "_Loop_IPC", "ring walk", RingWalkPace[i], RingWalkTilt[i], RingWalkTop, RingWalkTop > RingWalkPace[i] * MaxStretch));
                if (i > 0) l.Add(R("MOB1_Jog_" + d + "_Loop_IPC", "ring jog", RingJogPace[i], RingJogTilt[i], RingJogTop, RingJogTop > RingJogPace[i] * MaxStretch));
            }
            return l.ToArray();
        }

        public static bool Find(string name, out Row row) { foreach (var r in Rows) if (r.name == name) { row = r; return true; } row = default; return false; }
        public static float Pace(string name) { Find(name, out var r); return r.pace; }
        // The most a loop may be played at (m/s at scale 1) and the least.
        public static float TopPace(in Row r) => r.pace * MaxStretch;
        public static float BottomPace(in Row r) => r.pace * MinStretch;
    }
}
