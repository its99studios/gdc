namespace GDC.Core.Bytecode;

/// <summary>
/// Defines the bytecode formats a runtime is able to read.
/// </summary>
public sealed class GDCBytecodeCompatibility
{
	private readonly HashSet<int> _supportedBytecodeVersions;

	public IReadOnlySet<int> supportedBytecodeVersions => _supportedBytecodeVersions;

	public GDCBytecodeCompatibility(IEnumerable<int> supportedBytecodeVersions)
	{
		ArgumentNullException.ThrowIfNull(supportedBytecodeVersions);

		int[] versions = supportedBytecodeVersions.ToArray();

		if (versions.Any(version => version < 0))
			throw new ArgumentOutOfRangeException(
				nameof(supportedBytecodeVersions),
				"Supported bytecode versions cannot be negative.");

		_supportedBytecodeVersions = versions.ToHashSet();
	}

	public bool IsSupported(int bytecodeVersion)
	{
		return bytecodeVersion >= 0
			&& _supportedBytecodeVersions.Contains(bytecodeVersion);
	}

	public void Validate(int bytecodeVersion)
	{
		if (!IsSupported(bytecodeVersion))
		{
			throw new InvalidDataException(
				$"Bytecode version {bytecodeVersion} is not supported by this runtime.");
		}
	}
}
