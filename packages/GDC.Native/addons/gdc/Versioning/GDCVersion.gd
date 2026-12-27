@tool
class_name GDCVersion
extends RefCounted


const CURRENT_MAJOR: int = 2
const CURRENT_MINOR: int = 0
const CURRENT_PATCH: int = 0
const IS_DEV_BUILD: bool = true


var major: int
var minor: int
var patch: int


var is_dev_build: bool:
	get:
		return IS_DEV_BUILD


var sem_ver: SemVer:
	get:
		return SemVer.new(major, minor, patch, "dev" if is_dev_build else "")


func _init(
	p_major: int = CURRENT_MAJOR,
	p_minor: int = CURRENT_MINOR,
	p_patch: int = CURRENT_PATCH
) -> void:
	major = p_major
	minor = p_minor
	patch = p_patch


func compare_to(other: GDCVersion) -> int:
	return sem_ver.compare_to(other.sem_ver)


func equals(other: GDCVersion) -> bool:
	return sem_ver.equals(other.sem_ver)


func _to_string() -> String:
	return str(sem_ver)
