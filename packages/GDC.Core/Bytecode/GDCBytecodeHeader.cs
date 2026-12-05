namespace GDC.Core.Bytecode;

public class GDCBytecodeHeader
{
	public const string MAGIC_SIGNATURE = "GDCB";

	public int bytecodeVersion { get; }
	public long payloadLength { get; }

	public GDCBytecodeHeader(int bytecodeVersion, long payloadLength)
	{
		if (bytecodeVersion < 0)
			throw new ArgumentOutOfRangeException(nameof(bytecodeVersion));

		if (payloadLength < 0)
			throw new ArgumentOutOfRangeException(nameof(payloadLength));

		this.bytecodeVersion = bytecodeVersion;
		this.payloadLength = payloadLength;
	}

	public void Write(BinaryWriter writer)
	{
		writer.Write(MAGIC_SIGNATURE.ToCharArray());
		writer.Write(bytecodeVersion);
		writer.Write(payloadLength);
	}

	public static GDCBytecodeHeader Read(BinaryReader reader)
	{
		string magicSignature = new(reader.ReadChars(4));

		if (magicSignature != MAGIC_SIGNATURE)
			throw new InvalidDataException("Invalid GDC bytecode signature.");

		int bytecodeVersion = reader.ReadInt32();
		long payloadLength = reader.ReadInt64();

		return new GDCBytecodeHeader(bytecodeVersion, payloadLength);
	}
}