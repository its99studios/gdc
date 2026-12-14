namespace GDC.Mono.Bytecode;

public class GDCBytecodeDialogue
{
	public string identifier { get; }
	public string? speakerOverride { get; }
	public IReadOnlyList<GDCInstruction> instructions { get; }

	public GDCBytecodeDialogue(IEnumerable<GDCInstruction> instructions, string identifier = "", string? speakerOverride = null)
	{
		ArgumentNullException.ThrowIfNull(instructions);
		ArgumentNullException.ThrowIfNull(identifier);

		List<GDCInstruction> instructionList = instructions.ToList();

		if (instructionList.Any(instruction => instruction is null))
			throw new ArgumentException("Dialogue instructions cannot contain null entries.", nameof(instructions));

		if (speakerOverride is not null && string.IsNullOrWhiteSpace(speakerOverride))
			throw new ArgumentException("A speaker override cannot be empty.", nameof(speakerOverride));

		this.identifier = identifier;
		this.speakerOverride = speakerOverride;
		this.instructions = Array.AsReadOnly(instructionList.ToArray());
	}
}
