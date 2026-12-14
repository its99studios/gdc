using GDC.Mono;
using GDC.Mono.Bytecode;

namespace GDC.Mono.Runtime;

internal sealed class GDCDialogueLoader
{
	private readonly string _projectRoot;
	private readonly Func<string, string?> _resolveUid;
	private readonly Dictionary<string, GDCBytecodeFile> _cache = new(
		OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);

	public GDCDialogueLoader(string projectRoot, Func<string, string?> resolveUid)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(projectRoot);
		ArgumentNullException.ThrowIfNull(resolveUid);

		_projectRoot = Path.GetFullPath(projectRoot);
		_resolveUid = resolveUid;
	}

	public GDCLoadResult Load(string pathOrUid)
	{
		if (string.IsNullOrWhiteSpace(pathOrUid))
			return Failure("LOAD000", "A dialogue source path or UID is required.", pathOrUid ?? string.Empty);

		string sourcePath;
		if (pathOrUid.StartsWith("uid://", StringComparison.Ordinal))
		{
			sourcePath = _resolveUid(pathOrUid) ?? string.Empty;
			if (string.IsNullOrWhiteSpace(sourcePath))
				return Failure("LOAD002", "The resource UID could not be resolved.", pathOrUid);
		}
		else if (pathOrUid.StartsWith("res://", StringComparison.Ordinal))
		{
			sourcePath = pathOrUid;
		}
		else
		{
			return Failure("LOAD000", "The path must begin with 'res://' or 'uid://'.", pathOrUid);
		}

		if (!sourcePath.StartsWith("res://", StringComparison.Ordinal))
			return Failure("LOAD002", "The resource UID did not resolve to a project resource path.", pathOrUid);

		if (!sourcePath.EndsWith(".gdc2", StringComparison.OrdinalIgnoreCase))
			return Failure("LOAD005", "The resolved resource must be a .gdc2 dialogue source file.", sourcePath);

		string sourceFilePath;
		try
		{
			sourceFilePath = ResolveProjectPath(sourcePath);
		}
		catch (ArgumentException)
		{
			return Failure("LOAD005", "The resource path must remain inside the project directory.", sourcePath);
		}
		if (!_cache.TryGetValue(sourceFilePath, out GDCBytecodeFile? bytecodeFile))
		{
			if (!File.Exists(sourceFilePath))
				return Failure("LOAD001", "The dialogue source file does not exist.", sourcePath);

			string relativePath = Path.GetRelativePath(_projectRoot, sourceFilePath);
			string outputRelativePath = Path.ChangeExtension(relativePath, ".gdcb");
			string bytecodePath = Path.GetFullPath(Path.Combine(_projectRoot, ".godot", "gdc", outputRelativePath));

			if (!File.Exists(bytecodePath))
				return Failure("LOAD003", "Compiled dialogue bytecode was not found. Compile the project before loading this dialogue.", sourcePath);

			try
			{
				using FileStream stream = File.OpenRead(bytecodePath);
				bytecodeFile = new GDCBytecodeReader().Read(stream);
			}
			catch (Exception exception) when (
				exception is IOException or
				UnauthorizedAccessException or
				InvalidDataException or
				ArgumentException or
				OverflowException)
			{
				return Failure("LOAD004", $"The compiled dialogue bytecode could not be loaded: {exception.Message}", sourcePath);
			}

			_cache.Add(sourceFilePath, bytecodeFile);
		}

		return new GDCLoadResult(bytecodeFile);
	}

	public void ClearCache() => _cache.Clear();

	private string ResolveProjectPath(string resourcePath)
	{
		string relativePath = resourcePath["res://".Length..].Replace('/', Path.DirectorySeparatorChar);
		string fullPath = Path.GetFullPath(Path.Combine(_projectRoot, relativePath));
		string relativeToRoot = Path.GetRelativePath(_projectRoot, fullPath);

		if (relativeToRoot == ".." ||
			relativeToRoot.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal) ||
			Path.IsPathRooted(relativeToRoot))
		{
			throw new ArgumentException("The resource path must remain inside the project directory.", nameof(resourcePath));
		}

		return fullPath;
	}

	private static GDCLoadResult Failure(string code, string message, string sourcePath) =>
		new(new GDCLoadDiagnostic(code, message, sourcePath));
}
