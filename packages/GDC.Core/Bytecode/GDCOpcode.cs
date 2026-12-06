namespace GDC.Core.Bytecode;

public enum GDCOpcode : byte
{
	End = 0x00,
	Say = 0x01,
	SetSpeaker = 0x02,
	Wait = 0x03,
	Choice = 0x04,
	Event = 0x05,
	Switch = 0x06,
	Extends = 0x07
}
