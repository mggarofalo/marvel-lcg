extends "res://smoke/local_game_smoke.gd"

# The embedded game reads the content folder the runner names. Two folders in it cannot
# load; the setup sheet must say which, why, and what that means, without a hover, and
# must not say it while joining a table.
const Driver = preload("res://smoke/automation/ui_driver.gd")
var ui: RefCounted

func _run() -> void:
    if not _write_broken_folders(): return
    if not await _open_setup(load("res://Main.tscn") as PackedScene): return
    ui = Driver.new(main, render_viewport, _fail)
    if not await _notice_is_shown(): return
    if not await ui.expect_visible(ui.button("Start game")): return
    await _capture("refused-content-create-table")
    if not await ui.click(ui.button("Join a game")): return
    if not await ui.expect(func() -> bool: return ui.named("RefusedContent").all().is_empty(),
            "the notice is not shown while joining a table"): return
    await _capture("refused-content-join")
    if not await ui.click(ui.button("Create table")): return
    if not await ui.expect_visible(ui.text("2 content folders were not loaded")): return
    print("UI_ACCEPTANCE_OK refused_content_notice folders=2")
    quit(0)

func _write_broken_folders() -> bool:
    var content := OS.get_environment("MARVEL_CONTENT_DIRECTORY")
    if content.is_empty():
        _fail("the runner names no content folder")
        return false
    DirAccess.make_dir_recursive_absolute(content.path_join("empty_folder"))
    DirAccess.make_dir_recursive_absolute(content.path_join("homebrew_hero"))
    var cards := FileAccess.open(content.path_join("homebrew_hero").path_join("cards.json"), FileAccess.WRITE)
    cards.store_string('{"cards": [{"card_id": "brew_01", "name": "Brewer", "type": "Ally", "pack": "brew", "cost": "2"}]}')
    cards.close()
    return true

func _notice_is_shown() -> bool:
    if not await ui.expect_visible(ui.text("2 content folders were not loaded")): return false
    if not await ui.expect_visible(ui.text(
            "empty_folder: the folder has none of cards.json, setup.json and abilities.json\n"
            + "homebrew_hero: card 'brew_01' has unknown key 'cost'")): return false
    return await ui.expect_visible(ui.text(
            "Nothing from these folders is offered; everything else is available. "
            + "Content folders are read when the game starts, so restart after fixing one."))

func _capture(label: String) -> void:
    var folder := OS.get_environment("MARVEL_UI_EVIDENCE_DIRECTORY")
    if folder.is_empty() or DisplayServer.get_name() == "headless": return
    DirAccess.make_dir_recursive_absolute(folder)
    await RenderingServer.frame_post_draw
    render_viewport.get_texture().get_image().save_png(folder.path_join(label + ".png"))
