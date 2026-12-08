using PianoTiles.Core.Entities;

namespace PianoTiles.Core.Rules;

/// <summary>Tính điểm và combo. Bất biến: Score ≥ 0, Combo ≥ 0.</summary>
public sealed class ScoreCalculator
{
    private readonly int _comboStep;

    public ScoreCalculator(int comboStep)
    {
        if (comboStep <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(comboStep), comboStep, "comboStep must be > 0.");
        }

        _comboStep = comboStep;
    }

    public int Score { get; private set; }
    public int Combo { get; private set; }
    public int BestCombo { get; private set; }

    /// <summary>R5: điểm ô = BasePoints × (1 + Combo / ComboStep); sau đó Combo tăng 1.</summary>
    public int RegisterHit(Tile tile)
    {
        ArgumentNullException.ThrowIfNull(tile);
        int multiplier = 1 + (Combo / _comboStep);
        int points = tile.BasePoints * multiplier;
        Score += points;
        Combo++;
        if (Combo > BestCombo)
        {
            BestCombo = Combo;
        }

        return points;
    }

    public void ResetCombo() => Combo = 0;

    internal void Restore(int score, int combo)
    {
        if (score < 0 || combo < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(score), "Score and combo must be >= 0.");
        }

        Score = score;
        Combo = combo;
        BestCombo = Math.Max(BestCombo, combo);
    }
}
