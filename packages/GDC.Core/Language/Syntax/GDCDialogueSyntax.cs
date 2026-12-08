namespace GDC.Core.Language.Syntax;

public sealed class GDCDialogueSyntax : GDCSyntaxNode
{
	public string identifier { get; }
	public IReadOnlyList<GDCInstructionSyntax> instructions { get; }

	public GDCDialogueSyntax(
		string identifier,
		IEnumerable<GDCInstructionSyntax> instructions,
		GDCSourceLocation location)
		: base(location)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(identifier);
		ArgumentNullException.ThrowIfNull(instructions);

		GDCInstructionSyntax[] instructionArray = instructions.ToArray();
		if (instructionArray.Any(instruction => instruction is null))
			throw new ArgumentException("Instruction entries cannot be null.", nameof(instructions));

		this.identifier = identifier;
		this.instructions = Array.AsReadOnly(instructionArray);
	}
}
