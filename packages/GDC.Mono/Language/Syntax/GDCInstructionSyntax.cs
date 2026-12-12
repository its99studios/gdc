namespace GDC.Core.Language.Syntax;

public abstract class GDCInstructionSyntax : GDCSyntaxNode
{
	protected GDCInstructionSyntax(GDCSourceLocation location)
		: base(location)
	{
	}
}
