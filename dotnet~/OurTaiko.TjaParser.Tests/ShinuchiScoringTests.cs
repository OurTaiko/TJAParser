using OurTaiko;
using Xunit;

namespace OurTaiko.Tests;

public class ShinuchiScoringTests
{
    static TaikoChart Parse(string body, string course = "Oni", string metadata = "")
        => TjaParser.Parse("BPM:120\nCOURSE:" + course + "\n" + metadata + "\n#START\n" + body + "\n#END", course);
    static ShinuchiScoring Score(string body, string course = "Oni", string metadata = "")
        => ShinuchiScoring.Of(Parse(body, course, metadata));

    [Theory]
    [InlineData("1110,", "", 333340, 1000020)]
    [InlineData("1111,", "", 250000, 1000000)]
    // Oni, two notes and a three-second roll: k = 45, H = 51, A = 5100.
    [InlineData("1000,\n5000,\n0080,\n1000,", "", 497450, 1000000)]
    [InlineData("1234,\n5008,\n7008,\n9008,", "BALLOON:20,2", 248830, 1000020)]
    [InlineData("0000,", "", 1000000, 1000000)]
    public void GoodPointsAndKiwamiFollowTheFormula(string body, string metadata, int good, int kiwami)
    {
        var score = Score(body, metadata: metadata);
        Assert.Equal(good, score.GoodPoints);
        Assert.Equal(kiwami, score.KiwamiThreshold);
    }

    [Fact]
    public void OkPointsAreHalfTheGoodPoints()
    {
        Assert.Equal(166670, Score("1110,").OkPoints);
        Assert.Equal(248720, Score("1000,\n5000,\n0080,\n1000,").OkPoints);
        Assert.Equal(500000, Score("0000,").OkPoints);
    }

    [Theory]
    [InlineData("Easy", 998900)]
    [InlineData("Normal", 998700)]
    [InlineData("Hard", 998300)]
    [InlineData("Oni", 997500)]
    [InlineData("Edit", 997500)]
    [InlineData("Ura", 997500)]
    [InlineData("4", 997500)]
    public void RollBudgetUsesTheCourseRate(string course, int good)
    {
        var score = Score("1000,\n5008,", course);
        Assert.Equal(good, score.GoodPoints);
        Assert.Equal(1000000, score.KiwamiThreshold);
    }

    [Fact]
    public void AllRollsAreSummedBeforeTheSingleFloorAndCeiling()
    {
        string roll = "58" + new string('0', 94) + ",\n";
        Assert.Equal(999800, Score("1000,\n" + roll + roll).GoodPoints);
        Assert.Equal(996700, Score("1000,\n5000,\n0080,", metadata: "BPM:180").GoodPoints);
    }

    [Theory]
    [InlineData("1110,\n7008,", 332670, 1000010)]
    [InlineData("1110,\n9008,", 332670, 1000010)]
    [InlineData("111G,\n5008,", 249380, 1000020)]
    [InlineData("111F,\n5008,", 332500, 1000000)]
    [InlineData("111C,\n5008,", 332500, 1000000)]
    [InlineData("1110,\n5000,", 332200, 1000000)]
    [InlineData("1110,\n5\n#MEASURE 3/4\n008,", 332640, 1000020)]
    public void SpecialNotesAndToleratedSyntaxUseOneFormula(string body, int good, int kiwami)
    {
        var score = Score(body, metadata: "BALLOON:20");
        Assert.Equal(good, score.GoodPoints);
        Assert.Equal(kiwami, score.KiwamiThreshold);
    }

    // A balloon counts its hits up to what a drumroll of its length reserves, ceil(9 × floor(c × t) / 8):
    // 1.5 seconds is 25 hits at Oni, 11 at Easy.
    [Theory]
    [InlineData("Oni", 24, 24)]
    [InlineData("Oni", 25, 25)]
    [InlineData("Oni", 26, 25)]
    [InlineData("Oni", 999, 25)]
    [InlineData("Edit", 999, 25)]
    [InlineData("Hard", 999, 17)]
    [InlineData("Normal", 999, 13)]
    [InlineData("Easy", 999, 11)]
    public void BalloonCountsAtMostWhatARollOfItsLengthReserves(string course, int hits, long counted)
    {
        Assert.Equal((TjaFraction)1500000, Parse("1000,\n7008,", course, "BALLOON:" + hits).Notes[1].ScoreDuration);
        Assert.Equal(counted, Score("1000,\n7008,", course, "BALLOON:" + hits).BalloonHits);
        Assert.Equal(counted, Score("1000,\n9008,", course, "BALLOON:" + hits).BalloonHits);
    }

    [Fact]
    public void BalloonsAreCappedOneByOne()
    {
        // 25 + 3, not min(999 + 3, 50).
        var score = Score("1000,\n7008,\n7008,", metadata: "BALLOON:999,3");
        Assert.Equal(28, score.BalloonHits);
        Assert.Equal(default, score.RollMicroseconds);
    }

    // The official per-note points after the official game began capping balloons (PC/Xbox
    // Ver. 1.3.1.0): before, the uncapped budget gave 980, 1320 and 1480.
    [Theory]
    [InlineData("Edit", 943, 1050000, 1060, new[] { 766, 4275000 })]
    [InlineData("Oni", 681, 0, 1460, new[] { 20, 2025000, 999, 4725000 })]
    [InlineData("Oni", 611, 5109099, 1610, new[] { 25, 2586207, 25, 1923075, 821, 2333331, 2, 480000, 7, 656250 })]
    public void OfficialPointsWithCappedBalloons(string course, int notes, int rollMicroseconds, int good, int[] balloons)
    {
        var chart = new TaikoChart { Course = course };
        for (int i = 0; i < notes; i++) chart.Notes.Add(new ChartNote { Kind = NoteKind.Don });
        if (rollMicroseconds > 0) chart.Notes.Add(new ChartNote { Kind = NoteKind.Roll, ScoreDuration = rollMicroseconds });
        for (int i = 0; i < balloons.Length; i += 2)
            chart.Notes.Add(new ChartNote { Kind = NoteKind.Balloon, BalloonHits = balloons[i], ScoreDuration = balloons[i + 1] });
        Assert.Equal(good, ShinuchiScoring.Of(chart).GoodPoints);
    }

    [Fact]
    public void KadonIsJudgedAndAdLibAndMinesAreNot()
    {
        Assert.Equal(4, Score("111G,").JudgeableNotes);
        Assert.Equal(3, Score("111F,").JudgeableNotes);
        Assert.Equal(3, Score("111C,").JudgeableNotes);
        Assert.Equal(Score("1000,").GoodPoints, Score("1F00,").GoodPoints);
        Assert.Equal(Score("1000,").KiwamiThreshold, Score("1C00,").KiwamiThreshold);
    }

    [Theory]
    [InlineData("p1")]
    [InlineData("p2")]
    public void PlayerBlocksUseTheSameFormula(string side)
    {
        const string text = "BPM:120\nCOURSE:Oni\n#START P1\n1110,\n5008,\n#END\n#START P2\n1110,\n5008,\n#END";
        var score = ShinuchiScoring.Of(TjaParser.Parse(text, "Oni", side));
        Assert.Equal(332500, score.GoodPoints);
        Assert.Equal(1000000, score.KiwamiThreshold);
    }

    [Fact]
    public void CommonAndMasterRoutesSupplyTheBudget()
    {
        var score = Score("1000,\n5008,\n#BRANCHSTART p,50,80\n#N\n1111,\n#E\n7008,\n#M\n1100,\n5008,\n9008,\n#BRANCHEND", metadata: "BALLOONMAS:20");
        Assert.Equal(3, score.JudgeableNotes);
        Assert.Equal(new[] { 5, 1, 3 }, score.RouteNotes);
        Assert.Equal(20, score.BalloonHits);
        Assert.Equal((TjaFraction)3000000, score.RollMicroseconds);
        Assert.Equal(330970, score.GoodPoints);
        Assert.Equal(1000010, score.KiwamiThreshold);
    }

    [Fact]
    public void MissingMasterUsesTheRouteDrawnInItsPlace()
    {
        var score = Score("1000,\n#BRANCHSTART p,50,80\n#N\n1000,\n#E\n1100,\n5008,\n#BRANCHEND");
        Assert.Equal(3, score.JudgeableNotes);
        Assert.Equal(new[] { 2, 3, 3 }, score.RouteNotes);
        Assert.Equal(332500, score.GoodPoints);
    }

    [Theory]
    [InlineData(9999, 50, 1000000)]
    [InlineData(10000, 10, 1000020)]
    [InlineData(10001, 10, 1000120)]
    public void ExhaustedBudgetStillAwardsAtLeastTenPerGood(int hits, int good, int kiwami)
    {
        // A balloon a thousand seconds long reserves more than the hits asked.
        var score = Score("1100,\n7\n#DELAY 1000\n008,", metadata: "BALLOON:" + hits);
        Assert.Equal(good, score.GoodPoints);
        Assert.Equal(kiwami, score.KiwamiThreshold);
    }

    [Theory]
    [InlineData("0000,", 1000000)]
    [InlineData("7\n#DELAY 1000\n008,", 1000100)]
    public void NoJudgedNotesKeepsMillionPointGood(string body, int kiwami)
    {
        var score = Score(body, metadata: "BALLOON:10001");
        Assert.Equal(1000000, score.GoodPoints);
        Assert.Equal(kiwami, score.KiwamiThreshold);
    }

    [Fact]
    public void HugeBalloonBudgetsDoNotOverflowBeforeThresholdSaturation()
    {
        const string longest = "\n#DELAY 200000000\n008,";
        var score = Score("1000,\n7" + longest + "\n9" + longest, metadata: "BALLOON:2147483647,2147483647");
        Assert.Equal(4294967294L, score.BalloonHits);
        Assert.Equal(10, score.GoodPoints);
        Assert.Equal(int.MaxValue, score.KiwamiThreshold);
    }

    [Fact]
    public void NegativeRequirementsAndReversedRollsCannotSubtractFromBudget()
    {
        var score = Score("1000,\n5\n#DELAY -3\n008,\n7008,\n7\n#DELAY -3\n008,", metadata: "BALLOON:-5,5");
        Assert.Equal(0, score.BalloonHits);
        Assert.Equal(default, score.RollMicroseconds);
        Assert.Equal(1000000, score.GoodPoints);
    }

    [Fact]
    public void ConstructedChartsUseTheirExplicitDurations()
    {
        var chart = new TaikoChart();
        chart.Notes.Add(new ChartNote { Kind = NoteKind.Don });
        chart.Notes.Add(new ChartNote { Kind = NoteKind.Roll, ScoreDuration = 1500000 });
        Assert.Equal(997500, ShinuchiScoring.Of(chart).GoodPoints);
    }

    [Fact]
    public void OnlyTheRequestedCourseContributes()
    {
        const string text = "BPM:120\nCOURSE:Easy\n#START\n1110,\n#END\nCOURSE:Oni\n#START\n1110,\n5008,\n#END";
        Assert.Equal(333340, ShinuchiScoring.Of(TjaParser.Parse(text, "Easy")).GoodPoints);
        Assert.Equal(332500, ShinuchiScoring.Of(TjaParser.Parse(text, "Oni")).GoodPoints);
    }

    [Fact]
    public void ScoringIsNotPartOfTheContentHash()
    {
        var chart = Parse("1000,\n5008,");
        string before = ChartCanonical.Write(chart);
        _ = ShinuchiScoring.Of(chart);
        Assert.Equal(before, ChartCanonical.Write(chart));
    }

    [Fact]
    public void UnsupportedCourseIsRefused()
        => Assert.Throws<ArgumentException>(() => ShinuchiScoring.Of(new TaikoChart { Course = "Tower" }));
}
