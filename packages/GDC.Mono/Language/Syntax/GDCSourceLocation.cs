namespace GDC.Mono.Language.Syntax;

public readonly struct GDCSourceLocation
{
	public int line { get; }
	public int column { get; }

	public GDCSourceLocation(int line, int column)
	{
		if (line < 1)
			throw new ArgumentOutOfRangeException(nameof(line));

		if (column < 1)
			throw new ArgumentOutOfRangeException(nameof(column));

		this.line = line;
		this.column = column;
	}
}
