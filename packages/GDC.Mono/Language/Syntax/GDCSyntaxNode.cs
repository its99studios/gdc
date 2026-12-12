namespace GDC.Mono.Language.Syntax;

public abstract class GDCSyntaxNode
{
	public GDCSourceLocation location { get; }

	protected GDCSyntaxNode(GDCSourceLocation location)
	{
		this.location = location;
	}
}
