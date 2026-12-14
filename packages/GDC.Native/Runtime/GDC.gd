@tool
class_name GDC
extends RefCounted


static var _loader: GDCDialogueLoader


static func load(path_or_uid: String) -> GDCLoadResult:
	if _loader == null:
		_loader = GDCDialogueLoader.new(ProjectSettings.globalize_path("res://"))
	return _loader.load(path_or_uid)


static func clear_cache() -> void:
	if _loader != null:
		_loader.clear_cache()
