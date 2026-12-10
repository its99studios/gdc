namespace GDC.Core.Language.Syntax;

public sealed class GDCDialogueSyntax : GDCSyntaxNode
{
	public string identifier { get; }
	public string? speakerOverride { get; }
	public IReadOnlyList<GDCInstructionSyntax> instructions { get; }

	public GDCDialogueSyntax(
		string identifier,
		IEnumerable<GDCInstructionSyntax> instructions,
		GDCSourceLocation location,
		string? speakerOverride = null)
		: base(location)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(identifier);
		ArgumentNullException.ThrowIfNull(instructions);

		GDCInstructionSyntax[] instructionArray = instructions.ToArray();
		if (instructionArray.Any(instruction => instruction is null))
			throw new ArgumentException("Instruction entries cannot be null.", nameof(instructions));

		if (speakerOverride is not null && string.IsNullOrWhiteSpace(speakerOverride))
			throw new ArgumentException("A speaker override cannot be empty.", nameof(speakerOverride));

		this.identifier = identifier;
		this.speakerOverride = speakerOverride;
		this.instructions = Array.AsReadOnly(instructionArray);
	}
}
