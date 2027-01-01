using Marvel.Protocol;
using Marvel.Rules.Play;

namespace Marvel.Server;

/// <summary>How the host answers a request that reached a rule the engine does not implement.</summary>
/// <remarks>
/// The code and the wording are protocol choices of this project. The exception's own text names
/// what was reached, which may be a card the requester cannot see, so it stays on the server and
/// the answer carries fixed words.
/// </remarks>
internal static class UnimplementedRuleRefusal
{
    internal const string Message =
        "the request reached a rule this engine does not implement; the session is unchanged";

    /// <summary>The refusal for <paramref name="failure"/>, or null when it is another kind of failure.</summary>
    internal static EngineResponse? For(EngineRequest request, Exception failure) =>
        failure is RulesNotImplementedException
            ? EngineHostLifecycle.Failed(request, EngineErrorCodes.RulesNotImplemented, Message)
            : null;
}
