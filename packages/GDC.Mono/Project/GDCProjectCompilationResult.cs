namespace GDC.Mono.Project;

public sealed class GDCProjectCompilationResult
{
	public IReadOnlyList<string> compiledFiles { get; }
	public IReadOnlyList<GDCProjectCompilationDiagnostic> diagnostics { get; }
	public IReadOnlyList<GDCProjectValidationDiagnostic> validationDiagnostics { get; }
	public bool is_valid => diagnostics.Count == 0 && validationDiagnostics.Count == 0;

	public GDCProjectCompilationResult(
		IEnumerable<string> compiledFiles,
		IEnumerable<GDCProjectCompilationDiagnostic> diagnostics,
		IEnumerable<GDCProjectValidationDiagnostic>? validationDiagnostics = null)
	{
		ArgumentNullException.ThrowIfNull(compiledFiles);
		ArgumentNullException.ThrowIfNull(diagnostics);

		this.compiledFiles = Array.AsReadOnly(compiledFiles.ToArray());
		this.diagnostics = Array.AsReadOnly(diagnostics.ToArray());
		this.validationDiagnostics = Array.AsReadOnly((validationDiagnostics ?? []).ToArray());
	}
}
