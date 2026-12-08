extends "res://smoke/local_game_smoke_mulligan_selection.gd"

func _mulligan_result_and_payment_are_operable() -> bool:
	if not await _select_mulligan_cards():
		return false
	if not await _submit_mulligan():
		return false
	if not await _mulligan_result_is_operable():
		return false
	if OS.get_environment("MARVEL_SMOKE_TWO_PLAYER") == "true":
		if not await _collapse_mulligan_history_for_next_seat() \
				or not await _complete_second_opening_hand() \
				or not await _action_prompt_names_the_deciding_seat() \
				or not await _post_mulligan_desktop_resize_is_safe():
			return false
	if not await _post_mulligan_table_is_safe():
		return false
	var hand_card := _hand_surface().find_child(
		"ProceduralCard*", true, false) as Control
	if hand_card == null:
		_fail("the post-mulligan hand has no card for the pinned-inspector probe")
		return false
	if not await _pinned_inspector_mouse_filter_is_safe(hand_card):
		return false
	if not await _action_card_preview_is_safe():
		return false
	return await _direct_table_journey_is_operable()


func _post_mulligan_table_is_safe() -> bool:
	if not await _redesign_gate_post_mulligan_is_safe():
		return false
	return await _upcoming_stages_are_safe()


func _cooperative_seat_switch_is_safe() -> bool:
	var strip := main.find_child("SpatialSeatSummaries", true, false) as Control
	var switch_two := main.find_child("SeatSwitch1", true, false) as Button
	var switch_one := main.find_child("SeatSwitch0", true, false) as Button
	if strip == null or switch_two == null or switch_one == null \
			or not ("CAPTAIN MARVEL" in _visible_text(strip).to_upper() \
				or "CAROL DANVERS" in _visible_text(strip).to_upper()):
		_fail("the cooperative opening table has no public second-seat summary")
		return false
	if not await _pointer_activate(switch_two) \
			or not await _capture_checkpoint("inspect-other-seat-during-decision") \
			or not _inspected_seat_shows_its_own_hand() \
			or not _dock_control_reads("ContextualCommit", "Keep Spider-Man's hand"):
		return false
	switch_one = main.find_child("SeatSwitch0", true, false) as Button
	if switch_one == null or not await _pointer_activate(switch_one):
		return false
	return _deciding_seat_hand_is_restored() and _dock_control_reads("ContextualCommit", "Keep hand") \
		and await _capture_checkpoint("deciding-seat-shown-during-decision")


# While another seat is shown during the first player's action prompt, the task dock
# names the deciding seat; returning to that seat restores the plain wording.
func _action_prompt_names_the_deciding_seat() -> bool:
	if not await _show_seat(1) \
			or not await _capture_checkpoint("inspect-other-seat-during-action") \
			or not _dock_control_reads("ContextualDecline", "Spider-Man: End turn"):
		return false
	return await _show_seat(0) and _dock_control_reads("ContextualDecline", "End turn") \
		and await _capture_checkpoint("deciding-seat-shown-during-action")


func _show_seat(seat: int) -> bool:
	var switch := _visible_seat_switch(seat)
	if switch == null or not await _pointer_activate(switch) \
			or not await _wait_for(func() -> bool: return _expanded_seat() == seat):
		_fail("the table did not expand seat %d" % seat)
		return false
	return true


# A decision control reads exactly as expected and its words fit inside the task dock.
func _dock_control_reads(node_name: String, expected: String) -> bool:
	var control := _live_node(node_name) as Button
	var text := control.text if control != null else "none"
	if text == expected and _fits_task_dock(control):
		return true
	_fail("%s reads %s (expected %s, fits=%s)" % [
		node_name, text, expected, control != null and _fits_task_dock(control)])
	return false


func _fits_task_dock(control: Button) -> bool:
	var dock: Node = control
	while dock != null and not dock is ScrollContainer:
		dock = dock.get_parent()
	var needed := control.get_combined_minimum_size()
	return dock != null and needed.x <= control.size.x + 0.5 and needed.y <= control.size.y + 0.5 \
		and (dock as Control).get_global_rect().grow(0.5).encloses(control.get_global_rect())


# The inspected seat shows its own hand, never the deciding seat's, and names who is answering by
# the same public seat name the decision controls use.
func _inspected_seat_shows_its_own_hand() -> bool:
	var heading := _hand_heading()
	var seat := _expanded_seat()
	var text := heading.text.to_lower() if heading != null else "none"
	if seat == 1 and text.begins_with(_hand_caption_start(1, false)) \
			and text.ends_with(" · %s is answering" % _seated_hero(0).to_lower()) and not "player" in text \
			and _seat_tiles_use_public_names() \
			and _live_node("MulliganStage") == null and _task_commit() != null:
		return true
	_fail("inspecting another seat did not show that seat's own hand: " \
			+ "expanded=%d heading=%s tiles=%s stage=%s submit=%s" % [
			seat, text, _seat_tiles_use_public_names(), _live_node("MulliganStage") != null, _task_commit() != null])
	return false


# The seat rail names each seat as the caption and the decision controls do, whichever form is face up.
func _seat_tiles_use_public_names() -> bool:
	for seat in 2:
		var tile := _visible_seat_switch(seat)
		if tile == null or tile.accessibility_name != _seated_hero(seat):
			return false
	return true


# Returning to the deciding seat brings its hand, its staging column and its decision back.
func _deciding_seat_hand_is_restored() -> bool:
	var heading := _hand_heading()
	var text := heading.text.to_lower() if heading != null else "none"
	var destination := main.find_child("PileEmptyPlayerDiscard", true, false) as Control
	if destination == null:
		destination = main.find_child("ExpandedDiscardPile", true, false) as Control
	var cards := 0
	for candidate in _hand_surface().find_children(
			"ProceduralCard*", "PanelContainer", true, false):
		if candidate.has_meta("spatial_hand_index"):
			cards += 1
	var anchored := destination != null and _hand_surface().is_ancestor_of(destination)
	if _expanded_seat() == 0 and text.begins_with(_hand_caption_start(0, true)) \
			and not "is answering" in text and _live_node("MulliganStage") != null \
			and anchored and cards == 6 and _task_commit() != null:
		return true
	_fail("returning to the deciding seat did not restore its opening hand: " \
			+ "expanded=%d heading=%s stage=%s discard=%s hand_cards=%d submit=%s" % [
			_expanded_seat(), text, _live_node("MulliganStage") != null, anchored, cards,
			_task_commit() != null])
	return false


func _expanded_seat() -> int:
	var expanded := _expanded_seat_surface()
	return int(expanded.get_meta("expanded_seat", -1)) if expanded != null else -1


func _live_node(node_name: String) -> Node:
	for candidate in main.find_children(node_name, "", true, false):
		if is_instance_valid(candidate) and not candidate.is_queued_for_deletion() \
				and candidate is CanvasItem and (candidate as CanvasItem).is_visible_in_tree():
			return candidate
	return null


func _submit_mulligan() -> bool:
	var submit := _task_commit()
	if submit == null or submit.disabled or not ("redraw" in submit.text.to_lower() or "keep hand" in submit.text.to_lower()):
		_fail("the three-card mulligan cannot be submitted")
		return false
	if not await _pointer_activate(submit):
		return false
	if OS.get_environment("MARVEL_SMOKE_TWO_PLAYER") == "true":
		if not await _wait_for(func() -> bool:
			var heading := _hand_heading()
			return heading != null and heading.text.to_lower().begins_with(_hand_caption_start(1, true)) \
				and main.find_child("MulliganStage", true, false) != null):
			_fail("the first player's submission did not hand the opening decision to player 2")
			return false
		return _hand_sits_on_expanded_mat()
	if not await _wait_for(func() -> bool:
		return _attached(_attached_name(IDENTITY, "Action")) != null):
		_fail("the seeded mulligan did not reach the player-action affordances")
		return false
	return await _protected_mulligan_undo_is_explained()


# The hand row belongs to the expanded player mat above it. Returning to the
# answering seat earlier must not leave that seat's mat over the next seat's hand.
func _hand_sits_on_expanded_mat() -> bool:
	var heading := _hand_heading()
	var expanded := _expanded_seat_surface()
	var seat := int(expanded.get_meta("expanded_seat", -1)) if expanded != null else -1
	if heading == null or seat < 0 \
			or not heading.text.to_lower().begins_with(_hand_caption_start(seat, false).trim_suffix("hand")):
		_fail("the hand is not under its own player mat: expanded seat=%d heading=%s" % [
			seat, heading.text if heading != null else "none"])
		return false
	return true


func _protected_mulligan_undo_is_explained() -> bool:
	if not await _set_history_drawer(true): return false
	var undo := main.find_child("UndoLast", true, false) as Button
	var reason := main.find_child("UndoReason", true, false) as Label
	if undo == null or not undo.disabled or reason == null or not reason.is_visible_in_tree() \
			or "exposed information" not in reason.text:
		_fail("replacing opening cards did not visibly explain its information-protected undo boundary")
		return false
	if not render_viewport.get_visible_rect().encloses(reason.get_global_rect()):
		_fail("the protected undo explanation is clipped outside the viewport")
		return false
	return await _set_history_drawer(false)


func _complete_second_opening_hand() -> bool:
	if not await _wait_for_result_motion(): return false
	var second_card: Control = null
	for candidate in _hand_surface().find_children("ProceduralCard*", "", true, false):
		if candidate.has_meta("spatial_hand_index"):
			second_card = candidate as Control
			break
	if second_card == null or not await _keyboard_stage_card(second_card):
		_fail("second player's opening hand has no keyboard staging card")
		return false
	var submit := _task_commit()
	if submit == null or submit.disabled or not ("redraw" in submit.text.to_lower() or "keep hand" in submit.text.to_lower()):
		_fail("the second player's selected mulligan cannot be submitted once")
		return false
	if not await _pointer_activate(submit):
		return false
	if not await _wait_for_result_motion(): return false
	return await _restore_player_one_after_mulligan()


func _restore_player_one_after_mulligan() -> bool:
	var player_one := _visible_seat_switch(0)
	if player_one != null and not player_one.disabled and not await _pointer_activate(player_one):
		_fail("the completed cooperative mulligan could not restore player one's tableau")
		return false
	if not await _wait_for(func() -> bool:
		var caption := _expanded_seat_surface()
		return caption != null and int(caption.get_meta("expanded_seat", -1)) == 0):
		_fail("the action owner was not restored as the expanded tableau")
		return false
	if not await _wait_for(func() -> bool:
		return _attached(_attached_name(IDENTITY, "Action")) != null):
		_fail("the completed cooperative mulligan did not expose player one's actions")
		return false
	return true


func _wait_for_result_motion() -> bool:
	# Result cues can focus either tableau. Acquire input controls only after
	# the public playback state settles and its queued layout has run.
	if not await _wait_for(func() -> bool:
		var skip := main.find_child("Skip", true, false) as Button
		return (skip != null and skip.disabled
			and not bool(main.get_meta("response_staged", false))
			and not _status().text.begins_with("DECISION SENT"))):
		_fail("the mulligan result animation did not finish")
		return false
	await process_frame
	return true


func _collapse_mulligan_history_for_next_seat() -> bool:
	var history := _node("Play/Prompt/Margin/Stack/Workbench/History/HistoryOccurrences") as Control
	var chronology := str(history.get_meta("chronology", ""))
	var revision := str((_node("Toolbar/SyncStatus") as Label).get_meta("response_revision", -1))
	if not await _set_history_drawer(false): return false
	var heading := _hand_heading()
	if history.is_visible_in_tree() or str(history.get_meta("chronology", "")) != chronology \
			or str((_node("Toolbar/SyncStatus") as Label).get_meta("response_revision", -1)) != revision \
			or heading == null or not heading.text.to_lower().begins_with(_hand_caption_start(1, true)):
		_fail("collapsing the first mulligan account lost its receipt or changed the next seat's decision")
		return false
	return true


func _mulligan_result_is_operable() -> bool:
	if not await _set_mulligan_history_expanded(true):
		return false
	var history := _node("Play/Prompt/Margin/Stack/Workbench/History/HistoryOccurrences") as Control
	var latest := main.find_child("LatestResult", true, false) as Label
	var summary := str(history.get_meta("chronology", "")) + " " + (latest.text if latest != null else "")
	if "Avengers Mansion" not in summary or "Aunt May" not in summary \
			or "Swinging Web Kick" not in summary:
		_fail("the expanded history omits the discarded cards: %s" % summary)
		return false
	if "Daredevil" not in summary or "Black Cat" not in summary or "Jessica Jones" not in summary:
		_fail("the expanded history omits the drawn cards: %s" % summary)
		return false
	await process_frame
	await process_frame
	var surface := main.find_child("AstraTableSurface", true, false) as Control
	var prompt := _node("Play/Prompt") as Control
	var viewport_rect := Rect2(Vector2.ZERO, main.size)
	var surface_rect := surface.get_global_rect() if surface != null else Rect2()
	var prompt_rect := prompt.get_global_rect() if prompt != null else Rect2()
	if surface == null or prompt == null \
			or surface_rect.position.x < viewport_rect.position.x - 0.5 \
			or surface_rect.end.x > viewport_rect.end.x + 0.5 \
			or prompt_rect.position.x < viewport_rect.position.x - 0.5 \
			or prompt_rect.end.x > viewport_rect.end.x + 0.5:
		_fail("expanded history displaced the table or drawer: table=%s history=%s viewport=%s" % [
			surface_rect,
			prompt_rect,
			viewport_rect,
		])
		return false
	if OS.get_environment("MARVEL_SMOKE_TWO_PLAYER") == "true" and not _hand_sits_on_expanded_mat():
		return false
	if not await _capture_checkpoint("mulligan-result"):
		return false
	return await _set_mulligan_history_expanded(false)


func _set_mulligan_history_expanded(expanded: bool) -> bool:
	# Observe each public transition before sending another toggle. Visibility
	# alone can still describe the previous deferred layout.
	if not await _wait_for(func() -> bool:
		return _mulligan_history_matches(not expanded)):
		_fail("history did not settle before its mulligan toggle")
		return false
	var drawer := main.find_child("ToggleHistory", true, false) as Button
	var pressed := [0]
	var buttons := [0, 0]
	var observe := func() -> void: pressed[0] += 1
	var down := func() -> void: buttons[0] += 1
	var up := func() -> void: buttons[1] += 1
	drawer.pressed.connect(observe)
	drawer.button_down.connect(down)
	drawer.button_up.connect(up)
	var activated := await _activate_exposed_control_point(drawer)
	drawer.pressed.disconnect(observe)
	drawer.button_down.disconnect(down)
	drawer.button_up.disconnect(up)
	var hovered := render_viewport.gui_get_hovered_control()
	print("MULLIGAN_HISTORY_TOGGLE expanded=%s activated=%s pressed=%d down=%d up=%d caption=%s rect=%s hovered=%s button_hovered=%s" % [
		expanded, activated, pressed[0], buttons[0], buttons[1], drawer.text,
		drawer.get_global_rect(), hovered.name if hovered != null else "none",
		drawer.is_hovered()])
	if not activated or pressed[0] != 1:
		_fail("the mulligan history toggle did not receive exactly one pointer activation")
		return false
	if not await _wait_for(func() -> bool:
		return _mulligan_history_matches(expanded)):
		_fail("history did not reach its requested mulligan layout")
		return false
	return true


func _mulligan_history_matches(expanded: bool) -> bool:
	var drawer := main.find_child("ToggleHistory", true, false) as Button
	var history := _node("Play/Prompt/Margin/Stack/Workbench/History/HistoryOccurrences") as Control
	return drawer != null and history != null \
		and bool((_node("Play/Prompt") as Control).get_meta("history_drawer_expanded", false)) == expanded \
		and history.is_visible_in_tree() == expanded


func _result_toggle_is_operable(summary: Label) -> bool:
	var toggle := _node(
		"Play/Prompt/Margin/Stack/Workbench/Action/LastResult/Margin/Copy/Header/Toggle") as Button
	if summary.visible or toggle.text != "Expand":
		_fail("the transient result does not begin compact and inspectable")
		return false
	if not await _activate_exposed_control_point(toggle):
		return false
	if not summary.visible or toggle.text != "Collapse":
		_fail("the transient result cannot be expanded")
		return false
	if not await _activate_exposed_control_point(toggle):
		return false
	if summary.visible or toggle.text != "Expand":
		_fail("the transient result cannot be collapsed")
		return false
	return true


func _start_web_shooter_draft() -> bool:
	var web_shooter := _web_shooter_action()
	if web_shooter == null and not await _open_card_play_menu():
		return false
	web_shooter = _web_shooter_action()
	if web_shooter == null or web_shooter.disabled:
		_fail("Web-Shooter is not playable after the mulligan")
		return false
	if _web_shooter_draft_is_prepared():
		_fail("the isolated preview probe leaked its Web-Shooter draft into payment")
		return false
	if not await _pointer_activate(web_shooter):
		return false
	if not await _wait_for_web_shooter_draft(
		"the post-mulligan action draft is not Play Web-Shooter"):
		return false
	await process_frame
	await process_frame
	if not _web_shooter_draft_is_prepared():
		_fail("the post-mulligan action draft changed before Web-Shooter payment")
		return false
	var result := _node("Play/Prompt/Margin/Stack/Workbench/Action/LastResult") as Control
	if result.visible:
		_fail("opening a new draft did not clear the transient result")
		return false
	return true


func _payment_is_keyboard_operable() -> bool:
	if not _web_shooter_draft_is_prepared():
		_fail("the payment controls are not bound to the prepared Play Web-Shooter draft")
		return false
	var generators := _decision().find_children("Resource*", "Button", true, false)
	if generators.is_empty():
		_fail("Web-Shooter exposes no post-mulligan payment generators")
		return false
	var generator := generators[0] as Button
	generator.grab_focus()
	await process_frame
	await process_frame
	if not _web_shooter_draft_is_prepared():
		_fail("the prepared Play Web-Shooter draft changed while payment focus settled")
		return false
	if render_viewport.gui_get_focus_owner() != generator:
		_fail("Web-Shooter's post-mulligan resource control cannot receive focus")
		return false
	if _visible_control_rect(generator).size.y < _scaled_metric(24):
		_fail("Web-Shooter's post-mulligan resource control is clipped")
		return false
	var press := InputEventAction.new()
	press.action = &"ui_accept"
	press.pressed = true
	render_viewport.push_input(press)
	await process_frame
	press.pressed = false
	render_viewport.push_input(press)
	await process_frame
	await process_frame
	if not _web_shooter_draft_is_prepared():
		_fail("the prepared Play Web-Shooter draft changed while payment was entered")
		return false
	var progress := _node("Play/Prompt/Margin/Stack/PromptHeader/Progress") as Label
	if "PAYMENT 1/1 ICONS" not in progress.text or "READY" not in progress.text:
		_fail("Peter Parker's post-mulligan resource cannot complete Web-Shooter's payment")
		return false
	return await _capture_checkpoint("post-mulligan-payment")
