# GK Potions (Graveyard Keeper mod)

A BepInEx 5 plugin that adds two tonics to the bottom of the screen: a blue **energy tonic** and a red **health tonic**. Click one and that bar is full again.

## In game

* Each tonic has its own slot to the left of the hotbar: the energy tonic is nearest the hotbar and the health tonic is to its left. If [GK Bone Steed](https://github.com/phrenzia/gk-bone-steed) is installed, both go left of the mount slot.
* **Click a tonic** to refill that bar to the maximum. The game's own "+N" energy or health bubble pops up, and the slot flashes in the potion's colour.
* **Hover a tonic** to see that bar's current value (for example `52/100`).
* When a bar is already full, its flask is greyed out and clicking it just tells you so.
* There's no hotkey and no limit: they can be used as often as you like.
* Clicking a tonic doesn't swing your tool or walk the Keeper.

The flasks are pixel art drawn in code, so there are no image files to ship. Each has a cork, a parchment label, and bubbles rising through the same blue or red as the game's energy and health bars.

## Building

Needs the .NET SDK (8+). `dotnet build -c Release` builds and copies the DLL into
`<game>/BepInEx/plugins/GKEnergyPotion/`. If the game is installed elsewhere, pass `-p:GameDir="D:\path\to\Graveyard Keeper"`.

The plugin files keep their original name, `GKEnergyPotion`, so updating replaces the copy you already have.

## Uninstall

Delete `BepInEx/plugins/GKEnergyPotion`.
