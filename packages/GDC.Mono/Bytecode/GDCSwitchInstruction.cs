namespace GDC.Mono.Bytecode;

public class GDCSwitchInstruction : GDCInstruction
{
	public string dialogue_identifier { get; set; }

	public GDCSwitchInstruction(string dialogue_identifier = "")
	{
		ArgumentNullException.ThrowIfNull(dialogue_identifier);

		this.dialogue_identifier = dialogue_identifier;
	}
}
