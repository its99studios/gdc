extends SceneTree


func _initialize() -> void:
	_run_tests()
	quit()


func _run_tests() -> void:
	var root := GDCCompiledFile.new(
		"Root",
		[],
		["FirstParent", "SecondParent"]
	)

	var first_parent := GDCDialogueFile.new()
	first_parent.character = "FirstParent"
	first_parent.parents = ["Grandparent"]
	first_parent.dialogues = [
		GDCCompiledDialogue.new("shared")
	]

	var second_parent := GDCDialogueFile.new()
	second_parent.character = "SecondParent"
	second_parent.dialogues = [
		GDCCompiledDialogue.new("shared")
	]

	var grandparent := GDCDialogueFile.new()
	grandparent.character = "Grandparent"
	grandparent.parents = ["Root"]
	grandparent.dialogues = [
		GDCCompiledDialogue.new("inherited")
	]

	var files: Array[GDCDialogueFile] = [
		first_parent,
		second_parent,
		grandparent
	]
	var resolver := GDCDialogueResolver.new(root, files)

	assert(
		resolver.resolve("shared") == first_parent.dialogues[0],
		"First declared parent must take precedence."
	)
	assert(
		resolver.resolve("inherited") == grandparent.dialogues[0],
		"Multi-level inheritance must resolve."
	)
	assert(
		resolver.resolve("missing") == null,
		"Unknown dialogues must return null."
	)

	var imported_root := GDCDialogueFile.new()
	imported_root.character = "ImportedRoot"
	imported_root.parents = ["FirstParent"]
	var imported_resolver := GDCDialogueResolver.new(imported_root, files)
	assert(
		imported_resolver.root_character == "ImportedRoot",
		"Imported resources must be accepted as the root character."
	)
	assert(
		imported_resolver.resolve("shared") == first_parent.dialogues[0],
		"Imported root resources must resolve parent dialogues."
	)

	print("GDC dialogue resolver tests passed.")
