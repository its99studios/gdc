namespace GDC.Mono.Bytecode;

public class GDCSetSpeakerInstruction : GDCInstruction
{
	public string speaker { get; set; }

	public GDCSetSpeakerInstruction(string speaker = "")
	{
		ArgumentNullException.ThrowIfNull(speaker);

		this.speaker = speaker;
	}
}
