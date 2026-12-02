extends RefCounted

# Where a pile face's ink sits, from the face's own font, size and margins.
# Godot centres a text block by its line box inside the face's content rect; the capitals are
# 0.70 em tall (the pinned Barlow fonts' OS/2 sCapHeight), so the ink runs from the first line's
# cap top to the last line's baseline, drawn on a whole pixel. A pile's ink must be vertically centred on the pile within
# half a pixel, and clear of the face's visible frame (its border) by PADDING on every side.
const CAP_HEIGHT_EM := 0.70
const PADDING := 4.0
const CENTRE_TOLERANCE := 0.5

static func failure(face: Control, pile: Control) -> String:
	var ink := ink_rect(face)
	var frame := _frame(face, pile)
	var pile_rect := pile.get_global_rect()
	var drift := ink.get_center().y - pile_rect.get_center().y
	if absf(drift) > CENTRE_TOLERANCE:
		return "%s face %s sits %.2fpx %s centre of its pile" % [
			pile.name, face.text.c_escape(), absf(drift), "below" if drift > 0 else "above"]
	if not frame.grow(0.01).encloses(ink):
		return "%s face %s ink %s breaks its %dpx padding inside %s" % [
			pile.name, face.text.c_escape(), ink, int(PADDING), frame]
	return ""

static func ink_rect(face: Control) -> Rect2:
	var font: Font = face.get_theme_font("font")
	var size: int = face.get_theme_font_size("font_size")
	var style: StyleBox = face.get_theme_stylebox("normal")
	var lines: PackedStringArray = face.text.split("\n")
	var ascent := font.get_ascent(size)
	var line := ascent + font.get_descent(size)
	var spacing := float(face.get_theme_constant("line_spacing")) if face.has_theme_constant("line_spacing") else 0.0
	var rect := face.get_global_rect()
	var top := rect.position.y + style.get_margin(SIDE_TOP)
	var height := rect.size.y - style.get_margin(SIDE_TOP) - style.get_margin(SIDE_BOTTOM)
	var block := lines.size() * line + (lines.size() - 1) * spacing
	var block_top := top + (height - block) / 2.0
	# Glyphs are drawn on whole-pixel baselines, so the first baseline rounds as Godot draws it.
	var baseline := roundf(block_top + ascent)
	var ink_top := baseline - CAP_HEIGHT_EM * size
	var ink_bottom := baseline + (lines.size() - 1) * (line + spacing)
	var width := 0.0
	for text in lines:
		width = maxf(width, font.get_string_size(text, HORIZONTAL_ALIGNMENT_LEFT, -1, size).x)
	var left := rect.position.x + style.get_margin(SIDE_LEFT)
	var content := rect.size.x - style.get_margin(SIDE_LEFT) - style.get_margin(SIDE_RIGHT)
	return Rect2(left + (content - width) / 2.0, ink_top, width, ink_bottom - ink_top)

# The visible frame around a face: a button's own border, or the pile's for a plain caption.
static func _frame(face: Control, pile: Control) -> Rect2:
	var owner: Control = face if face is Button else pile
	var style: StyleBox = owner.get_theme_stylebox("normal" if face is Button else "panel")
	var border := 0.0
	if style is StyleBoxFlat:
		border = float(maxi(style.border_width_left, style.border_width_top))
	return owner.get_global_rect().grow(-(border + PADDING))
