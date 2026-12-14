namespace GDC.Mono;

public sealed class GDCLoadDiagnostic
{
	public string code { get; }
	public string message { get; }
	public string sourcePath { get; }

	public GDCLoadDiagnostic(string code, string message, string sourcePath)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(code);
		ArgumentException.ThrowIfNullOrWhiteSpace(message);
		ArgumentNullException.ThrowIfNull(sourcePath);

		this.code = code;
		this.message = message;
		this.sourcePath = sourcePath;
	}
}
