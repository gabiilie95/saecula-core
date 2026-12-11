namespace Ancient.Rts
{
    public partial class HumanoidBody
    {
        // The action in this layer has been cut or has run out and is only fading away (its weight going to 0, the next clip already taking over): not "playing" for the job audit.
        public bool ActionEnding(bool fullBody)
        {
            var ch = fullBody ? fullCh : upperCh;
            if (ch == null || !ch.Active || ch.hold) return false;
            float fadeOut = ch.idle ? IdleFade : ch.work ? WorkFade : FadeOut;
            return ch.left <= fadeOut;
        }
        public float SmoothSpeed => smoothSpeed;          // (the pace the legs are blended by, m/s)
        // How much of the legs' mix is the run or the sprint (0: a walk or standing), for the tests and the job audit (Dev/SmokeTestRunner.JobClips.cs).
        public float RunShare
        {
            get
            {
                if (loops == null || stanceLoops == null) return 0f;
                float w = 0f;
                var seen = new System.Collections.Generic.HashSet<int>();
                for (int s = 0; s < Stances; s++)
                    for (int slot = 2; slot <= 3; slot++) { int i = stanceLoops[s, slot]; if (seen.Add(i)) w += loops[i].weight; }
                return w;
            }
        }
    }
}
