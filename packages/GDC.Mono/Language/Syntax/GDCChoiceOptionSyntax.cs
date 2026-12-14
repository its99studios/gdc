namespace GDC.Mono.Language.Syntax;

public sealed class GDCChoiceOptionSyntax : GDCSyntaxNode
{
	public string text { get; }
	public IReadOnlyList<GDCInstructionSyntax> instructions { get; }

	public GDCChoiceOptionSyntax(
		string text,
		IEnumerable<GDCInstructionSyntax> instructions,
		GDCSourceLocation location)
		: base(location)
	{
		ArgumentNullException.ThrowIfNull(text);
		ArgumentNullException.ThrowIfNull(instructions);

		GDCInstructionSyntax[] instructionArray = instructions.ToArray();
		if (instructionArray.Any(instruction => instruction is null))
			throw new ArgumentException("Instruction entries cannot be null.", nameof(instructions));

		this.text = text;
		this.instructions = Array.AsReadOnly(instructionArray);
	}
}
