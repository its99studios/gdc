namespace GDC.Mono.Bytecode;

public class GDCEventInstruction : GDCInstruction
{
	public string identifier { get; set; }

	public GDCEventInstruction(string identifier = "")
	{
		ArgumentNullException.ThrowIfNull(identifier);

		this.identifier = identifier;
	}
}
