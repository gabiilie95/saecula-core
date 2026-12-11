using UnityEngine;

namespace Ancient.Rts
{
    // What the props of the townspeople's day (Rts/LifeProps.cs) ask of a body: how high its hips stand.
    public partial class HumanoidBody
    {
        // The hips' height in the body's own units, as the figure stands (the props are made for 1.043 m).
        public float StandingHips => standHips > 0f ? standHips : 0.95f;
    }
}
