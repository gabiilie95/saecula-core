// What the dialogue rules ask a game (its skills, bag, purse, flags, quests and standing) and how an answer's effects reach it.
// Each game implements it once over its own systems. Engine-free.
namespace Saecula.Core.Dialogue
{
    public interface ITalkWorld
    {
        int Stat(CheckStat stat, string key);                       // the stat's value now (a skill's level); -1 when the game has no such stat
        string StatName(CheckStat stat, string key);                // the name a check shows ("Talk")
        string ItemName(string key);                                // the name an item need shows when greyed
        int Items(string key);
        int Coins { get; }
        bool Flag(string key);
        int Quest(string key);                                      // the quest's stage (0 = not started)
        string FactionName(string faction);                         // the name a standing need shows ("the crossroads collegium")
        int Regard(string faction);
        int Fear(string faction);
        void Apply(TalkEffect e);                                   // do one effect (TalkRules.Take calls it in order)
    }
}
