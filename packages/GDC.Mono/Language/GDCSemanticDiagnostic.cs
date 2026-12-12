using GDC.Mono.Language.Syntax;

namespace GDC.Mono.Language;

public sealed class GDCSemanticDiagnostic
{
	public string code { get; }
	public string message { get; }
	public GDCSourceLocation location { get; }

	public GDCSemanticDiagnostic(string code, string message, GDCSourceLocation location)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(code);
		ArgumentNullException.ThrowIfNull(message);
		this.code = code;
		this.message = message;
		this.location = location;
	}
}
