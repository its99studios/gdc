namespace GDC.Core.Bytecode;

public class GDCBytecodeDialogue
{
	public IReadOnlyList<GDCInstruction> instructions { get; }

	public GDCBytecodeDialogue(IEnumerable<GDCInstruction> instructions)
	{
		ArgumentNullException.ThrowIfNull(instructions);

		List<GDCInstruction> instructionList = instructions.ToList();

		if (instructionList.Any(instruction => instruction is null))
			throw new ArgumentException("Dialogue instructions cannot contain null entries.", nameof(instructions));

		this.instructions = instructionList;
	}
}
