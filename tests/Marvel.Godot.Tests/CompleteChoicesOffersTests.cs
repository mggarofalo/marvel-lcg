using Xunit;

namespace Marvel.Godot.Tests;

public sealed class CompleteChoicesOffersTests
{
    [Fact]
    public void TheAcceptedNextDecisionTakesPrecedenceOverResume()
    {
        var offers = new CompleteChoicesOffers<string>();
        offers.PresentResume("resume");
        offers.PresentAccepted("Spider-Sense for Stampede", "accepted");

        Assert.Equal(("Spider-Sense for Stampede", "accepted"), offers.Current);
    }

    [Fact]
    public void ClearingTheAcceptedDecisionRestoresTheSetAsideChoice()
    {
        var offers = new CompleteChoicesOffers<string>();
        offers.PresentResume("resume");
        offers.PresentAccepted("Next decision", "accepted");
        offers.ClearAccepted();

        Assert.Equal((CompleteChoicesOffers<string>.ResumeHeading, "resume"), offers.Current);
    }

    [Fact]
    public void ClearingResumeKeepsTheAcceptedDecision()
    {
        var offers = new CompleteChoicesOffers<string>();
        offers.PresentAccepted("Next decision", "accepted");
        offers.PresentResume("resume");
        offers.ClearResume();

        Assert.Equal(("Next decision", "accepted"), offers.Current);
        offers.ClearAccepted();
        Assert.Null(offers.Current);
    }
}
