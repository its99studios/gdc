namespace GDC.Mono.Language;

public sealed class GDCLexerDiagnostic
{
	public string code { get; }
	public string message { get; }
	public int line { get; }
	public int column { get; }

	public GDCLexerDiagnostic(string code, string message, int line, int column)
	{
		ArgumentNullException.ThrowIfNull(code);
		ArgumentNullException.ThrowIfNull(message);

		if (line < 1)
			throw new ArgumentOutOfRangeException(nameof(line));

		if (column < 1)
			throw new ArgumentOutOfRangeException(nameof(column));

		this.code = code;
		this.message = message;
		this.line = line;
		this.column = column;
	}
}
