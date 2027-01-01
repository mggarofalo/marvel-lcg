using Marvel.View;

namespace Marvel.Protocol;

/// <summary>Validates published declared-area references without interpreting card rules.</summary>
public static class DeclaredAreaContract
{
    private static bool IsDeclaredZone(string? zone) => zone is "DeclaredDeck" or "DeclaredDiscardPile" or "DeclaredPile";

    /// <summary>Requires unique ids, reciprocal pairs, and that areas and declarations name each other.</summary>
    public static bool IsValid(WorldDescriptor world)
    {
        if (world.DeclaredAreas is null) return false;
        if (world.Areas is null) return world.DeclaredAreas.Count == 0;
        var declared = world.DeclaredAreas;
        return WellFormed(declared)
            && declared.All(area => Paired(declared, area) && Made(world, area))
            && world.Areas.All(area => area is null || Named(declared, area));
    }

    private static bool WellFormed(IReadOnlyList<DeclaredAreaDescriptor> declared) =>
        declared.All(area => area is not null && !string.IsNullOrEmpty(area.Id) && !string.IsNullOrEmpty(area.Name)
            && Zone(area.Kind) is not null)
        && declared.Select(area => area.Id).Distinct(StringComparer.Ordinal).Count() == declared.Count;

    private static bool Named(IReadOnlyList<DeclaredAreaDescriptor> declared, AreaDescriptor area) =>
        area.DeclaredId is null
            ? !IsDeclaredZone(area.Zone)
            : declared.Any(item => item.Id == area.DeclaredId && item.Area == area.Id);

    private static string? Zone(string? kind) => kind switch
    {
        DeclaredAreaDescriptor.Deck => "DeclaredDeck",
        DeclaredAreaDescriptor.DiscardPile => "DeclaredDiscardPile",
        DeclaredAreaDescriptor.Pile => "DeclaredPile",
        _ => null,
    };

    private static bool Paired(IReadOnlyList<DeclaredAreaDescriptor> declared, DeclaredAreaDescriptor area)
    {
        if (area.PairedWith is null) return area.Kind != DeclaredAreaDescriptor.DiscardPile;
        var other = declared.FirstOrDefault(item => item.Id == area.PairedWith);
        return other is not null && other.PairedWith == area.Id && other.Owner == area.Owner
            && (area.Kind, other.Kind) is (DeclaredAreaDescriptor.Deck, DeclaredAreaDescriptor.DiscardPile)
                or (DeclaredAreaDescriptor.DiscardPile, DeclaredAreaDescriptor.Deck);
    }

    private static bool Made(WorldDescriptor world, DeclaredAreaDescriptor area)
    {
        if (area.Area is not { } id) return true;
        var matches = world.Areas.Where(item => item is not null && item.Id == id).ToArray();
        return matches.Length == 1 && matches[0].DeclaredId == area.Id && matches[0].Owner == area.Owner
            && matches[0].Zone == Zone(area.Kind) && matches[0].Host == -1;
    }
}
