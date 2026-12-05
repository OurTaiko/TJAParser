using OurTaiko;
using Xunit;

namespace OurTaiko.Tests;

// Pinned hashes. A failure here means the hash changed for every stored chart: either revert
// the change, or bump ChartCanonical.Version, re-pin these and have the servers recompute.
public class KnownVectorTests
{
    [Fact]
    public void OneMeasureOfDonKa()
    {
        var blocks = ChartHash.OfFile("BPM:120\nCOURSE:Oni\n#START\n1020,\n#END\n");
        Assert.Equal("v3:1c54646c7d9358babfad6b5485ab63f988907668c34ea6276f0ab59273c83193", Assert.Single(blocks).Hash);
    }

    [Fact]
    public void Donkama2000()
    {
        var hashes = Tja.Hashes(Tja.Fixture("Donkama2000.tja"));
        Assert.Equal("v3:01d70d82e98f41c2bd486444511e852260e2bc5bdb4b635a75137593e0177403", hashes["Easy/single"]);
        Assert.Equal("v3:69334a873eed2981f1a077d68a9eaac432de26fbb68a9b24a92b2750c0dfeacb", hashes["Normal/single"]);
        Assert.Equal("v3:13be96597d7c89dedac9d4253631e3a11e2d21de297de15ea9659c1fcd79f6b4", hashes["Hard/single"]);
        Assert.Equal("v3:cb3c79e2b8dc46b7fa6b4c8f20b1b2c2b2906a9960710dea27882a75ebc62b41", hashes["Oni/single"]);
    }
}
