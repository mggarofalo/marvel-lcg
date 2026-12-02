extends "res://smoke/local_game_smoke.gd"

# A resize lays the table out and defers its timeline fit to the end of the frame.
# Freeing Main in that same frame reproduces a window closing between the layout and
# the fit: the deferred fit must leave the freed table alone. A fit that reaches the
# freed board raises ObjectDisposedException, which the native gate's diagnostics reject.
func _run() -> void:
	if not await _open_setup(load("res://Main.tscn") as PackedScene): return
	await _configure_seeded_game()
	if not await _pointer_activate(_button_named("Start game")): return
	if not await _wait_for(func() -> bool: return _button_named("Keep hand") != null):
		_fail("opening hand did not arrive")
		return
	main.size += Vector2(1, 0)
	main.free()
	main = null
	for frame in range(4): await process_frame
	print("LAYOUT_TEARDOWN_SMOKE_OK")
	quit(0)
