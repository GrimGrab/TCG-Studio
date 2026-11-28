package main

import (
	"tcgstudio/internal/packsim"
	"tcgstudio/internal/setfmt"
)

// SimulatePack opens n packs of the set's pack packID the way the mod does (Packs tab → Simulate). It takes the editor's
// unsaved set, so the result follows edits before Save; nothing is written.
func (a *App) SimulatePack(set setfmt.Set, packID string, n int, seed int64) (*packsim.Result, error) {
	return packsim.Simulate(&set, packID, n, seed)
}
