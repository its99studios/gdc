namespace GDC.Core.Bytecode;

public class GDCBytecodeFile
{
	public int bytecodeVersion { get; }
	public IReadOnlyList<GDCBytecodeDialogue> dialogues { get; }

	public GDCBytecodeFile(int bytecodeVersion, IEnumerable<GDCBytecodeDialogue> dialogues)
	{
		if (bytecodeVersion < 0)
			throw new ArgumentOutOfRangeException(nameof(bytecodeVersion));

		ArgumentNullException.ThrowIfNull(dialogues);

		List<GDCBytecodeDialogue> dialogueList = dialogues.ToList();

		if (dialogueList.Any(dialogue => dialogue is null))
			throw new ArgumentException("Dialogues cannot contain null entries.", nameof(dialogues));

		this.bytecodeVersion = bytecodeVersion;
		this.dialogues = dialogueList;
	}
}
