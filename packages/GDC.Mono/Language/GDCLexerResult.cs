namespace GDC.Mono.Language;

public sealed class GDCLexerResult
{
	public IReadOnlyList<GDCToken> tokens { get; }
	public IReadOnlyList<GDCLexerDiagnostic> diagnostics { get; }
	public bool is_valid => diagnostics.Count == 0;

	public GDCLexerResult(
		IEnumerable<GDCToken> tokens,
		IEnumerable<GDCLexerDiagnostic> diagnostics)
	{
		ArgumentNullException.ThrowIfNull(tokens);
		ArgumentNullException.ThrowIfNull(diagnostics);

		this.tokens = Array.AsReadOnly(tokens.ToArray());
		this.diagnostics = Array.AsReadOnly(diagnostics.ToArray());
	}
}
