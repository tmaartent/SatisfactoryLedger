using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace SatisfactoryLedger.ArchitectureTests.Comments;

public static class CommentFinder
{
    private static readonly SyntaxKind[] CSharpCommentKinds =
    [
        SyntaxKind.SingleLineCommentTrivia,
        SyntaxKind.MultiLineCommentTrivia,
        SyntaxKind.SingleLineDocumentationCommentTrivia,
        SyntaxKind.MultiLineDocumentationCommentTrivia,
    ];

    public static IReadOnlyList<SourceComment> CommentsIn(string text, SourceLanguage language) => language switch
    {
        SourceLanguage.CSharp => CSharpCommentsIn(text),
        SourceLanguage.Html => HtmlCommentsIn(text),
        SourceLanguage.Scss => ScssCommentsIn(text),
        _ => throw new ArgumentOutOfRangeException(nameof(language), language, null),
    };

    private static List<SourceComment> ScssCommentsIn(string text)
    {
        List<SourceComment> found = [];
        int at = 0;
        while (at < text.Length)
        {
            ReadOnlySpan<char> rest = text.AsSpan(at);
            if (rest.StartsWith("//"))
            {
                int end = text.IndexOf('\n', at);
                end = end < 0 ? text.Length : end;
                found.Add(CommentAt(text, at, end));
                at = end;
            }
            else if (rest.StartsWith("/*"))
            {
                int end = EndOf(text, "*/", at + 2);
                found.Add(CommentAt(text, at, end));
                at = end;
            }
            else if (rest.StartsWith("url(", StringComparison.OrdinalIgnoreCase))
            {
                at = EndOf(text, ")", at + 4);
            }
            else
            {
                at = text[at] is '"' or '\'' ? EndOfQuoted(text, at) : at + 1;
            }
        }

        return found;
    }

    private static List<SourceComment> HtmlCommentsIn(string text)
    {
        List<SourceComment> found = [];
        int at = 0;
        while (at < text.Length)
        {
            if (text.AsSpan(at).StartsWith("<!--"))
            {
                int end = EndOf(text, "-->", at + 4);
                found.Add(CommentAt(text, at, end));
                at = end;
            }
            else if (text[at] == '<' && at + 1 < text.Length && (char.IsLetter(text[at + 1]) || text[at + 1] == '/'))
            {
                at = EndOfTag(text, at + 1);
            }
            else if (text.AsSpan(at).StartsWith("{{"))
            {
                at = EndOf(text, "}}", at + 2);
            }
            else
            {
                at++;
            }
        }

        return found;
    }

    private static int EndOfTag(string text, int at)
    {
        while (at < text.Length && text[at] != '>')
        {
            at = text[at] is '"' or '\'' ? EndOfQuoted(text, at) : at + 1;
        }

        return Math.Min(at + 1, text.Length);
    }

    private static int EndOfQuoted(string text, int at)
    {
        char quote = text[at];
        int close = text.IndexOf(quote, at + 1);
        return close < 0 ? text.Length : close + 1;
    }

    private static int EndOf(string text, string closing, int from)
    {
        int close = text.IndexOf(closing, from, StringComparison.Ordinal);
        return close < 0 ? text.Length : close + closing.Length;
    }

    private static SourceComment CommentAt(string text, int start, int end) =>
        new(text.AsSpan(0, start).Count('\n') + 1, text[start..end].Trim());

    private static List<SourceComment> CSharpCommentsIn(string text)
    {
        SyntaxNode root = CSharpSyntaxTree.ParseText(text).GetRoot();
        return
        [
            .. root.DescendantTrivia(descendIntoTrivia: true)
                .Where(trivia => CSharpCommentKinds.Contains(trivia.Kind()) && !IsInheritDoc(trivia))
                .Select(trivia => new SourceComment(
                    trivia.GetLocation().GetLineSpan().StartLinePosition.Line + 1,
                    trivia.ToFullString().Trim())),
        ];
    }

    private static bool IsInheritDoc(SyntaxTrivia trivia) =>
        trivia.GetStructure() is DocumentationCommentTriviaSyntax documentation
        && documentation.Content.Count(node => !IsBlank(node)) == 1
        && documentation.Content.Any(node => node is XmlEmptyElementSyntax { Name.LocalName.Text: "inheritdoc", Attributes.Count: 0 });

    private static bool IsBlank(XmlNodeSyntax node) =>
        node is XmlTextSyntax text && text.TextTokens.All(token => string.IsNullOrWhiteSpace(token.Text));
}
