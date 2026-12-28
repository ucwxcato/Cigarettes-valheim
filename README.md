# Cigarettes With Buffs

![The five cigs up close and in a viking's mouth: Meadows Lights, Swamp Menthols, Frost Menthols, Plains Reds and the Yggdrasil Cigar](https://raw.githubusercontent.com/ucwxcato/Cigarettes-valheim/main/assets/previews/variants.png)

Craft a cigarette, stick it in your viking's mouth and enjoy a small buff while it burns. Five kinds, from a humble dandelion roll-up to a glowing Yggdrasil cigar.

## Install

- **Server or host:** required.
- **Players:** only those who want cigs. Players without the mod, including on console, can still join. They just don't see cigs or smoke.

1. Install with Gale or another Thunderstore mod manager. BepInEx and Jotunn install with it.
2. Start Valheim.

To install by hand, install BepInExPack and Jotunn, then put `CigarettesWithBuffs.dll` in `BepInEx/plugins/CigarettesWithBuffs/`.

## Use

| Cig | Ingredients | Made at | Effect | Burns for |
|---|---|---|---|---|
| Meadows Lights | 2 Dandelion, 1 Resin | Workbench 1 | +25% stamina regen | 5 min |
| Swamp Menthols | 1 Guck, 2 Dandelion | Workbench 2 | Resistant to poison, and you glow green | 5 min |
| Frost Menthols | 1 Freeze gland, 2 Dandelion | Workbench 3 | Resistant to frost, and keeps off the cold | 5 min |
| Plains Reds | 3 Cloudberries, 2 Dandelion | Workbench 4 | +60% stamina regen | 5 min |
| Yggdrasil Cigar | 3 Sap, 4 Dandelion | Galdr table | +50% eitr regen | 10 min |

Equip a cig to light it. It goes in the trinket slot and appears in your mouth, even with a helmet on. Take it out to save the rest for later.

Cigs can't be repaired, and they can't go in chests, carts or ships. You keep them when you die. This protects them: a player without the mod could otherwise delete them by using the same chest.

## Settings

The config file is `BepInEx/config/catos.cigaretteswithbuffs.cfg`. It appears after the first start.

| Setting | Default | What it does |
|---|---|---|
| `General` / `Enabled` | `true` | Turns the mod on or off. Needs a restart |
| Each cig / `Recipe` | see above | Ingredients. The server decides |
| Each cig / `BurnSeconds` | `300`, cigar `600` | Burn time while worn. The server decides |
| `Meadows Lights`, `Plains Reds` / `StaminaRegenBonus` | `0.25`, `0.6` | Extra stamina regen. The server decides |
| `Yggdrasil Cigar` / `EitrRegenBonus` | `0.5` | Extra eitr regen. The server decides |
| `Visuals` / `SmokeAmount` | `1` | Smoke trail and exhaled puffs on your screen. 0 turns them off |
| `Visuals` / `HazeAmount` | `1` | Faint haze around smokers on your screen. 0 turns it off |
| `Visuals` / `MouthOffset`, `MouthRotation` | | Position and angle of the cig on your screen |

The world's durability setting also changes the burn time.

## Credits

The cigarette model is based on ["Cigarette - daily3D"](https://sketchfab.com/3d-models/cigarette-daily3d-eff40b1550e0466a9c3273a519139143) by [RomanMaksy](https://sketchfab.com/RomanMaksy), licensed under [CC BY 4.0](http://creativecommons.org/licenses/by/4.0/). Changes: converted to another format, rescaled, reshaped and repainted for the variants, textures reduced, and normal and roughness maps removed. The icons are renders of the same model.
