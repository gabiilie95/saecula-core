using UnityEngine;

namespace Ancient.Rts
{
    // A body that only stands, sits or lies in a room (BuildingInterior.Life.cs) costs nothing while the founder is far from it: its graph is stopped and the component is off (no Update, no LateUpdate), and the bones
    // stay as the last frame left them. Parked it is still drawn and still posed; woken it carries on from where it was.
    public partial class HumanoidBody
    {
        bool parked;
        public bool Parked => parked;

        // Has the body nothing half played? (no action at all, or a looped pose at its full weight): only then can it be stopped without leaving a limb in the air or a pose half eased in.
        public bool Settled
        {
            get
            {
                if (!AnyAction) return true;
                return fullCh != null && fullCh.Active && fullCh.loop && fullCh.weight >= 0.99f && (upperCh == null || !upperCh.Active);
            }
        }

        // Stops the body (`on`) or sets it going again. False when it cannot be stopped yet (it is in the middle of a movement, or an idle variant is being eased out): ask again a moment later.
        public bool Park(bool on)
        {
            if (on == parked) return true;
            if (on)
            {
                if (!graph.IsValid()) return false;
                if (idlePlaying && fullCh != null && fullCh.Active && !fullCh.loop) EaseOutIdle(0.2f);          // (one of the idle variants a body plays now and then: eased out at once, not waited for; a pose, which is a loop, is left alone)
                if (!Settled) return false;
                graph.Stop();
                enabled = false;
                parked = true;
                return true;
            }
            parked = false;
            enabled = true;
            if (graph.IsValid()) graph.Play();
            return true;
        }
    }
}
