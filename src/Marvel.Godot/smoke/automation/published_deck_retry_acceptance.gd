extends "res://smoke/local_game_smoke.gd"

# The published-deck browser's first search also loads its search options. With
# MarvelCDB unreachable that search fails; pressing Search must try again rather
# than wait for options that are no longer loading. The native manifest sets HTTPS_PROXY to
# http://127.0.0.1:<port>: this script listens there and answers every tunnel request
# with 502 Bad Gateway, so each search attempt is observed as one proxy connection and
# then fails. The proxy must answer rather than drop the connection: .NET resends a
# request whose connection closes before any response, so a dropped tunnel is seen
# as a timing-dependent number of connections (up to 16 per search on Linux).
const Driver = preload("res://smoke/automation/ui_driver.gd")
const REFUSAL := "HTTP/1.1 502 Bad Gateway\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"
var ui: RefCounted
var proxy := TCPServer.new()
var attempts := 0
# Each accepted connection whose tunnel request has not been read in full, with the bytes so far.
var tunnels := {}

func _run() -> void:
    var port := int(OS.get_environment("HTTPS_PROXY").get_slice(":", 2))
    if port <= 0 or proxy.listen(port, "127.0.0.1") != OK:
        _fail("set HTTPS_PROXY to http://127.0.0.1:<free port> so MarvelCDB is unreachable")
        return
    if DisplayServer.get_name() != "headless":
        OS.set_environment("MARVEL_SMOKE_CAPTURE_DIR", OS.get_environment("MARVEL_UI_EVIDENCE_DIRECTORY"))
    render_viewport.gui_embed_subwindows = true
    if not await _open_setup(load("res://Main.tscn") as PackedScene): return
    ui = Driver.new(main, render_viewport, _fail)
    if not await _open_browser(): return
    if not await _retry(): return
    proxy.stop()
    print("UI_ACCEPTANCE_OK published_deck_retry attempts=%d status=%s" % [attempts, _browser_status()])
    quit(0)

func _open_browser() -> bool:
    if not await ui.click_revealed(ui.button("Deck library")): return false
    # Opening the library first reads the whole card catalog from the host, which has
    # taken 1.5-3.6 s on a busy workstation; the 30 s bound is our choice for that load.
    var use_deck: RefCounted = ui.button("Use deck")
    if not await ui.expect(func() -> bool: return use_deck.all().size() == 1,
            "exactly one visible " + use_deck.description, 30000): return false
    # The deck library and its popups are embedded windows; scope each locator to one.
    if not await ui.click(_in("Deck library", "Deck ▾")): return false
    if not await ui.click(_in("Deck actions", "Import…")): return false
    return await ui.click(_in("Import a deck", "Find published decks…"))

func _retry() -> bool:
    if not await ui.expect(func() -> bool: return _refuse() == 1 and _failed(),
            "the first search reaches the network once and reports its failure", 30000): return false
    if not await _capture_checkpoint("published-search-options-unavailable"): return false
    if not await ui.click(_in("Find published MarvelCDB decks", "Search published decks")): return false
    if not await ui.expect(func() -> bool: return _refuse() == 2 or _browser_status().begins_with("Wait for"),
            "Search either retries or answers without a request", 30000): return false
    if attempts != 2:
        await _capture_checkpoint("published-search-not-retried")
        _fail("Search answered '%s' instead of retrying the failed options load" % _browser_status())
        return false
    if not await ui.expect(func() -> bool: _refuse(); return _failed(),
            "the retried search reports its failure", 30000): return false
    return await _capture_checkpoint("published-search-retried")

# Accepts every pending proxy connection and refuses each tunnel request once it has
# been read in full, returning the count of connections so far.
func _refuse() -> int:
    while proxy.is_connection_available():
        tunnels[proxy.take_connection()] = PackedByteArray()
        attempts += 1
    for peer: StreamPeerTCP in tunnels.keys():
        peer.poll()
        if peer.get_status() != StreamPeerTCP.STATUS_CONNECTED:
            tunnels.erase(peer)
            continue
        var received: PackedByteArray = tunnels[peer]
        var available := peer.get_available_bytes()
        if available > 0:
            received.append_array(peer.get_data(available)[1])
            tunnels[peer] = received
        if received.get_string_from_ascii().contains("\r\n\r\n"):
            peer.put_data(REFUSAL.to_ascii_buffer())
            peer.disconnect_from_host()
            tunnels.erase(peer)
    return attempts

func _failed() -> bool:
    return _browser_status().begins_with("Search failed:") or _browser_status().begins_with("Search cancelled")

# A button scoped to the visible window with this title. The window is resolved
# when the locator is queried, so it may still be opening when the step starts.
func _in(title: String, text: String) -> RefCounted:
    var Locator = Driver.Locator
    return Locator.new(main, "button '%s' in '%s'" % [text, title], func(node: Control) -> bool:
        return node is Button and node.text == text and node.get_window() == _window(title))

func _window(title: String) -> Window:
    if not is_instance_valid(main): return null
    for node in main.find_children("*", "Window", true, false):
        var window := node as Window
        if window.title == title and window.visible: return window
    return null

func _browser_status() -> String:
    var browser := _window("Find published MarvelCDB decks")
    if browser == null: return ""
    for label in browser.find_children("*", "Label", true, false):
        var text: String = (label as Label).text
        if text.begins_with("Search") or text.begins_with("Wait for") or text.begins_with("Select at least"):
            return text
    return ""
