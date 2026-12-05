using System.Text;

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
		ArgumentNullException.ThrowIfNull(writer);

		writer.Write(Encoding.ASCII.GetBytes(MAGIC_SIGNATURE));
		writer.Write(bytecodeVersion);
		writer.Write(payloadLength);
	}

	public static GDCBytecodeHeader Read(BinaryReader reader)
	{
		ArgumentNullException.ThrowIfNull(reader);

		byte[] magicSignature = reader.ReadBytes(Encoding.ASCII.GetByteCount(MAGIC_SIGNATURE));

		if (magicSignature.Length != Encoding.ASCII.GetByteCount(MAGIC_SIGNATURE))
			throw new EndOfStreamException("The GDC bytecode header is incomplete.");

		if (!magicSignature.SequenceEqual(Encoding.ASCII.GetBytes(MAGIC_SIGNATURE)))
			throw new InvalidDataException("Invalid GDC bytecode signature.");

		int bytecodeVersion = reader.ReadInt32();
		long payloadLength = reader.ReadInt64();

		if (bytecodeVersion < 0)
			throw new InvalidDataException("The GDC bytecode version cannot be negative.");

		if (payloadLength < 0)
			throw new InvalidDataException("The GDC bytecode payload length cannot be negative.");

		return new GDCBytecodeHeader(bytecodeVersion, payloadLength);
	}
}
