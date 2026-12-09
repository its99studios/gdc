namespace GDC.Core.Project;

public sealed class GDCProjectValidationResult
{
	public IReadOnlyList<GDCProjectValidationDiagnostic> diagnostics { get; }
	public bool is_valid => diagnostics.Count == 0;

	public GDCProjectValidationResult(IEnumerable<GDCProjectValidationDiagnostic> diagnostics)
	{
		ArgumentNullException.ThrowIfNull(diagnostics);
		this.diagnostics = Array.AsReadOnly(diagnostics.ToArray());
	}
}
