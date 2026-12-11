namespace Ancient.Rts
{
    public partial class HumanoidBody
    {
        public float blendMul = 1f;          // set by the leader's controller: the share of the real speed the loops are picked by (a sprint's skill bonus and scale leave the stride's mix, not its cadence)
        float blendMulSm = 1f;
    }
}
