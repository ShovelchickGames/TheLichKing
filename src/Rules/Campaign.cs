// 261203_code
// 261130_documentation

namespace TheLichKing.Rules;

/// <summary>Which opponent is being fought, as the battles go by.</summary>
/// <param name="opponents">How many opponents there are.</param>
/// <param name="rules">What follows each battle.</param>
internal sealed class Campaign(int opponents, CampaignRules rules)
{
    /// <summary>The current opponent, counting from zero.</summary>
    public int Opponent { get; private set; }

    /// <summary>Whether the battle's end leads on to a further opponent.</summary>
    /// <param name="winner">Who won.</param>
    public bool HasNextBattle(Side winner) => After(winner) > Opponent;

    /// <summary>Moves to whoever is fought after this battle.</summary>
    /// <param name="winner">Who won.</param>
    public void Finish(Side winner) => Opponent = After(winner);

    private int After(Side winner)
    {
        CampaignStep step = winner != Side.Player ? rules.AfterLoss
            : Opponent + 1 < opponents ? rules.AfterWin
            : rules.AfterFinalWin;
        return step switch
        {
            CampaignStep.Next => Opponent + 1,
            CampaignStep.Repeat => Opponent,
            _ => 0,
        };
    }
}
