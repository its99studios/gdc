@tool
class_name SemVer
extends RefCounted


var major: int
var minor: int
var patch: int
var prerelease: String
var build_metadata: String


func _init(
	p_major: int,
	p_minor: int,
	p_patch: int,
	p_prerelease: String = "",
	p_build_metadata: String = ""
) -> void:
	major = p_major
	minor = p_minor
	patch = p_patch
	prerelease = p_prerelease
	build_metadata = p_build_metadata


static func parse(value: String) -> SemVer:
	var result := try_parse(value)
	return result.value if result.success else null


static func try_parse(value: String) -> Dictionary:
	var regex := RegEx.new()
	regex.compile("^(0|[1-9][0-9]*)\\.(0|[1-9][0-9]*)\\.(0|[1-9][0-9]*)(?:-([0-9A-Za-z-]+(?:\\.[0-9A-Za-z-]+)*))?(?:\\+([0-9A-Za-z-]+(?:\\.[0-9A-Za-z-]+)*))?$")
	var match_result := regex.search(value)
	if match_result == null:
		return {"success": false, "value": null}

	var major_text := match_result.get_string(1)
	var minor_text := match_result.get_string(2)
	var patch_text := match_result.get_string(3)
	if not _fits_signed_int64(major_text) or not _fits_signed_int64(minor_text) or not _fits_signed_int64(patch_text):
		return {"success": false, "value": null}

	var prerelease_value := match_result.get_string(4)
	var build_value := match_result.get_string(5)
	if not _valid_identifiers(prerelease_value, false) or not _valid_identifiers(build_value, true):
		return {"success": false, "value": null}

	return {
		"success": true,
		"value": SemVer.new(
			int(major_text),
			int(minor_text),
			int(patch_text),
			prerelease_value,
			build_value
		)
	}


func compare_to(other: SemVer) -> int:
	if major != other.major:
		return -1 if major < other.major else 1
	if minor != other.minor:
		return -1 if minor < other.minor else 1
	if patch != other.patch:
		return -1 if patch < other.patch else 1

	if prerelease.is_empty():
		return 0 if other.prerelease.is_empty() else 1
	if other.prerelease.is_empty():
		return -1

	var left := prerelease.split(".")
	var right := other.prerelease.split(".")
	var count: int = mini(left.size(), right.size())
	for index in range(count):
		var left_numeric := _is_numeric(left[index])
		var right_numeric := _is_numeric(right[index])
		var comparison := 0
		if left_numeric and right_numeric:
			comparison = _compare_numeric_identifiers(left[index], right[index])
		elif left_numeric != right_numeric:
			comparison = -1 if left_numeric else 1
		else:
			comparison = _compare_ascii(left[index], right[index])
		if comparison != 0:
			return comparison

	if left.size() == right.size():
		return 0
	return -1 if left.size() < right.size() else 1


func equals(other: SemVer) -> bool:
	return (
		major == other.major
		and minor == other.minor
		and patch == other.patch
		and prerelease == other.prerelease
		and build_metadata == other.build_metadata
	)


func _to_string() -> String:
	var result := "%d.%d.%d" % [major, minor, patch]
	if not prerelease.is_empty():
		result += "-" + prerelease
	if not build_metadata.is_empty():
		result += "+" + build_metadata
	return result


static func _valid_identifiers(value: String, allow_leading_zeroes: bool) -> bool:
	if value.is_empty():
		return true
	for identifier in value.split("."):
		if identifier.is_empty():
			return false
		for character in identifier:
			var code := character.unicode_at(0)
			var valid := (
				(code >= 48 and code <= 57)
				or (code >= 65 and code <= 90)
				or (code >= 97 and code <= 122)
				or code == 45
			)
			if not valid:
				return false
		if not allow_leading_zeroes and identifier.length() > 1 and _is_numeric(identifier) and identifier.begins_with("0"):
			return false
	return true


static func _fits_signed_int64(value: String) -> bool:
	const MAX_VALUE := "9223372036854775807"
	return value.length() < MAX_VALUE.length() or (
		value.length() == MAX_VALUE.length()
		and _compare_ascii(value, MAX_VALUE) <= 0
	)


static func _is_numeric(value: String) -> bool:
	if value.is_empty():
		return false
	for character in value:
		var code := character.unicode_at(0)
		if code < 48 or code > 57:
			return false
	return true


static func _compare_numeric_identifiers(left: String, right: String) -> int:
	if left.length() != right.length():
		return -1 if left.length() < right.length() else 1
	return _compare_ascii(left, right)


static func _compare_ascii(left: String, right: String) -> int:
	var left_bytes := left.to_ascii_buffer()
	var right_bytes := right.to_ascii_buffer()
	var count: int = mini(left_bytes.size(), right_bytes.size())
	for index in range(count):
		if left_bytes[index] != right_bytes[index]:
			return -1 if left_bytes[index] < right_bytes[index] else 1
	if left_bytes.size() == right_bytes.size():
		return 0
	return -1 if left_bytes.size() < right_bytes.size() else 1
