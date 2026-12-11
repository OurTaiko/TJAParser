// tjaparser-reference <out-dir> [extra.tja …]: writes the corpus files into <out-dir> and
// <out-dir>/expected.tsv, one line per block: file, course, side, then the block's hash and its
// details, or "error". A file the library refuses whole has one line: file, "-", "-", "refused".
//
// The details are what is read from a block beyond its canonical text (which the hash covers):
//   good,ok,kiwami,N,route notes ×3,B,T | each note's moji | each long note's ScoreDuration
// with fractions written numerator/denominator. A parser in another language (TJAParser-Rust)
// passes when it writes the same lines for the same files.
using System.Text;
using OurTaiko;
using OurTaiko.Corpus;

string dir = args[0];
Directory.CreateDirectory(dir);
var files = new List<(string Name, string Text)>();
for (int seed = 0; seed < 120; seed++) files.Add(($"clean-{seed}.tja", ChartCorpus.Generate(seed, 12 + seed % 20, messy: false)));
for (int seed = 0; seed < 120; seed++) files.Add(($"messy-{seed}.tja", ChartCorpus.Generate(1000 + seed, 12 + seed % 20, messy: true)));
for (int seed = 0; seed < 400; seed++)
    files.Add(($"mutated-{seed}.tja", ChartCorpus.Mutate(ChartCorpus.Generate(2000 + seed % 80, 10, messy: seed % 2 == 1), seed)));
for (int i = 1; i < args.Length; i++) files.Add(($"extra-{i}.tja", File.ReadAllText(args[i], new UTF8Encoding(false))));

var expected = new StringBuilder();
foreach (var (name, text) in files)
{
    File.WriteAllText(Path.Combine(dir, name), text, new UTF8Encoding(false));
    try
    {
        foreach (var block in ChartHash.OfFile(text))
        {
            expected.Append(name).Append('\t').Append(block.Course).Append('\t').Append(block.Side).Append('\t');
            if (block.Hash == null) { expected.Append("error\n"); continue; }
            expected.Append(block.Hash).Append('\t').Append(Details(block.Chart)).Append('\n');
        }
    }
    catch (FormatException) { expected.Append(name).Append("\t-\t-\trefused\n"); }
}
File.WriteAllText(Path.Combine(dir, "expected.tsv"), expected.ToString());
Console.WriteLine($"{files.Count} files, algorithm {ChartHash.Prefix}");

static string Details(TaikoChart chart)
{
    var s = ShinuchiScoring.Of(chart);
    var text = new StringBuilder();
    text.Append(s.GoodPoints).Append(',').Append(s.OkPoints).Append(',').Append(s.KiwamiThreshold).Append(',').Append(s.JudgeableNotes);
    foreach (int notes in s.RouteNotes) text.Append(',').Append(notes);
    text.Append(',').Append(s.BalloonHits).Append(',').Append(s.RollMicroseconds).Append('|');
    text.Append(string.Join(",", chart.Notes.Select(note => note.Moji))).Append('|');
    text.Append(string.Join(",", chart.Notes.Where(note => note.IsLong).Select(note => note.ScoreDuration.ToString())));
    return text.ToString();
}
