namespace Ancient.Data
{
    // One price: food, wood, stone and gold together (what a building, a soldier, a tech, an age step or a move asks, and what a team's stores hold). Plain arithmetic and the
    // affordability rule, with no engine in it (checked by the pure-logic suite, area `costbundle`). The JSON keys of the defs (`food`, `wood`, `stone`, `gold`, `costFood` ...)
    // and the saves still hold the four numbers apart: a def's `Cost` makes the bundle from them. The made goods (planks, tools) are a separate count (Team.GoodsCost).
    public struct CostBundle
    {
        public float food, wood, stone, gold;

        public CostBundle(float food, float wood, float stone, float gold) { this.food = food; this.wood = wood; this.stone = stone; this.gold = gold; }

        public static readonly CostBundle Zero = default(CostBundle);

        public bool Any => food > 0f || wood > 0f || stone > 0f || gold > 0f;
        public float Total => food + wood + stone + gold;
        // The price weighted by how scarce each resource is (gold is the bottleneck of every soak): the measure the defence-versus-army rule uses.
        public float Weighted => 0.5f * food + wood + 1.5f * stone + 2f * gold;

        // Whether `stock` holds at least this much of every resource.
        public bool CoveredBy(CostBundle stock) => stock.food >= food && stock.wood >= wood && stock.gold >= gold && stock.stone >= stone;

        public float Of(ResType t) => t == ResType.Food ? food : t == ResType.Wood ? wood : t == ResType.Gold ? gold : stone;

        public static CostBundle Only(ResType t, float amount)
        {
            var b = default(CostBundle);
            switch (t)
            {
                case ResType.Food: b.food = amount; break;
                case ResType.Wood: b.wood = amount; break;
                case ResType.Gold: b.gold = amount; break;
                default: b.stone = amount; break;
            }
            return b;
        }

        public static CostBundle operator +(CostBundle a, CostBundle b) => new CostBundle(a.food + b.food, a.wood + b.wood, a.stone + b.stone, a.gold + b.gold);
        public static CostBundle operator -(CostBundle a, CostBundle b) => new CostBundle(a.food - b.food, a.wood - b.wood, a.stone - b.stone, a.gold - b.gold);
        public static CostBundle operator *(CostBundle a, float k) => new CostBundle(a.food * k, a.wood * k, a.stone * k, a.gold * k);
        public static bool operator ==(CostBundle a, CostBundle b) => a.food == b.food && a.wood == b.wood && a.stone == b.stone && a.gold == b.gold;
        public static bool operator !=(CostBundle a, CostBundle b) => !(a == b);
        public override bool Equals(object o) => o is CostBundle b && this == b;
        public override int GetHashCode() => food.GetHashCode() ^ (wood.GetHashCode() << 1) ^ (stone.GetHashCode() << 2) ^ (gold.GetHashCode() << 3);

        // What a part of it is: each resource through `f`, in the stores' own order.
        public CostBundle Map(System.Func<float, float> f) => new CostBundle(f(food), f(wood), f(stone), f(gold));

        public override string ToString()
        {
            string s = "";
            void Add(float n, string what) { if (n > 0f) s += (s.Length > 0 ? ", " : "") + $"{n:0} {what}"; }
            Add(food, "food"); Add(wood, "wood"); Add(stone, "stone"); Add(gold, "gold");
            return s;
        }
    }
}
