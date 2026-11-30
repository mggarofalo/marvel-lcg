using Marvel.Session;
using Marvel.View;
using Xunit;

namespace Marvel.Server.Tests;

public sealed class SeatAuthorityTests
{
    private static readonly string Owner = new('a', 64);
    private static readonly string Invited = new('b', 64);
    private static readonly string Guest = new('c', 64);
    private static readonly StoredEntryReceipt Receipt = new(new('d', 64), new('e', 64), "nonce", "ciphertext", "tag");

    [Fact]
    public void OpeningRecordsTheOwnerAndEachInvitationDurably()
    {
        TableSeats seats = Opened();

        Assert.Equal(
            [
                new StoredAuthority(Owner, [0], Owner: true, Invitation: false, Receipt),
                new StoredAuthority(Invited, [1], Owner: false, Invitation: true),
            ],
            seats.Stored(players: 2), new StoredAuthorityComparer());
    }

    [Fact]
    public void AttachReplacesTheInvitationWithAnAttachedSeatOfTheSameScope()
    {
        var entry = Receipt with { Verifier = new('f', 64) };
        TableSeats attached = Opened().Attach(Invited, Guest, entry);

        Assert.False(attached.Seats.ContainsKey(Invited));
        SeatAuthority guest = attached.Seats[Guest];
        Assert.Equal(SeatStanding.Attached, guest.Standing);
        Assert.False(guest.Owner);
        Assert.Same(entry, guest.Entry);
        Assert.True(guest.Scope.Includes(1));
        Assert.False(guest.Scope.Includes(0));
    }

    [Fact]
    public void LeavingRevokesOnlyTheGuestAndKeepsItsEntryReceipt()
    {
        var entry = Receipt with { Verifier = new('f', 64) };
        TableSeats left = Opened().Attach(Invited, Guest, entry).Leave(Guest);

        Assert.Equal(SeatStanding.Revoked, left.Seats[Guest].Standing);
        Assert.False(left.Seats[Guest].Grants);
        Assert.Same(entry, left.Seats[Guest].Entry);
        Assert.True(left.Seats[Owner].Grants);
        StoredAuthority stored = Assert.Single(left.Stored(2), item => item.Verifier == Guest);
        Assert.True(stored.Revoked);
        Assert.False(stored.Invitation);
    }

    [Fact]
    public void RetiringRevokesEveryCapabilityAndWithdrawsEveryInvitation()
    {
        List<StoredAuthority> retired = Opened().Retire().Stored(2);

        StoredAuthority owner = Assert.Single(retired);
        Assert.Equal(Owner, owner.Verifier);
        Assert.True(owner.Revoked);
        Assert.True(owner.Owner);
    }

    [Fact]
    public void RetiringAfterAGuestLeftKeepsItsRevocation()
    {
        List<StoredAuthority> retired = Opened().Attach(Invited, Guest, Receipt with { Verifier = new('f', 64) })
            .Leave(Guest).Retire().Stored(2);

        Assert.Equal(2, retired.Count);
        Assert.All(retired, item => Assert.True(item.Revoked));
    }

    [Fact]
    public void IllegalTransitionsAreRefused()
    {
        TableSeats seats = Opened();

        Assert.Throws<InvalidOperationException>(() => seats.Leave(Owner));
        Assert.Throws<InvalidOperationException>(() => seats.Leave(Invited));
        Assert.Throws<InvalidOperationException>(() => seats.Attach(Owner, Guest, Receipt));
        Assert.Throws<ArgumentException>(() => TableSeats.Open(Owner, SeatAuthority.Invitation(Scope(0)), []));
    }

    [Theory]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, true)]
    public void AStoredInvitationThatOwnsHoldsAClaimOrIsRevokedIsRefused(bool owner, bool entry, bool revoked)
    {
        var stored = new StoredAuthority(Invited, [1], owner, Invitation: true, entry ? Receipt : null, revoked);

        Assert.Throws<SessionSaveException>(() => SeatAuthority.Restored(stored));
    }

    [Fact]
    public void DurableSeatsRestoreToTheSameStanding()
    {
        TableSeats original = Opened().Attach(Invited, Guest, Receipt with { Verifier = new('f', 64) }).Leave(Guest);

        TableSeats restored = TableSeats.Restored(original.Stored(2));

        Assert.Equal(original.Stored(2), restored.Stored(2), new StoredAuthorityComparer());
        Assert.Equal(SeatStanding.Revoked, restored.Seats[Guest].Standing);
        Assert.Equal(SeatStanding.Attached, restored.Seats[Owner].Standing);
    }

    private static ViewScope Scope(int seat) => new RestrictedVisibilityPolicy(seat).Authorize(null, 2);

    private static TableSeats Opened() =>
        TableSeats.Open(Owner, SeatAuthority.Opener(Scope(0), Receipt), [(Invited, Scope(1))]);

    private sealed class StoredAuthorityComparer : IEqualityComparer<StoredAuthority>
    {
        public bool Equals(StoredAuthority? x, StoredAuthority? y) =>
            x is not null && y is not null && x.Verifier == y.Verifier && x.Seats.SequenceEqual(y.Seats)
            && x.Owner == y.Owner && x.Invitation == y.Invitation && Equals(x.Entry, y.Entry) && x.Revoked == y.Revoked;

        public int GetHashCode(StoredAuthority obj) => obj.Verifier.GetHashCode(StringComparison.Ordinal);
    }
}
