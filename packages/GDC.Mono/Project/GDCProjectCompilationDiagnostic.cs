using GDC.Mono.Language;

namespace GDC.Mono.Project;

public sealed class GDCProjectCompilationDiagnostic
{
	public string sourcePath { get; }
	public GDCCompilationDiagnostic diagnostic { get; }

	public GDCProjectCompilationDiagnostic(string sourcePath, GDCCompilationDiagnostic diagnostic)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);
		ArgumentNullException.ThrowIfNull(diagnostic);

		this.sourcePath = sourcePath;
		this.diagnostic = diagnostic;
	}
}
