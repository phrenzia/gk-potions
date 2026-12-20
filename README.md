# GK Energy Potion (Graveyard Keeper mod)

A BepInEx 5 plugin that adds an energy tonic to the bottom of the screen. Click it and your energy bar is full again.

## In game

* The potion sits in its own slot to the left of the hotbar. If [GK Bone Steed](https://github.com/phrenzia/gk-bone-steed) is installed, it goes left of the mount slot.
* **Click it** to refill your energy to the maximum. The game's own "+N energy" bubble pops up and the slot flashes blue.
* **Hover it** to see your energy (for example `52/100`).
* When your energy is already full, the flask is greyed out and clicking it just tells you so.
* There's no hotkey and no limit: it can be used as often as you like.
* Clicking the potion doesn't swing your tool or walk the Keeper.

The flask is pixel art drawn in code, so there are no image files to ship. It has a cork, a parchment label, and bubbles rising through the same blue as the energy bar.

## Building

Needs the .NET SDK (8+). `dotnet build -c Release` builds and copies the DLL into
`<game>/BepInEx/plugins/GKEnergyPotion/`. If the game is installed elsewhere, pass `-p:GameDir="D:\path\to\Graveyard Keeper"`.

## Uninstall

Delete `BepInEx/plugins/GKEnergyPotion`.
