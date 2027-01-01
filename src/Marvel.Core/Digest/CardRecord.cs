using System.Text.Json;

namespace Marvel.Core.Digest;

/// <summary>
/// One card in the state digest: nine keys, all present, always in this order.
/// </summary>
/// <param name="Id">The card's <c>object_id</c>.</param>
/// <param name="Card"><c>face.paper.card_id</c> of the <b>current</b> face.</param>
/// <param name="Zone">A <c>DeckType</c> member name, then <c>:id</c> for a declared area, optionally <c>/removed</c>.</param>
/// <param name="Owner">Controlling player, or <c>-1</c> for the scenario.</param>
/// <param name="Index">Position within the zone's ordered list, from 0.</param>
/// <param name="Host">The card this one is attached to, or <c>-1</c>.</param>
/// <param name="FaceUp">Whether the card is face up.</param>
/// <param name="Fields">Named live state. Emitted code-point ordered.</param>
/// <remarks>
/// The key order is fixed by <c>docs/state-digest-v4.md</c> and is not
/// alphabetical — it is the table order. An empty <see cref="Fields"/> means
/// the card registers none, not that its zone was skipped.
/// </remarks>
public sealed record CardRecord(
    int Id,
    string Card,
    string Zone,
    int Owner,
    int Index,
    int Host,
    bool FaceUp,
    IReadOnlyDictionary<string, long> Fields)
{
    /// <summary>The temporary identity, or null for the printed identity.</summary>
    public EffectiveProfileRecord? Profile { get; init; }
    internal void WriteTo(Utf8JsonWriter writer)
    {
        writer.WriteStartObject();
        writer.WriteNumber("id", Id);
        writer.WriteString("card", Card);
        writer.WriteString("zone", Zone);
        writer.WriteNumber("owner", Owner);
        writer.WriteNumber("index", Index);
        writer.WriteNumber("host", Host);
        writer.WriteBoolean("face_up", FaceUp);
        writer.WritePropertyName("profile");
        if (Profile is null) writer.WriteNullValue();
        else Profile.WriteTo(writer);

        writer.WriteStartObject("fields");

        // Ordinal -- by code point, which is what the format specifies. A
        // culture-aware comparison would put `t_GENIUS` and `toughness` in the
        // other order on some machines and the same on others, which is the
        // worst possible failure mode for a byte comparison.
        foreach (var field in Fields.OrderBy(f => f.Key, StringComparer.Ordinal))
        {
            writer.WriteNumber(field.Key, field.Value);
        }

        writer.WriteEndObject();
        writer.WriteEndObject();
    }
}
