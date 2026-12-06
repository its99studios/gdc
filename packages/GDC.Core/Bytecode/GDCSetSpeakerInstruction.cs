namespace GDC.Core.Bytecode;

public class GDCSetSpeakerInstruction : GDCInstruction
{
	public string speaker { get; set; }

	public GDCSetSpeakerInstruction(string speaker = "")
	{
		ArgumentNullException.ThrowIfNull(speaker);

		this.speaker = speaker;
	}
}
