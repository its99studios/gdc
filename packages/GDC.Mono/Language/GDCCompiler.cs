using GDC.Core.Bytecode;
using GDC.Core.Language.Syntax;
using GDC.Core.Versioning;

namespace GDC.Core.Language;

public sealed class GDCCompiler
{
	/// <summary>
	/// Gets the GDC language specification version implemented by this compiler.
	/// </summary>
	public SemVer languageVersion => GDCLanguageVersion.current;

	public GDCCompilationResult Compile(string source)
	{
		ArgumentNullException.ThrowIfNull(source);

		List<GDCCompilationDiagnostic> diagnostics = [];
		GDCParseResult parseResult = new GDCParser().Parse(source);

		foreach (GDCLexerDiagnostic diagnostic in parseResult.lexerDiagnostics)
		{
			diagnostics.Add(new GDCCompilationDiagnostic(
				GDCCompilationStage.LEXING,
				diagnostic.code,
				diagnostic.message,
				new GDCSourceLocation(diagnostic.line, diagnostic.column)));
		}

		foreach (GDCParserDiagnostic diagnostic in parseResult.diagnostics)
		{
			diagnostics.Add(new GDCCompilationDiagnostic(
				GDCCompilationStage.PARSING,
				diagnostic.code,
				diagnostic.message,
				new GDCSourceLocation(diagnostic.line, diagnostic.column)));
		}

		if (!parseResult.is_valid || parseResult.file is null)
			return new GDCCompilationResult(null, diagnostics);

		GDCFileSyntax file = parseResult.file;
		GDCSemanticResult semanticResult = new GDCSemanticAnalyzer().Analyze(file);

		foreach (GDCSemanticDiagnostic diagnostic in semanticResult.diagnostics)
		{
			diagnostics.Add(new GDCCompilationDiagnostic(
				GDCCompilationStage.SEMANTIC_ANALYSIS,
				diagnostic.code,
				diagnostic.message,
				diagnostic.location));
		}

		if (!semanticResult.is_valid)
			return new GDCCompilationResult(null, diagnostics);

		GDCBytecodeLoweringResult loweringResult = new GDCBytecodeLowerer().Lower(file);

		foreach (GDCBytecodeLoweringDiagnostic diagnostic in loweringResult.diagnostics)
		{
			diagnostics.Add(new GDCCompilationDiagnostic(
				GDCCompilationStage.BYTECODE_LOWERING,
				diagnostic.code,
				diagnostic.message,
				diagnostic.location));
		}

		if (!loweringResult.is_valid)
			return new GDCCompilationResult(null, diagnostics);

		using MemoryStream stream = new();
		new GDCBytecodeWriter().Write(
			stream,
			file.characterName,
			loweringResult.dialogues,
			GDCBytecodeVersion.CURRENT,
			file.parents);

		return new GDCCompilationResult(stream.ToArray(), diagnostics);
	}
}
