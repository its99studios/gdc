namespace GDC.Core.Language.Syntax;

public abstract class GDCSyntaxNode
{
	public GDCSourceLocation location { get; }

	protected GDCSyntaxNode(GDCSourceLocation location)
	{
		this.location = location;
	}
}
