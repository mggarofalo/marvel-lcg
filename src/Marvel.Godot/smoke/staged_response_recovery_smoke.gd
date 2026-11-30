extends "res://smoke/staged_response_smoke.gd"

# A staged response always ends committed or explicitly rendered: stopping its playback commits it,
# and an Undo or Sync that returns no table leaves the staged accepted table rendered.


func _run() -> void:
	var path := OS.get_environment("MARVEL_STAGE_RECOVERY")
	var ok := false
	match path:
		"dismiss": ok = await _stopped_playback_commits_staged_response()
		"undo", "sync": ok = await _failed_history_change_keeps_staged_table(path)
		_: _fail("MARVEL_STAGE_RECOVERY must be dismiss, undo or sync")
	if not ok: return
	print("STAGED_RESPONSE_RECOVERY_OK path=%s" % path)
	quit(0)


func _probe() -> Node:
	var probe: Node = preload("res://smoke/StagedResponseRecoveryProbe.cs").new()
	root.add_child(probe)
	return probe


# The latest-result dismissal stops playback without finishing its cues. No supported layout exposes
# its control while a response is staged, so the probe runs it; the staged response must still commit.
func _stopped_playback_commits_staged_response() -> bool:
	motion_enabled = false
	if not await _open_window_game(): return false
	var before := _recipient_revision()
	if not await _start_observed_play():
		_fail("the drafted card play was not staged for playback")
		return false
	if not await _capture_checkpoint("staged-before-dismiss"): return false
	_probe().DismissLatestResult(main)
	var ended := await _wait_for(func(): return not bool(main.get_meta("response_staged", false)))
	if not await _capture_checkpoint("after-dismiss"): return false
	if not ended:
		_fail("stopping playback stranded the staged response on %s" % _status().text)
		return false
	if not await _assert_committed(before + 1): return false
	return await _assert_settled_payment()


func _failed_history_change_keeps_staged_table(path: String) -> bool:
	var before := await _stage_form_change()
	if before < 0: return false
	if not await _capture_checkpoint("staged-before-failed-" + path): return false
	# Fixture: the host stops admitting requests, so the next history request is proven not sent.
	_probe().CloseEmbeddedHost()
	if not await _request_unsent_history_change(path): return false
	if not await _capture_checkpoint("after-failed-" + path): return false
	if not await _assert_committed(before + 1): return false
	if _tabletop_card_named("Peter Parker") != null:
		_fail("a failed %s left the superseded alter-ego table on screen" % path)
		return false
	return true


# Returns the revision before the staged form change, or -1.
func _stage_form_change() -> int:
	motion_enabled = false
	if not await _open_window_game(): return -1
	if not await _set_history_drawer(true): return -1
	if not await _select_attached_action(IDENTITY, "Change Form"): return -1
	var before := _recipient_revision()
	var motion := _node("Toolbar/Motion") as CheckButton
	motion.button_pressed = true
	motion.toggled.emit(true)
	if not await _pointer_activate(_task_commit()): return -1
	if not await _wait_for(func(): return bool(main.get_meta("response_staged", false))):
		_fail("the accepted form change was not staged for playback")
		return -1
	return before


func _request_unsent_history_change(path: String) -> bool:
	var control := main.find_child("UndoLast", true, false) as Button if path == "undo" \
		else _node("Toolbar/Synchronize") as Button
	if control == null or control.disabled or not await _pointer_activate(control):
		_fail(path + " unavailable during accepted playback")
		return false
	if await _wait_for(func(): return _status().text.begins_with("UNDO NOT SENT") \
			or _status().text.begins_with("SYNC READ FAILED")):
		return true
	_fail("a failed %s left the table on %s" % [path, _status().text])
	return false


func _assert_committed(expected: int) -> bool:
	for _frame in range(12): await process_frame
	if bool(main.get_meta("response_staged", false)) or _status().text == "RESOLVING":
		_fail("staged response did not end: status=%s" % _status().text)
		return false
	if _recipient_revision() != expected:
		_fail("the table shows revision %d, not the accepted revision %d" % [_recipient_revision(), expected])
		return false
	return true
