namespace GDC.Mono.Bytecode;

public static class LEB128
{
	public static void WriteUnsigned(BinaryWriter writer, ulong value)
	{
		ArgumentNullException.ThrowIfNull(writer);
		if (value > long.MaxValue)
			throw new ArgumentOutOfRangeException(nameof(value), "The LEB128 value exceeds the supported signed 64-bit range.");

		while (value >= 0x80)
		{
			writer.Write((byte)((value & 0x7F) | 0x80));
			value >>= 7;
		}

		writer.Write((byte)value);
	}

	public static ulong ReadUnsigned(BinaryReader reader)
	{
		ArgumentNullException.ThrowIfNull(reader);

		ulong value = 0;

		for (int i = 0; i < 9; i++)
		{
			byte currentByte = reader.ReadByte();

			if (i == 9 && (currentByte & 0xFE) != 0)
				throw new InvalidDataException("The LEB128 value exceeds the supported signed 64-bit range.");

			value |= (ulong)(currentByte & 0x7F) << (i * 7);

			if ((currentByte & 0x80) == 0)
			{
				if (i > 0 && (currentByte & 0x7F) == 0)
					throw new InvalidDataException("The LEB128 value uses a non-canonical encoding.");

				return value;
			}
		}

		throw new InvalidDataException("The LEB128 value exceeds the supported signed 64-bit range.");
	}
}
