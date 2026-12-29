# Cigarettes With Buffs

![The five cigs up close and in a viking's mouth: Meadows Lights, Swamp Menthols, Frost Menthols, Plains Reds and the Yggdrasil Cigar](https://raw.githubusercontent.com/ucwxcato/Cigarettes-valheim/main/assets/previews/variants.png)

![Four more cigs up close and in a viking's mouth: Blueberry Blunt, Salty Seadog, Ashen Cheroot and Northern Lights](https://raw.githubusercontent.com/ucwxcato/Cigarettes-valheim/main/assets/previews/variants2.png)

Craft a cigarette, stick it in your viking's mouth and enjoy a small buff while it burns. There are nine kinds, from a humble dandelion roll-up to a twist of northern lights, plus a carved pipe you can refill with different herbs.

## The cigs

### Meadows Lights

![A bearded viking with a white cigarette in their mouth, smoke rising from the lit tip](https://raw.githubusercontent.com/ucwxcato/Cigarettes-valheim/main/assets/screenshots/meadowslights.png)

Hand-rolled dandelion, smooth and mild. **+25% stamina regen** for 5 minutes.

### Swamp Menthols

![A viking glowing green, with a crooked green cigarette in their mouth](https://raw.githubusercontent.com/ucwxcato/Cigarettes-valheim/main/assets/screenshots/swampcig.png)

Rolled in guck and a bit crooked. **-50% poison damage** for 5 minutes, and you glow green.

### Frost Menthols

![A viking in the dark with an icy white cigarette and a glowing blue tip](https://raw.githubusercontent.com/ucwxcato/Cigarettes-valheim/main/assets/screenshots/frostcig.png)

Covered in tiny icicles. **-50% frost damage** for 5 minutes, and it keeps off the cold in the Mountains.

### Plains Reds

![A viking by the water with a thick cigarette with a red filter](https://raw.githubusercontent.com/ucwxcato/Cigarettes-valheim/main/assets/screenshots/plainscig.png)

Thicker, with heavier smoke. **+60% stamina regen** for 5 minutes.

### Yggdrasil Cigar

![A viking with a fat brown cigar with a gold band and a golden tip](https://raw.githubusercontent.com/ucwxcato/Cigarettes-valheim/main/assets/screenshots/yggdrasilcigar.png)

A fat cigar with glowing runes, golden smoke and sparkles. **+50% eitr regen** for 10 minutes.

### Blueberry Blunt

Fat, purple and with real berries stuck to it. **+40% health regen** for 5 minutes.

### Salty Seadog

Sailor stripes, a bit of rope and a few barnacles. **The wind stays behind the ship you are on** for 5 minutes. It works for passengers too, even if the player steering doesn't have the mod.

### Ashen Cheroot

Charred, cracked and dropping embers. **-50% fire damage** for 5 minutes.

### Northern Lights

Starry paper with green and violet smoke. **+10% movement speed** for 5 minutes.

## The pipe

![A bearded viking at night with a carved pipe in their mouth, blue smoke rising from the bowl](https://raw.githubusercontent.com/ucwxcato/Cigarettes-valheim/main/assets/screenshots/refillable-pipe.png)

Craft a **Carved Pipe** once and keep it. The herb you put in it decides the buff and the color of the smoke.

1. Drag at least 3 of a herb onto the pipe in your inventory. It takes 3.
2. Equip the pipe to light it. Take it out to save the rest for later.
3. When the bowl is empty the pipe goes out, but stays in your mouth. Fill it again whenever you like.

To switch herbs, drag a different one onto the pipe. What was left in the bowl is lost.

| Herb | Effect | Smoke |
|---|---|---|
| 3 Dandelion | Running costs 20% less stamina | Pale white |
| 3 Thistle | 30% less noise, and harder to see while sneaking | Blue |
| 3 Barley | +50 carry weight | Golden |
| 3 Cloudberries | Skills go up 20% faster | Orange |
| 3 Magecap | -50% fall damage | Purple |

A bowl burns for 10 minutes. The pipe is made from 5 Fine wood and 2 Bone fragments at a level 2 workbench.

## Install

- **Server or host:** required.
- **Players:** only those who want to smoke. Players without the mod, including on console, can still join. They just don't see cigs, pipes or smoke.

1. Install with Gale or another Thunderstore mod manager. BepInEx and Jotunn install with it.
2. Start Valheim.

To install by hand, install BepInExPack and Jotunn, then put `CigarettesWithBuffs.dll` in `BepInEx/plugins/CigarettesWithBuffs/`.

## Crafting and use

| Cig | Ingredients | Made at | Effect | Burns for |
|---|---|---|---|---|
| Meadows Lights | 2 Dandelion, 1 Resin | Workbench 1 | +25% stamina regen | 5 min |
| Swamp Menthols | 1 Guck, 2 Dandelion | Workbench 2 | -50% poison damage, and you glow green | 5 min |
| Frost Menthols | 1 Freeze gland, 2 Dandelion | Workbench 3 | -50% frost damage, and keeps off the cold | 5 min |
| Plains Reds | 3 Cloudberries, 2 Dandelion | Workbench 4 | +60% stamina regen | 5 min |
| Yggdrasil Cigar | 3 Sap, 4 Dandelion | Galdr table | +50% eitr regen | 10 min |
| Blueberry Blunt | 3 Blueberries, 2 Dandelion | Workbench 2 | +40% health regen | 5 min |
| Salty Seadog | 2 Chitin, 2 Dandelion | Workbench 3 | Wind stays behind your ship | 5 min |
| Ashen Cheroot | 2 Fiddlehead, 2 Dandelion | Workbench 5 | -50% fire damage | 5 min |
| Northern Lights | 3 Lingonberries, 2 Dandelion | Workbench 5 | +10% movement speed | 5 min |

Equip a cig to light it. It goes in the trinket slot and appears in your mouth, even with a helmet on. Take it out to save the rest for later.

Cigs and pipes can't be repaired, and they can't go in chests, carts or ships. You keep them when you die. This protects them: a player without the mod could otherwise delete them by using the same chest.

## Settings

The config file is `BepInEx/config/catos.cigaretteswithbuffs.cfg`. It appears after the first start.

| Setting | Default | What it does |
|---|---|---|
| `General` / `Enabled` | `true` | Turns the mod on or off. Needs a restart |
| Each cig, `Carved Pipe` / `Recipe` | see above | Ingredients. The server decides |
| Each cig / `BurnSeconds` | `300`, cigar `600` | Burn time while worn. The server decides |
| `Meadows Lights`, `Plains Reds` / `StaminaRegenPercent` | `25`, `60` | Extra stamina regen in percent. The server decides |
| `Swamp Menthols` / `PoisonResistancePercent` | `50` | How much less poison damage you take. The server decides |
| `Frost Menthols` / `FrostResistancePercent` | `50` | How much less frost damage you take. The server decides |
| `Yggdrasil Cigar` / `EitrRegenPercent` | `50` | Extra eitr regen in percent. The server decides |
| `Blueberry Blunt` / `HealthRegenPercent` | `40` | Extra health regen in percent. The server decides |
| `Ashen Cheroot` / `FireResistancePercent` | `50` | How much less fire damage you take. The server decides |
| `Northern Lights` / `SpeedPercent` | `10` | How much faster you move. The server decides |
| Each filled pipe / `Herb` | see above | What fills the bowl, and how many. The server decides |
| Each filled pipe / `BurnSeconds` | `600` | Burn time of one bowl. The server decides |
| `Dandelion Pipe` / `RunStaminaPercent` | `20` | How much less stamina running costs. The server decides |
| `Thistle Pipe` / `SneakPercent` | `30` | How much quieter and harder to see you are. The server decides |
| `Barley Pipe` / `CarryWeight` | `50` | Extra carry weight. The server decides |
| `Cloudberry Pipe` / `SkillPercent` | `20` | How much faster skills go up. The server decides |
| `Magecap Pipe` / `FallDamagePercent` | `50` | How much less fall damage you take. The server decides |
| `Cravings` / `Enabled` | `true` | After smoking a lot without sleeping, stamina comes back slower. Only affects you. Set to `false` to turn it off |
| `Cravings` / `AfterCigs` | `4` | How many cigs you can light before a craving starts. Sleeping resets the count. Only affects you |
| `Cravings` / `StaminaPercent` | `15` | How much slower stamina comes back during a craving. Only affects you |
| `Visuals` / `SmokeAmount` | `1` | Smoke trail and exhaled puffs on your screen. 0 turns them off |
| `Visuals` / `HazeAmount` | `1` | Faint haze around smokers on your screen. 0 turns it off |
| `Visuals` / `MouthOffset`, `MouthRotation` | | Position and angle of the cig or pipe on your screen |

Resistances don't stack with meads or armor: the strongest one counts.

The world's durability setting also changes the burn time.

## Credits

The cigarette model is based on ["Cigarette - daily3D"](https://sketchfab.com/3d-models/cigarette-daily3d-eff40b1550e0466a9c3273a519139143) by [RomanMaksy](https://sketchfab.com/RomanMaksy), licensed under [CC BY 4.0](http://creativecommons.org/licenses/by/4.0/). Changes: converted to another format, rescaled, reshaped and repainted for the variants, textures reduced, and normal and roughness maps removed. The inventory icons are renders of the same model.

The pipe model is based on ["Wooden Tobacco Pipe"](https://sketchfab.com/3d-models/wooden-tobacco-pipe-c34fa8b32eed4205a5f43fe241c931bf) by [Global Digital Heritage and GDH-Afrika](https://sketchfab.com/GlobalDigitalHeritage), licensed under [CC BY 4.0](http://creativecommons.org/licenses/by/4.0/). Changes: converted to another format, turned, reduced to fewer triangles, colors moved to a smaller texture, normal map removed, and tobacco added to the bowl. The pipe icons are renders of the same model, with smoke added.
