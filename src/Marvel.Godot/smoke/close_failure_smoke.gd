extends "res://smoke/local_game_smoke.gd"

var closing := false
var started := 0
var timed_out := false

func _run() -> void:
	if not await _open_setup(load("res://Main.tscn") as PackedScene): return
	var probe: Node = preload("res://smoke/CloseFailureNativeProbe.cs").new()
	root.add_child(probe)
	probe.FailHostRelease(main)
	# A host release that fails must still quit; a repeated close while it drains is ignored.
	closing = true
	started = Time.get_ticks_msec()
	main.tree_exiting.connect(func(): if not timed_out: print("CLOSE_FAILURE_SMOKE_OK"))
	root.emit_signal("close_requested")
	root.emit_signal("close_requested")
	if auto_accept_quit:
		_fail("normal close bypassed the host release")

func _process(_delta: float) -> bool:
	if closing and not timed_out and Time.get_ticks_msec() - started > 10000:
		timed_out = true
		_fail("a failed host release left the window unable to close")
	return false
