@tool
class_name GDCBytecodeSetSpeakerInstruction
extends GDCBytecodeInstruction


var speaker: String


func _init(p_speaker: String = "") -> void:
	speaker = p_speaker
