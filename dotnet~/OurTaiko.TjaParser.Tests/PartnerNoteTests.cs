using OurTaiko;
using Xunit;

namespace OurTaiko.Tests;

// OpenTaiko's A and B (手つなぎ): a big don and a big ka with ChartNote.Partner set. They play as 3 and
// 4; only the game's two-player lanes draw them apart.
public class PartnerNoteTests
{
    static TaikoChart Parse(string body) => TjaParser.Parse("BPM:120\nCOURSE:Oni\n#START\n" + body + "#END\n");

    [Fact]
    public void AAndBAreBigNotesMarkedAsPartners()
    {
        var chart = Parse("1A3B,\n");
        Assert.Equal(new[] { NoteKind.Don, NoteKind.BigDon, NoteKind.BigDon, NoteKind.BigKa }, chart.Notes.Select(n => n.Kind));
        Assert.Equal(new[] { false, true, false, true }, chart.Notes.Select(n => n.Partner));
        Assert.True(chart.Notes[1].IsBigNote);
        Assert.True(chart.Notes[3].IsKa);
        Assert.Equal(0.5, chart.Notes[1].Time);
    }

    [Fact]
    public void APartnerNoteHasTheBigNoteText()
    {
        var notes = Parse("A000B000,\n").Notes;
        Assert.Equal(new[] { NoteMoji.BigDon, NoteMoji.BigKa }, notes.Select(n => n.Moji));
    }

    [Fact]
    public void APartnerNoteEndsAnOpenRollAndIsPlaced()
    {
        var chart = Parse("5000A000,\n");
        Assert.Equal(new[] { NoteKind.Roll, NoteKind.BigDon }, chart.Notes.Select(n => n.Kind));
        Assert.Equal(1.0, chart.Notes[0].EndTime);
        Assert.True(chart.Notes[1].Partner);
    }

    // It plays as the big note it is, so the chart is the same one for scores.
    [Fact]
    public void APartnerNoteHashesAsItsBigNote()
    {
        Assert.Equal(ChartHash.Of(Parse("3040,\n")), ChartHash.Of(Parse("A0B0,\n")));
    }

    [Theory]
    [InlineData("1a,\n")]
    [InlineData("1b,\n")]
    public void LowerCaseIsNotRead(string body)
    {
        Assert.Throws<NotSupportedException>(() => Parse(body));
    }

    [Fact]
    public void ALineOfOnlyPartnerNotesHasNotes()
    {
        var info = SongInfo.Read("TITLE:x\nBPM:120\nCOURSE:Oni\nLEVEL:5\n#START\nA0B0,\n#END\n");
        Assert.True(info.Blocks.Single().HasNotes);
    }

    [Fact]
    public void TheSyntaxReadsThemAsBigNotes()
    {
        var tokens = TjaSyntax.Tokenize("#START\nA0B,\n#END");
        Assert.Equal(new NoteKind?[] { NoteKind.BigDon, NoteKind.BigKa }, tokens.Where(t => t.Kind == TjaSyntaxKind.Note).Select(t => t.Note));
    }
}
