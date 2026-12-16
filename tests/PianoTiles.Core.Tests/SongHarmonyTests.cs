using PianoTiles.Core.Entities;
using Xunit;

namespace PianoTiles.Core.Tests;

/// <summary>Kiểm thử hoà âm nền theo bài nhạc (nhạc đệm khớp bài của màn).</summary>
public class SongHarmonyTests
{
    [Fact]
    [Trait("TC", "TC-77")]
    public void Harmony_PicksChordThatContainsTheMelodyOfEachBar()
    {
        // Twinkle mặc định (mọi nốt 1 phách): ô 0 = 0,0,7,7 → C; ô 1 = 9,9,7,5 → F; ô 2 = 5,4,4,2 → hợp âm chứa 4/2.
        var harmony = new SongHarmony(Song.Twinkle);

        Assert.Equal("C", harmony.ChordOfBar(0).Name);
        Assert.Equal("F", harmony.ChordOfBar(1).Name);
        foreach (int note in new[] { 0, 0, 7, 7 })
        {
            Assert.True(harmony.ChordOfBar(0).Contains(note));
        }
    }

    [Fact]
    [Trait("TC", "TC-78")]
    public void Harmony_BarIds_GroupNotesByBarAndContinueAcrossLoops()
    {
        var song = new Song("s", new[] { 0, 4, 7, 4 }); // 4 phách = đúng 1 ô nhịp

        var harmony = new SongHarmony(song);

        Assert.Equal(1, harmony.BarCount);
        Assert.Equal(0, harmony.BarIdAt(0));
        Assert.Equal(0, harmony.BarIdAt(3));
        Assert.Equal(1, harmony.BarIdAt(4));   // sang vòng lặp mới → ô nhịp mới
        Assert.Equal(2, harmony.BarIdAt(8));
        Assert.Equal(harmony.ChordAt(0), harmony.ChordAt(4)); // vòng lặp dùng lại hợp âm của bài
        Assert.Equal(0, harmony.BarIdAt(-4) + 1);             // chỉ số âm lặp vòng, không ném lỗi
    }

    [Fact]
    [Trait("TC", "TC-79")]
    public void Harmony_BarWithoutNoteStart_KeepsPreviousChord_AndRejectsNullSong()
    {
        // Nốt dài 8 phách: ô nhịp 1 không có nốt nào bắt đầu → giữ hợp âm cũ, không văng.
        var song = new Song("s", new[] { 7, 7 }, lanes: new[] { 0, 1 }, beats: new[] { 8f, 1f });

        var harmony = new SongHarmony(song);

        Assert.Equal(harmony.ChordOfBar(0), harmony.ChordOfBar(1));
        Assert.True(harmony.ChordOfBar(0).Contains(7));
        Assert.Throws<ArgumentNullException>(() => new SongHarmony(null!));
    }

    [Fact]
    [Trait("TC", "TC-80")]
    public void Chord_Parse_ReadsLeadSheetNames()
    {
        Assert.Equal(new Chord("C", 0, false), Chord.Parse("C"));
        Assert.Equal(new Chord("Am", 9, true), Chord.Parse("Am"));
        Assert.Equal(new Chord("F#m", 6, true), Chord.Parse("F#m"));
        Assert.Equal(new Chord("Bb", 10, false), Chord.Parse("Bb"));
        Assert.Equal(new Chord("Cb", 11, false), Chord.Parse("Cb")); // giáng của C vòng về B

        Assert.True(Chord.Parse("G").Contains(11) && Chord.Parse("G").Contains(14)); // B, D (mọi quãng tám)
        foreach (string bad in new[] { "", "H", "c", "Cmaj7", "C##", "Am7" })
        {
            Assert.False(Chord.TryParse(bad, out _));
        }

        Assert.Throws<ArgumentException>(() => Chord.Parse("X"));
    }

    [Fact]
    [Trait("TC", "TC-81")]
    public void Harmony_UsesWrittenChords_ChangingExactlyAtMarkedNotes()
    {
        // Phần đệm viết sẵn: C ở nốt 0, G ở nốt 2, giữ G ở nốt 3; khác với kết quả tự chọn theo giai điệu.
        var song = new Song("s", new[] { 0, 4, 2, 5 }, chords: new[] { "C", null, "G", null });

        var harmony = new SongHarmony(song);

        Assert.True(harmony.IsWrittenInSong);
        Assert.Equal(2, harmony.BarCount);
        Assert.Equal(new[] { 0, 0, 1, 1 }, Enumerable.Range(0, 4).Select(harmony.BarIdAt));
        Assert.Equal("C", harmony.ChordAt(1).Name);
        Assert.Equal("G", harmony.ChordAt(3).Name);
        Assert.Equal(2, harmony.BarIdAt(4));          // vòng lặp mới → đoạn mới, lại là C
        Assert.Equal("C", harmony.ChordAt(4).Name);
        Assert.Equal(0.75f, harmony.ChordToneRatio(), 3); // F (5) không thuộc G
        Assert.False(new SongHarmony(Song.Twinkle).IsWrittenInSong); // bài không có đệm → tự chọn
    }

    [Fact]
    [Trait("TC", "TC-82")]
    public void Song_RejectsInvalidChordData()
    {
        int[] notes = { 0, 2 };
        Assert.Throws<ArgumentException>(() => new Song("s", notes, chords: new[] { "C" }));
        Assert.Throws<ArgumentException>(() => new Song("s", notes, chords: new[] { "C", "Q" }));
        Assert.Throws<ArgumentException>(() => new Song("s", notes, chords: new string?[] { null, "C" }));
        Assert.Throws<ArgumentException>(() => new Song("s", notes, chords: new[] { " ", "C" }));

        var ok = new Song("s", notes, chords: new[] { "Dm", "" }); // chuỗi rỗng = giữ hợp âm
        Assert.True(ok.HasChords);
        Assert.Equal("Dm", ok.ChordChangeAt(0)?.Name);
        Assert.Null(ok.ChordChangeAt(1));
        Assert.Null(new Song("s", notes).ChordChangeAt(0));
    }
}
