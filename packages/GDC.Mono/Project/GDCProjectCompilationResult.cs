namespace GDC.Mono.Project;

public sealed class GDCProjectCompilationResult
{
	public IReadOnlyList<string> compiledFiles { get; }
	public IReadOnlyList<GDCProjectCompilationDiagnostic> diagnostics { get; }
	public bool is_valid => diagnostics.Count == 0;

	public GDCProjectCompilationResult(
		IEnumerable<string> compiledFiles,
		IEnumerable<GDCProjectCompilationDiagnostic> diagnostics)
	{
		ArgumentNullException.ThrowIfNull(compiledFiles);
		ArgumentNullException.ThrowIfNull(diagnostics);

		this.compiledFiles = Array.AsReadOnly(compiledFiles.ToArray());
		this.diagnostics = Array.AsReadOnly(diagnostics.ToArray());
	}
}
