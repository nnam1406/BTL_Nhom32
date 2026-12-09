using PianoTiles.Core.Entities;
using PianoTiles.Core.Interfaces;

namespace PianoTiles.Core.AI;

/// <summary>Chọn Strategy sinh ô theo cấu hình màn chơi: Pattern → Beatmap → Random.</summary>
public static class SpawnStrategyFactory
{
    public static ISpawnStrategy Create(LevelConfig level, Song? song = null)
    {
        ArgumentNullException.ThrowIfNull(level);
        if (level.SpawnPattern is { Length: > 0 } pattern)
        {
            return new PatternSpawnStrategy(pattern);
        }

        if (song is { HasBeatmap: true } && !string.IsNullOrWhiteSpace(level.SongId))
        {
            Random random = level.Seed.HasValue ? new Random(level.Seed.Value) : new Random();
            var picker = new TileKindPicker(random, level.GoldenChance, level.SlowChance, level.ShieldChance, level.ExtraTileChances);
            return new BeatmapSpawnStrategy(song, picker);
        }

        return new RandomSpawnStrategy(
            level.Seed,
            level.GoldenChance,
            slowChance: level.SlowChance,
            shieldChance: level.ShieldChance,
            extraChances: level.ExtraTileChances);
    }
}
