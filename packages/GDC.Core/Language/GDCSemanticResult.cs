namespace GDC.Core.Language;

public sealed class GDCSemanticResult
{
	public IReadOnlyList<GDCSemanticDiagnostic> diagnostics { get; }
	public bool is_valid => diagnostics.Count == 0;

	public GDCSemanticResult(IEnumerable<GDCSemanticDiagnostic> diagnostics)
	{
		ArgumentNullException.ThrowIfNull(diagnostics);
		this.diagnostics = Array.AsReadOnly(diagnostics.ToArray());
	}
}
