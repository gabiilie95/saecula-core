using UnityEngine;

namespace Ancient.Rts
{
    // For the picture runs and tests: the name of the clip the action channels play now (allocates; never called in play).
    public partial class HumanoidBody
    {
        public string DevClipNow
        {
            get
            {
                var s = "-";
                foreach (var ch in new[] { fullCh, upperCh })
                {
                    if (ch == null || !ch.Active || ch.weight <= 0.01f) continue;
                    foreach (var kv in ch.index) if (kv.Value == ch.current / 2) { s = (s == "-" ? "" : s + "+") + kv.Key + (ch.phased ? "(phased " + ch.pT.ToString("0.00") + ")" : "") + (ch.pHold ? "(held)" : ""); break; }
                }
                return s;
            }
        }
    }
}
