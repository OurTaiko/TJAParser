using OurTaiko;
using Xunit;

namespace OurTaiko.Tests;

// #JPOSSCROLL moves in time order (JudgeShift.Link) and where they put the judge (JudgeShift.At).
public class JudgeShiftTests
{
    static List<ChartJudgeMove> Moves(string body) =>
        TjaParser.Parse("TITLE:Jpos\nBPM:120\nCOURSE:Oni\n#START\n" + body + "\n#END").JudgeMoves;

    [Fact]
    public void AMoveTheNextInterruptsArrivesByThenWithItsWholeDistance()
    {
        // 1 s by 100 across and 40 down; at 0.5 s the next, 0.5 s back by 20.
        var moves = Moves("#JPOSSCROLL 1 100+40i 1\n1\n#JPOSSCROLL 0.5 -20 1\n000,");
        Assert.Equal((0.0, 500.0, 100.0, 40.0), (moves[0].Time, moves[0].Duration, moves[0].MoveX, moves[0].MoveY));
        Assert.Equal((100.0, 40.0), (moves[1].FromX, moves[1].FromY));
        Assert.Equal((75.0, 30.0), JudgeShift.At(moves, 0.25));
        Assert.Equal((150.0, 60.0), JudgeShift.At(moves, 0.5));
        Assert.Equal((135.0, 60.0), JudgeShift.At(moves, 0.75));
        Assert.Equal((120.0, 60.0), JudgeShift.At(moves, 5));
        Assert.Equal(150, JudgeShift.MaxAcross(moves));
    }

    [Fact]
    public void AMoveThatHasItsTimeIsLeftAsWritten()
    {
        var moves = Moves("#JPOSSCROLL 0.5 100 1\n1\n#JPOSSCROLL 0.5 -100 1\n000,");
        Assert.Equal((500.0, 100.0), (moves[0].Duration, moves[0].MoveX));
        Assert.Equal(100.0, moves[1].FromX);
        Assert.Equal((0.0, 0.0), JudgeShift.At(moves, 1));
    }

    // Issue OurTaikoPlay#190: moves written longer than the gap to the next no longer lose distance.
    [Fact]
    public void InterruptedMovesAddUpToWhatIsWritten()
    {
        // Sixteenths of 125 ms; each move is written for two of them and the next comes after one.
        var moves = Moves("#JPOSSCROLL 0.25 360 1\n1\n#JPOSSCROLL 0.25 90 1\n1\n#JPOSSCROLL 0.25 -360 1\n1\n#JPOSSCROLL 0.25 -90 1\n1000000000000,");
        Assert.Equal(new[] { 125.0, 125.0, 125.0, 250.0 }, moves.Select(m => m.Duration));
        Assert.Equal(new[] { 0.0, 360.0, 450.0, 90.0 }, moves.Select(m => m.FromX));
        Assert.Equal((0.0, 0.0), JudgeShift.At(moves, 2));
    }

    [Fact]
    public void TwoMovesAtOneTimeBothCount()
    {
        var moves = Moves("#JPOSSCROLL 1 100 1\n#JPOSSCROLL 1 30 1\n1,");
        Assert.Equal((0.0, 100.0), (moves[0].Duration, moves[0].MoveX));
        Assert.Equal((150.0, 0.0), JudgeShift.At(moves, 0));
        Assert.Equal((195.0, 0.0), JudgeShift.At(moves, 1));
    }
}
