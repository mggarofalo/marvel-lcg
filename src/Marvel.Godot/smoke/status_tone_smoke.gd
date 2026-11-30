extends "res://smoke/local_game_smoke.gd"

# The main status line's words and tone change together. A setup failure reads as a warning;
# guidance that replaces it reads as ordinary, never in the warning style the failure left.
# Every step is viewport input on the real setup sheet.

const ENDPOINT := "Setup/Selections/Fields/ConnectionGrid/Endpoint"
var ui: RefCounted


func _run() -> void:
	var evidence := OS.get_environment("MARVEL_UI_EVIDENCE_DIRECTORY")
	if not evidence.is_empty() and DisplayServer.get_name() != "headless":
		DirAccess.make_dir_recursive_absolute(evidence)
		OS.set_environment("MARVEL_SMOKE_CAPTURE_DIR", evidence)
	if not await _open_setup(load("res://Main.tscn") as PackedScene): return
	ui = preload("res://smoke/automation/ui_driver.gd").new(main, render_viewport, _fail)
	if not await _pointer_activate(_node("Setup/Selections/Fields/AdvancedSetup") as Control): return
	if not await _failed_reload_reads_as_warning(): return
	if not await _guidance_replaces_the_warning_tone(): return
	print("STATUS_TONE_SMOKE_OK")
	quit(0)


func _failed_reload_reads_as_warning() -> bool:
	if not await _replace_endpoint("not-an-endpoint"): return false
	if not await _pointer_activate(_node("Setup/Selections/Fields/ReloadSetup") as Control): return false
	if not await _wait_for(func() -> bool: return _tone() == [&"DangerStatusPanel", &"DangerText"]):
		_fail("an unusable endpoint did not report a warning: %s %s" % [_status().text, _tone()])
		return false
	if not await _status_is_on_screen(): return false
	return await _capture_checkpoint("status-setup-failure")


func _guidance_replaces_the_warning_tone() -> bool:
	var failure := _status().text
	if not await _type_into_endpoint("x"): return false
	if not await _wait_for(func() -> bool: return _status().text.begins_with("Endpoint changed")):
		_fail("editing the endpoint did not replace the failure with guidance: " + _status().text)
		return false
	if not await _status_is_on_screen(): return false
	if not await _capture_checkpoint("status-endpoint-guidance"): return false
	if _tone() != [&"StatusPanel", &"StatusText"]:
		_fail("guidance kept the replaced failure's warning style (%s): %s" % [failure, _tone()])
		return false
	return true


func _status_is_on_screen() -> bool:
	var panel := _node("Status") as Control
	await _scroll_control_into_view(panel)
	if not panel.is_visible_in_tree() or not _control_is_fully_visible(panel):
		_fail("the status line is not on screen: " + _status().text)
		return false
	return true


func _tone() -> Array[StringName]:
	return [(_node("Status") as Control).theme_type_variation, _status().theme_type_variation]


func _replace_endpoint(text: String) -> bool:
	if not await _focus_endpoint(): return false
	if not await ui.select_all(): return false
	return await _type(text)


func _type_into_endpoint(text: String) -> bool:
	if not await _focus_endpoint(): return false
	if not await ui.press_key(KEY_END): return false
	return await _type(text)


func _focus_endpoint() -> bool:
	var endpoint := _node(ENDPOINT) as LineEdit
	if not await _pointer_activate(endpoint): return false
	return await _wait_for(func() -> bool: return endpoint.has_focus())


func _type(text: String) -> bool:
	var endpoint := _node(ENDPOINT) as LineEdit
	var before := endpoint.text
	for index in text.length():
		for pressed in [true, false]:
			var event := InputEventKey.new()
			event.unicode = text.unicode_at(index)
			event.pressed = pressed
			render_viewport.push_input(event, true)
		await process_frame
	if not endpoint.text.ends_with(text) or endpoint.text == before:
		_fail("the endpoint field did not accept typed text: " + endpoint.text)
		return false
	return true
