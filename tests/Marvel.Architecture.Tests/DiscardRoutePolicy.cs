using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Marvel.Architecture.Tests;

/// <summary>Finds, by syntax, who calls the entries a card takes into a discard pile.</summary>
internal static class DiscardRoutePolicy
{
    /// <summary>Each call of <c>type.method</c> under a directory, as <c>file:member</c>.</summary>
    internal static string[] Callers(string root, string directory, string type, params string[] methods)
    {
        var found = new SortedSet<string>(StringComparer.Ordinal);
        foreach (string path in SourceFiles(Path.Combine(root, directory)))
        {
            var tree = CSharpSyntaxTree.ParseText(File.ReadAllText(path));
            var unit = tree.GetCompilationUnitRoot();
            bool declares = unit.DescendantNodes().OfType<TypeDeclarationSyntax>()
                .Any(declared => declared.Identifier.ValueText == type);
            bool imports = unit.DescendantNodes().OfType<UsingDirectiveSyntax>()
                .Any(item => item.StaticKeyword.ValueText == "static"
                    && item.Name?.ToString().EndsWith("." + type, StringComparison.Ordinal) == true);
            foreach (var name in unit.DescendantNodes().OfType<IdentifierNameSyntax>()
                .Where(name => methods.Contains(name.Identifier.ValueText, StringComparer.Ordinal)))
            {
                if (!Names(name, type, declares || imports)) continue;
                string member = name.Ancestors().OfType<MemberDeclarationSyntax>()
                    .Select(MemberName).FirstOrDefault(value => value is not null) ?? "?";
                found.Add($"{Path.GetRelativePath(root, path).Replace('\\', '/')}:{member}");
            }
        }

        return [.. found];
    }

    private static bool Names(IdentifierNameSyntax name, string type, bool unqualifiedCounts) =>
        name.Parent switch
        {
            MemberAccessExpressionSyntax access when access.Name == name =>
                Rightmost(access.Expression) == type,
            MemberAccessExpressionSyntax => false,
            InvocationExpressionSyntax or ArgumentSyntax => unqualifiedCounts,
            _ => false,
        };

    private static string Rightmost(ExpressionSyntax expression) => expression switch
    {
        MemberAccessExpressionSyntax access => access.Name.Identifier.ValueText,
        AliasQualifiedNameSyntax alias => alias.Name.Identifier.ValueText,
        IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
        _ => string.Empty,
    };

    private static string? MemberName(MemberDeclarationSyntax member) => member switch
    {
        MethodDeclarationSyntax method => method.Identifier.ValueText,
        ConstructorDeclarationSyntax constructor => constructor.Identifier.ValueText,
        PropertyDeclarationSyntax property => property.Identifier.ValueText,
        _ => null,
    };

    private static IEnumerable<string> SourceFiles(string directory) =>
        Directory.EnumerateFiles(directory, "*.cs")
            .Concat(Directory.EnumerateDirectories(directory)
                .Where(path => Path.GetFileName(path) is not ("bin" or "obj" or ".godot"))
                .SelectMany(SourceFiles));
}
