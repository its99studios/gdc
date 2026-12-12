using GDC.Core.Language.Syntax;

namespace GDC.Core.Language;

public sealed class GDCCompilationDiagnostic
{
	public GDCCompilationStage stage { get; }
	public string code { get; }
	public string message { get; }
	public GDCSourceLocation location { get; }

	public GDCCompilationDiagnostic(
		GDCCompilationStage stage,
		string code,
		string message,
		GDCSourceLocation location)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(code);
		ArgumentNullException.ThrowIfNull(message);
		this.stage = stage;
		this.code = code;
		this.message = message;
		this.location = location;
	}
}
