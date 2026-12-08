namespace GDC.Core.Language.Syntax;

public readonly record struct GDCSourceLocation(int line, int column)
{
	public GDCSourceLocation
	{
		if (line < 1)
			throw new ArgumentOutOfRangeException(nameof(line));

		if (column < 1)
			throw new ArgumentOutOfRangeException(nameof(column));
	}
}
