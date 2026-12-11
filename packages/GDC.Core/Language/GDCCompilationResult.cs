namespace GDC.Core.Language;

public sealed class GDCCompilationResult
{
	public byte[]? bytecode { get; }
	public IReadOnlyList<GDCCompilationDiagnostic> diagnostics { get; }
	public bool is_valid => bytecode is not null && diagnostics.Count == 0;

	public GDCCompilationResult(
		byte[]? bytecode,
		IEnumerable<GDCCompilationDiagnostic> diagnostics)
	{
		ArgumentNullException.ThrowIfNull(diagnostics);
		this.bytecode = bytecode?.ToArray();
		this.diagnostics = Array.AsReadOnly(diagnostics.ToArray());
	}
}
