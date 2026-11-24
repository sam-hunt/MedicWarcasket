using Xunit;

namespace MedicWarcasket.Tests;

// The shot's second dose (ShotExtension.Dosed), the one rule a compat root's hediff is raised
// by; the values are the More Injuries root's (1.6/Mods/MoreInjuries/Patches/ShotEpinephrine.xml).
// The hediff lookups and the cast need a game and are left to the in-game check.
public class ShotExtensionTests
{
    private const float Dose = 0.75f;
    private const float Cap = 0.95f;

    [Fact]
    public void Dosed_AddsTheDoseBelowTheCap()
    {
        Assert.Equal(0.75f, ShotExtension.Dosed(0f, Dose, Cap), 3);
        Assert.Equal(0.85f, ShotExtension.Dosed(0.1f, Dose, Cap), 3);
    }

    [Fact]
    public void Dosed_StopsAtTheCap()
    {
        Assert.Equal(Cap, ShotExtension.Dosed(0.5f, Dose, Cap), 3);
        Assert.Equal(Cap, ShotExtension.Dosed(0.94f, Dose, Cap), 3);
    }

    [Fact]
    public void Dosed_NeverLowersAPatientAlreadyAtOrAboveTheCap()
    {
        Assert.Equal(Cap, ShotExtension.Dosed(Cap, Dose, Cap), 3);
        Assert.Equal(1.8f, ShotExtension.Dosed(1.8f, Dose, Cap), 3);
    }

    [Fact]
    public void Dosed_IgnoresANegativeDose()
    {
        Assert.Equal(0.4f, ShotExtension.Dosed(0.4f, -1f, Cap), 3);
    }
}
