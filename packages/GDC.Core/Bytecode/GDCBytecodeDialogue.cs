namespace GDC.Core.Bytecode;

public class GDCBytecodeDialogue
{
	public string identifier { get; }
	public IReadOnlyList<GDCInstruction> instructions { get; }

	public GDCBytecodeDialogue(IEnumerable<GDCInstruction> instructions, string identifier = "")
	{
		ArgumentNullException.ThrowIfNull(instructions);
		ArgumentNullException.ThrowIfNull(identifier);

		List<GDCInstruction> instructionList = instructions.ToList();

		if (instructionList.Any(instruction => instruction is null))
			throw new ArgumentException("Dialogue instructions cannot contain null entries.", nameof(instructions));

		this.identifier = identifier;
		this.instructions = instructionList;
	}
}
