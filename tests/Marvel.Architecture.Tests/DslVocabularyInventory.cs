using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Marvel.Architecture.Tests;

/// <summary>Derives every word the card DSL lowering can match from its compiled source.</summary>
/// <remarks>
/// The lowering matches a book word in one of three ways, and each is read
/// from the compilation rather than from a list: a compile-time string
/// constant (a literal, a <c>const</c> from any assembly, a constant
/// interpolation), the member names of an enum the lowering parses by name,
/// and nothing else. <see cref="Escapes"/> holds the lowering to that: a
/// string comparison with no constant side, or an enum parsed through a
/// non-generic overload, is a word the inventory could not see.
/// </remarks>
internal static class DslVocabularyInventory
{
    private static readonly string[] EnumParsers = ["Parse", "TryParse"];

    /// <summary>Every word the lowering source can match.</summary>
    internal static SortedSet<string> Words(CSharpCompilation compilation, Func<string, bool> lowering)
    {
        var words = new SortedSet<string>(StringComparer.Ordinal);
        foreach (SyntaxTree tree in LoweringTrees(compilation, lowering))
        {
            SemanticModel model = compilation.GetSemanticModel(tree);
            foreach (ExpressionSyntax expression in tree.GetRoot().DescendantNodes().OfType<ExpressionSyntax>())
            {
                if (model.GetConstantValue(expression) is { HasValue: true, Value: string text } && IsWord(text))
                    words.Add(text);
                if ((ParsedEnum(model, expression) ?? NamedEnum(model, expression)) is { } parsed)
                    words.UnionWith(parsed.GetMembers().OfType<IFieldSymbol>()
                        .Where(field => field.HasConstantValue).Select(field => field.Name));
            }
        }
        return words;
    }

    /// <summary>Places where the lowering could match a word that <see cref="Words"/> cannot see.</summary>
    internal static string[] Escapes(CSharpCompilation compilation, Func<string, bool> lowering)
    {
        var escapes = new List<string>();
        foreach (SyntaxTree tree in LoweringTrees(compilation, lowering))
        {
            SemanticModel model = compilation.GetSemanticModel(tree);
            foreach (SyntaxNode node in tree.GetRoot().DescendantNodes())
            {
                if (UnseenComparison(model, node) || UnseenEnumParse(model, node))
                    escapes.Add($"{Path.GetFileName(tree.FilePath)}: "
                        + string.Join(" ", node.ToString().Split((char[])[' ', '\n', '\r'],
                            StringSplitOptions.RemoveEmptyEntries)));
            }
        }
        return escapes.ToArray();
    }

    /// <summary>A word is a constant that starts with a letter and has no white space or slash.</summary>
    /// <remarks>
    /// Our choice: prose (an error message, a description) always has a space,
    /// and an error-path label such as <c>eachTime/effect</c> joins words with a
    /// slash, which no book word contains.
    /// </remarks>
    internal static bool IsWord(string text) =>
        text.Length > 0 && char.IsAsciiLetter(text[0]) && !text.Any(c => char.IsWhiteSpace(c) || c == '/');

    private static IEnumerable<SyntaxTree> LoweringTrees(CSharpCompilation compilation, Func<string, bool> lowering) =>
        compilation.SyntaxTrees.Where(tree => lowering(tree.FilePath));

    private static INamedTypeSymbol? ParsedEnum(SemanticModel model, ExpressionSyntax expression) =>
        expression is InvocationExpressionSyntax
        && model.GetSymbolInfo(expression).Symbol is IMethodSymbol method
        && IsEnumParser(method) && method.TypeArguments.Length == 1
            ? method.TypeArguments[0] as INamedTypeSymbol
            : null;

    private static INamedTypeSymbol? NamedEnum(SemanticModel model, ExpressionSyntax expression)
    {
        if (expression is not InvocationExpressionSyntax invocation
            || model.GetSymbolInfo(invocation).Symbol is not IMethodSymbol method)
            return null;
        ExpressionSyntax? named = method switch
        {
            { Name: "GetName", ContainingType.SpecialType: SpecialType.System_Enum } =>
                invocation.ArgumentList.Arguments.LastOrDefault()?.Expression,
            { Name: "ToString", Parameters.Length: 0 } =>
                (invocation.Expression as MemberAccessExpressionSyntax)?.Expression,
            _ => null,
        };
        return named is null ? null
            : model.GetTypeInfo(named).Type is INamedTypeSymbol { TypeKind: TypeKind.Enum } type ? type : null;
    }

    private static bool UnseenEnumParse(SemanticModel model, SyntaxNode node) =>
        node is InvocationExpressionSyntax
        && model.GetSymbolInfo(node).Symbol is IMethodSymbol method
        && IsEnumParser(method) && method.TypeArguments.Length == 0;

    private static bool IsEnumParser(IMethodSymbol method) =>
        method.ContainingType.SpecialType == SpecialType.System_Enum
        && EnumParsers.Contains(method.Name, StringComparer.Ordinal);

    private static bool UnseenComparison(SemanticModel model, SyntaxNode node)
    {
        ExpressionSyntax[] operands = node switch
        {
            BinaryExpressionSyntax binary when binary.IsKind(SyntaxKind.EqualsExpression)
                || binary.IsKind(SyntaxKind.NotEqualsExpression) => [binary.Left, binary.Right],
            InvocationExpressionSyntax invocation when IsStringEquality(model, invocation) =>
                invocation.ArgumentList.Arguments.Select(argument => argument.Expression)
                    .Where(argument => IsString(model, argument))
                    .Concat(invocation.Expression is MemberAccessExpressionSyntax { Expression: var receiver }
                        && model.GetSymbolInfo(invocation).Symbol is IMethodSymbol { IsStatic: false }
                        ? [receiver] : []).ToArray(),
            _ => [],
        };
        return operands.Length >= 2
            && operands.All(operand => IsString(model, operand))
            && !operands.Any(operand => model.GetConstantValue(operand).HasValue
                || NamedEnum(model, operand) is not null);
    }

    private static bool IsString(SemanticModel model, ExpressionSyntax expression) =>
        model.GetTypeInfo(expression).Type?.SpecialType == SpecialType.System_String;

    private static bool IsStringEquality(SemanticModel model, InvocationExpressionSyntax invocation) =>
        model.GetSymbolInfo(invocation).Symbol is IMethodSymbol
        {
            Name: "Equals" or "StartsWith" or "EndsWith" or "Contains",
            ContainingType.SpecialType: SpecialType.System_String,
        };
}
