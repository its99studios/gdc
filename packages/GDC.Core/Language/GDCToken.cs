namespace GDC.Core.Language;

public sealed class GDCToken
{
	public GDCTokenType type { get; }
	public string lexeme { get; }
	public object? value { get; }
	public int line { get; }
	public int column { get; }

	public GDCToken(
		GDCTokenType type,
		string lexeme,
		object? value,
		int line,
		int column)
	{
		ArgumentNullException.ThrowIfNull(lexeme);

		if (line < 1)
			throw new ArgumentOutOfRangeException(nameof(line));

		if (column < 1)
			throw new ArgumentOutOfRangeException(nameof(column));

		this.type = type;
		this.lexeme = lexeme;
		this.value = value;
		this.line = line;
		this.column = column;
	}
}
