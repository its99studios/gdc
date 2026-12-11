using GDC.Core.Language.Syntax;

namespace GDC.Core.Language;

public sealed class GDCParseResult
{
	public GDCFileSyntax? file { get; }
	public IReadOnlyList<GDCParserDiagnostic> diagnostics { get; }
	public IReadOnlyList<GDCLexerDiagnostic> lexerDiagnostics { get; }
	public bool is_valid => file is not null && diagnostics.Count == 0 && lexerDiagnostics.Count == 0;

	public GDCParseResult(
		GDCFileSyntax? file,
		IEnumerable<GDCParserDiagnostic> diagnostics,
		IEnumerable<GDCLexerDiagnostic> lexerDiagnostics)
	{
		ArgumentNullException.ThrowIfNull(diagnostics);
		ArgumentNullException.ThrowIfNull(lexerDiagnostics);
		this.file = file;
		this.diagnostics = Array.AsReadOnly(diagnostics.ToArray());
		this.lexerDiagnostics = Array.AsReadOnly(lexerDiagnostics.ToArray());
	}
}
