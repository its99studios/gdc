using GDC.Mono.Bytecode;
using GDC.Mono.Language;
using GDC.Mono.Language.Syntax;
using Xunit;

namespace GDC.Mono.Tests.Language;

public class GDCResultImmutabilityTests
{
	[Fact]
	public void LexerResult_CollectionsCannotBeModifiedThroughExposedInterfaces()
	{
		GDCToken token = new(GDCTokenType.EOF, "", null, 1, 1);
		GDCLexerDiagnostic diagnostic = new("LEX001", "test", 1, 1);
		GDCLexerResult result = new([token], [diagnostic]);

		AssertReadOnly(result.tokens, token);
		AssertReadOnly(result.diagnostics, diagnostic);
	}

	[Fact]
	public void ParseResult_CollectionsCannotBeModifiedThroughExposedInterfaces()
	{
		GDCParserDiagnostic parserDiagnostic = new("PAR001", "test", 1, 1);
		GDCLexerDiagnostic lexerDiagnostic = new("LEX001", "test", 1, 1);
		GDCParseResult result = new(null, [parserDiagnostic], [lexerDiagnostic]);

		AssertReadOnly(result.diagnostics, parserDiagnostic);
		AssertReadOnly(result.lexerDiagnostics, lexerDiagnostic);
	}

	[Fact]
	public void SemanticResult_DiagnosticsCannotBeModifiedThroughExposedInterface()
	{
		GDCSemanticDiagnostic diagnostic = new("SEM001", "test", new GDCSourceLocation(1, 1));
		GDCSemanticResult result = new([diagnostic]);

		AssertReadOnly(result.diagnostics, diagnostic);
	}

	[Fact]
	public void LoweringResult_CollectionsCannotBeModifiedThroughExposedInterfaces()
	{
		GDCBytecodeDialogue dialogue = new([new GDCEndInstruction()], "greeting");
		GDCBytecodeLoweringDiagnostic diagnostic = new("LOW001", "test", new GDCSourceLocation(1, 1));
		GDCBytecodeLoweringResult result = new([dialogue], [diagnostic]);

		AssertReadOnly(result.dialogues, dialogue);
		AssertReadOnly(result.diagnostics, diagnostic);
	}

	[Fact]
	public void CompilationResult_DiagnosticsCannotBeModifiedThroughExposedInterface()
	{
		GDCCompilationDiagnostic diagnostic = new(
			GDCCompilationStage.LEXING,
			"LEX001",
			"test",
			new GDCSourceLocation(1, 1));
		GDCCompilationResult result = new([], [diagnostic]);

		AssertReadOnly(result.diagnostics, diagnostic);
	}

	private static void AssertReadOnly<T>(IReadOnlyList<T> collection, T item)
	{
		Assert.IsNotType<T[]>(collection);
		Assert.Throws<NotSupportedException>(() => ((IList<T>)collection).Add(item));
		Assert.Single(collection);
	}
}
