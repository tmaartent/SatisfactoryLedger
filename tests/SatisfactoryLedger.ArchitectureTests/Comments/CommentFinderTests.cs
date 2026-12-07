namespace SatisfactoryLedger.ArchitectureTests.Comments;

public class CommentFinderTests
{
    [Fact]
    public void A_doc_comment_is_found()
    {
        const string source = """
            public class Furnace
            {
                /// <summary>The ore it smelts.</summary>
                public string Ore { get; } = "";
            }
            """;

        IReadOnlyList<SourceComment> found = CommentFinder.CommentsIn(source, SourceLanguage.CSharp);

        Assert.Equal([new SourceComment(3, "/// <summary>The ore it smelts.</summary>")], found);
    }

    [Fact]
    public void A_block_comment_and_a_trailing_line_comment_are_found()
    {
        const string source = """
            /* Smelts ore. */
            public class Furnace
            {
                public int Speed { get; } = 100; // percent
            }
            """;

        IReadOnlyList<SourceComment> found = CommentFinder.CommentsIn(source, SourceLanguage.CSharp);

        Assert.Equal([new SourceComment(1, "/* Smelts ore. */"), new SourceComment(4, "// percent")], found);
    }

    [Fact]
    public void Slashes_in_a_string_a_url_or_a_verbatim_string_are_not_comments()
    {
        const string source = """"
            public class Links
            {
                public string Path { get; } = "a // b";
                public string Wiki { get; } = "https://satisfactory.wiki.gg/";
                public string Folder { get; } = @"\\server\share // old";
                public string Raw { get; } = """/* kept */""";
            }
            """";

        Assert.Empty(CommentFinder.CommentsIn(source, SourceLanguage.CSharp));
    }

    [Fact]
    public void A_pragma_and_an_inheritdoc_are_allowed()
    {
        const string source = """
            #pragma warning disable CA1822
            public class Furnace : Machine
            {
                /// <inheritdoc/>
                public override int Speed => 100;
            }
            #pragma warning restore CA1822
            """;

        Assert.Empty(CommentFinder.CommentsIn(source, SourceLanguage.CSharp));
    }

    [Fact]
    public void A_comment_after_a_pragma_is_found()
    {
        const string source = """
            #pragma warning disable CA1822 // not static on purpose
            public class Furnace;
            """;

        IReadOnlyList<SourceComment> found = CommentFinder.CommentsIn(source, SourceLanguage.CSharp);

        Assert.Equal([new SourceComment(1, "// not static on purpose")], found);
    }

    [Fact]
    public void An_html_comment_is_found()
    {
        const string source = """
            <h1>Factories</h1>
            <!-- The list,
                 oldest first. -->
            <ul></ul>
            """;

        IReadOnlyList<SourceComment> found = CommentFinder.CommentsIn(source, SourceLanguage.Html);

        Assert.Equal([new SourceComment(2, "<!-- The list,\n     oldest first. -->")], found);
    }

    [Fact]
    public void An_html_comment_marker_in_an_attribute_value_is_not_a_comment()
    {
        const string source = """
            <input placeholder="<!-- name -->" />
            """;

        Assert.Empty(CommentFinder.CommentsIn(source, SourceLanguage.Html));
    }

    [Fact]
    public void Scss_line_and_block_comments_are_found()
    {
        const string source = """
            // The map's frame.
            .map {
              height: 100%; /* all of it */
            }
            """;

        IReadOnlyList<SourceComment> found = CommentFinder.CommentsIn(source, SourceLanguage.Scss);

        Assert.Equal([new SourceComment(1, "// The map's frame."), new SourceComment(3, "/* all of it */")], found);
    }

    [Fact]
    public void Slashes_in_a_scss_url_or_string_are_not_comments()
    {
        const string source = """
            .map {
              background: url(//tiles.example.org/map.png);
              font-family: "a // b", '/* c */';
            }
            """;

        Assert.Empty(CommentFinder.CommentsIn(source, SourceLanguage.Scss));
    }
}
