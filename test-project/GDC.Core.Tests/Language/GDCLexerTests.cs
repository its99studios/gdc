using GDC.Core.Language;
using Xunit;

namespace GDC.Core.Tests.Language;

public class GDCLexerTests
{
	[Fact]
	public void Tokenize_RecognizesKeywordsAndIdentifiers()
	{
		GDCLexerResult result = new GDCLexer().Tokenize(
			"character Player\ndialogue intro:\n\tsay \"Hello\"\n");

		Assert.True(result.is_valid);
		Assert.Collection(
			result.tokens,
			token => AssertToken(token, GDCTokenType.KEYWORD, "character", 1, 1),
			token => AssertToken(token, GDCTokenType.IDENTIFIER, "Player", 1, 11),
			token => AssertToken(token, GDCTokenType.NEWLINE, "", 1, 17),
			token => AssertToken(token, GDCTokenType.KEYWORD, "dialogue", 2, 1),
			token => AssertToken(token, GDCTokenType.IDENTIFIER, "intro", 2, 10),
			token => AssertToken(token, GDCTokenType.COLON, ":", 2, 15),
			token => AssertToken(token, GDCTokenType.NEWLINE, "", 2, 16),
			token => AssertToken(token, GDCTokenType.INDENT, "", 3, 1),
			token => AssertToken(token, GDCTokenType.KEYWORD, "say", 3, 2),
			token => AssertToken(token, GDCTokenType.STRING, "\"Hello\"", 3, 6),
			token => AssertToken(token, GDCTokenType.NEWLINE, "", 3, 13),
			token => AssertToken(token, GDCTokenType.NEWLINE, "", 4, 1),
			token => AssertToken(token, GDCTokenType.DEDENT, "", 5, 1),
			token => AssertToken(token, GDCTokenType.EOF, "", 5, 1));
	}

	[Fact]
	public void Tokenize_RecognizesAllLanguageKeywords()
	{
		string source = "character dialogue say speaker autoadvance wait choice event end switch extends";
		GDCLexerResult result = new GDCLexer().Tokenize(source);

		Assert.True(result.is_valid);
		Assert.All(
			result.tokens.Take(11),
			token => Assert.Equal(GDCTokenType.KEYWORD, token.type));
	}

	[Fact]
	public void Tokenize_RecognizesIntegerAndDecimalNumbersWithoutConvertingThem()
	{
		GDCLexerResult result = new GDCLexer().Tokenize("wait 12\nwait 1.25\nwait 3f");

		Assert.True(result.is_valid);
		Assert.Equal(
			new[] { "12", "1.25", "3" },
			result.tokens.Where(token => token.type == GDCTokenType.NUMBER).Select(token => token.lexeme));
		Assert.Contains(result.tokens, token =>
			token.type == GDCTokenType.IDENTIFIER && token.lexeme == "f");
	}

	[Fact]
	public void Tokenize_DecodesSupportedStringEscapes()
	{
		GDCLexerResult result = new GDCLexer().Tokenize("\"a\\nb\\tc\\\\d\\\"e\\'f\"");

		GDCToken token = Assert.Single(result.tokens.Where(token => token.type == GDCTokenType.STRING));
		Assert.Equal("a\nb\tc\\d\"e'f", token.value);
	}

	[Fact]
	public void Tokenize_RecognizesSingleAndDoubleQuotedStrings()
	{
		GDCLexerResult result = new GDCLexer().Tokenize("say 'single'\nsay \"double\"");

		Assert.True(result.is_valid);
		Assert.Equal(
			new[] { "single", "double" },
			result.tokens.Where(token => token.type == GDCTokenType.STRING).Select(token => token.value));
	}

	[Fact]
	public void Tokenize_EmitsIndentationTokensAndIgnoresBlankLines()
	{
		GDCLexerResult result = new GDCLexer().Tokenize(
			"dialogue intro:\n\n\tchoice:\n\t\t\"A\":\n\t\t\tsay \"B\"\n");

		Assert.True(result.is_valid);
		Assert.Equal(3, result.tokens.Count(token => token.type == GDCTokenType.INDENT));
		Assert.Equal(3, result.tokens.Count(token => token.type == GDCTokenType.DEDENT));
	}

	[Fact]
	public void Tokenize_IgnoresCommentOnlyLinesAndInlineComments()
	{
		GDCLexerResult result = new GDCLexer().Tokenize(
			"# comment\nsay \"Hello\" # inline comment");

		Assert.True(result.is_valid);
		Assert.Equal(1, result.tokens.Count(token => token.type == GDCTokenType.STRING));
		Assert.DoesNotContain(result.tokens, token => token.lexeme == "comment");
	}

	[Fact]
	public void Tokenize_ReportsSpacesUsedForIndentation()
	{
		GDCLexerResult result = new GDCLexer().Tokenize("  say \"Hello\"");

		GDCLexerDiagnostic diagnostic = Assert.Single(result.diagnostics);
		Assert.Equal("LEX001", diagnostic.code);
		Assert.Equal(1, diagnostic.line);
		Assert.Equal(1, diagnostic.column);
	}

	[Fact]
	public void Tokenize_ReportsInconsistentIndentation()
	{
		GDCLexerResult result = new GDCLexer().Tokenize(
			"dialogue intro:\n\t\tsay \"Hello\"\n\tsay \"Again\"");

		Assert.Contains(result.diagnostics, diagnostic => diagnostic.code == "LEX002");
	}

	[Fact]
	public void Tokenize_ReportsUnexpectedCharactersAndKeepsUnknownTokens()
	{
		GDCLexerResult result = new GDCLexer().Tokenize("say @");

		Assert.Contains(result.diagnostics, diagnostic => diagnostic.code == "LEX003");
		Assert.Contains(result.tokens, token => token.type == GDCTokenType.UNKNOWN && token.lexeme == "@");
	}

	[Fact]
	public void Tokenize_ReportsUnknownEscapeSequences()
	{
		GDCLexerResult result = new GDCLexer().Tokenize("\"bad\\q\"");

		Assert.Contains(result.diagnostics, diagnostic => diagnostic.code == "LEX004");
		Assert.Contains(result.tokens, token => token.type == GDCTokenType.STRING && Equals(token.value, "badq"));
	}

	[Fact]
	public void Tokenize_ReportsUnterminatedStrings()
	{
		GDCLexerResult result = new GDCLexer().Tokenize("say \"unfinished");

		Assert.Contains(result.diagnostics, diagnostic => diagnostic.code == "LEX005");
		Assert.DoesNotContain(result.tokens, token => token.type == GDCTokenType.STRING);
	}

	[Fact]
	public void Tokenize_HandlesWindowsLineEndings()
	{
		GDCLexerResult result = new GDCLexer().Tokenize("say \"A\"\r\nsay \"B\"\r\n");

		Assert.True(result.is_valid);
		Assert.Equal(2, result.tokens.Count(token => token.type == GDCTokenType.STRING));
	}

	[Fact]
	public void Tokenize_WhenSourceIsNull_ThrowsArgumentNullException()
	{
		Assert.Throws<ArgumentNullException>(() => new GDCLexer().Tokenize(null!));
	}

	private static void AssertToken(
		GDCToken token,
		GDCTokenType type,
		string lexeme,
		int line,
		int column)
	{
		Assert.Equal(type, token.type);
		Assert.Equal(lexeme, token.lexeme);
		Assert.Equal(line, token.line);
		Assert.Equal(column, token.column);
	}
}
