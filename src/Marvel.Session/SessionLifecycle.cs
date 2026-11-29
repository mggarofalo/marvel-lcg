using System.Text.Json.Serialization;

namespace Marvel.Session;

/// <summary>Whether a hosted table still accepts play, stored as <c>active</c> or <c>retired</c>.</summary>
[JsonConverter(typeof(StoredSpellingJsonConverter<SessionLifecycle>))]
public enum SessionLifecycle
{
    /// <summary>The table is live and its owner holds an unrevoked authority.</summary>
    Active,

    /// <summary>The owner closed the table; every authority is revoked and no play resumes.</summary>
    Retired,
}
