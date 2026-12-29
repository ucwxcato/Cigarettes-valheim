# Cigarettes With Buffs: Development Plan

> **Status:** All five cigs are written, build, deploy and are packaged as 0.1.0. They register without errors on a headless local server. The owner has checked all five in game, after the rename, and calls them perfect. The specific gameplay checks below that are still unticked, and all multiplayer tests, are open.
>
> **Purpose:** A silly mod that lets players craft cigarettes, wear them in their mouth and get a buff while they burn.
>
> **Authority:** This is the canonical plan for CigarettesWithBuffs.
>
> **Target:** Valheim 1.0.32, BepInEx 5, Harmony, Jotunn, `net48`.

**Checkbox rule:** tick an item only when its evidence exists. Code that compiles is not evidence of gameplay behavior.

## 0. Outcome

A player crafts a Meadows Lights cigarette and equips it in the trinket slot. It appears in their mouth, even with a helmet on, with a glowing tip, a thin trail of smoke and a faint haze around them. Stamina regenerates a little faster while it burns. After about 5 minutes it is used up and disappears.

Version 0.1.0 was planned as Meadows Lights only. The other four cigs were ready before release, so they are included. The sillier features come later.

## 1. Locked decisions

- **Name:** CigarettesWithBuffs. GUID: `catos.cigaretteswithbuffs`.
- **Slot:** trinket. Smoking means giving up a real trinket.
- **Burning:** durability drains only while worn. Taking the cig out pauses it. At zero it is destroyed. It can't be repaired.
- **Runs on:** the server, plus every player who wants cigs. Players without the mod, including console players on crossplay servers, can still join. They just don't see cigs.
- **The server or host must have the mod.** A server without it can delete dropped cigs.
- **Cigs stay with their owner (proposed):** they can't go in chests, carts, ships or stands, and they stay in the inventory on death. Otherwise a player without the mod could delete them by accident (see section 4).
- **Jotunn:** yes.
- **Model:** `assets/glb/cig1.glb`, loaded from data embedded in the DLL. No Unity AssetBundle.
- **Smoke is only visual.** It must not use the game's own smoke, which can hurt players.

### Proposed defaults, to tune while testing

- Recipe: 2 Dandelion + 1 Resin at a level 1 workbench, makes 1.
- Burn time: 300 seconds.
- Stamina regen: +25%.

## 2. Goals and non-goals

### Goals for 0.1.0

- One craftable cig that works from crafting to burning out.
- It sits in the mouth properly with and without helmets and beards.
- Cigarette-like smoke and a subtle haze that other players can see.
- It works on a dedicated server, including crossplay, with a mix of players with and without the mod.

### Out of scope for 0.1.0

- Packs, cravings, smoke breaks, butts and custom sounds.

## 3. Player experience

1. Craft Meadows Lights at a workbench. The tooltip shows the buff, the remaining burn and a silly health warning.
2. Equip it like any trinket. It appears lit in the mouth, and the buff icon shows.
3. **Smoke trail:** a thin, pale wisp rises from the tip, widens, curls and fades. It hangs in the air behind a moving player.
4. **Exhale:** every several seconds, a small puff leaves the mouth.
5. **Haze:** a few large, very faint, slow puffs drift around the head and shoulders. It must never block the player's view.
6. Take it out to stop the burn, the buff and the smoke. Put it back to carry on.
7. At zero, the message is "You finished your Meadows Lights", and the cig is gone.

## 4. Engine facts

Read from the decompiled 1.0.32 client. Re-check them after each game update.

- `ItemType.Trinket` is 24. `Humanoid` keeps the worn trinket in `m_trinketItem`, separate from `m_helmetItem`.
- `Humanoid.UpdateEquipment` drains a worn trinket if `m_useDurability` is set. The rate is `m_durabilityDrain * dt * Game.m_durabilityRate`, so a world's durability setting also changes the burn time.
- `Humanoid.DrainEquipedItemDurability` shows `$msg_broke`, unequips the item, and removes it if `m_destroyBroken` is set.
- `m_canBeReparied` (the game's spelling) turns off repair.
- `Humanoid.UpdateEquipmentStatusEffects` applies the trinket's `m_equipStatusEffect` while it is worn.
- `SE_Stats.ModifyStaminaRegen` adds `m_staminaRegenMultiplier - 1`, so 1.25 means +25%.
- `VisEquipment.SetTrinketItem` stores the trinket's prefab hash in the player's ZDO, so other clients can show it.
- `VisEquipment.AttachArmor` handles the trinket model. It copies each prefab child named `attach_<joint>` onto that joint and resets its local position and rotation. The mouth offset must therefore be on a child *inside* it.
- `EnableEquippedEffects` switches on a direct child named `equiped` (the game's spelling). Smoke and glow placed there run only while worn.
- `Humanoid.EquipItem` refuses to equip while swimming.
- `EnvMan.UpdateWind` turns the wind to the ship's forward direction while `Ship.IsWindControllActive()` is true. That needs one player aboard with the `SailingPower` status attribute. `SEMan` stores attributes in the player's ZDO, so it also works when the player steering doesn't have the mod. Near the edge of the world the game ignores it.
- `ItemData.m_customData` is saved with the item, so it can hold what a pipe is filled with.
- `Player.EquipInventoryItems` re-equips worn items on load with `triggerEquipEffects: false`. A real equip uses the default `true`. Cravings count only the real equip, so loading a character doesn't add a cig.

What happens on a game without the mod:

- **Worn cig:** `VisEquipment.AttachArmor` can't find the item, logs "Missing attach item" and shows nothing.
- **Dropped cig, client:** `ZNetScene.CreateObject` logs "Missing prefab hash" and shows nothing.
- **Dropped cig, server or host:** `ZNetScene` destroys objects it doesn't recognize.
- **Chest:** `Inventory.Load` skips unknown items. If that player then changes the chest, `Container.Save` writes it back without the cigs, so they are **permanently deleted**.
- **Tombstone:** it uses the same container code. One that holds only cigs looks empty to that player's game, and `TombStone.UpdateDespawn` can remove it.
- Jotunn's `ServerMustHaveMod` level requires the mod on the server when a client has it, but not the other way round.

### Still to verify

- [x] Name of the head joint to use after `attach_`: `Head`. The bone is tilted 22 degrees. The mouth is at about (0, 0.046, 0.16) m from it on both body types, measured from the game's meshes
- [x] Which vanilla item is the safest base to clone: `Resin`. Its material already uses the Standard shader with emission
- [x] Which vanilla particle material is best to copy for smoke: `Smoke` under the `Torch` prefab. It is lit, so it goes dark at night
- [ ] Whether Jotunn lets players without mods, including crossplay players, join with `ServerMustHaveMod` (its code does. Not tested with a real player)
- [ ] Every way an item can enter a container or stand (from the code: drag, quick move and stacking are patched, and stands refuse items without a child named `attach`. Not tested in game)
- [x] How to keep cigs in the inventory on death: patch `Inventory.MoveInventoryToGrave`. `m_questItem` would also work, but `Humanoid` then refuses to drop them or pick them up again
- [ ] Whether a dropped cig fills the log of a player without the mod
- [ ] Whether the trinket and its effects also appear correctly in the character menu and on armor stands

## 5. Architecture, data and failure handling

| File | Job |
|---|---|
| `Plugin.cs` | Entry point, Jotunn dependency, `ServerMustHaveMod` check |
| `ModConfig.cs` | Settings |
| `CigaretteDefinition.cs` | Data for one cig: name, recipe, buff, burn time, colors. A new cig should be mostly one new entry |
| `CigaretteItems.cs` | Registers the item, recipe and status effect with Jotunn |
| `WornCigarette.cs` | Runs on the worn model: exhale timing, glow flicker, live visual settings |
| `CigaretteModel.cs` | Loads the embedded mesh and textures and builds the `attach_` hierarchy |
| `SmokeEffects.cs` | Builds the trail, exhale and haze particle systems |
| `Patches/` | For our items only: replaces the "broke" message, blocks containers and stands, keeps cigs on death |
| `Logic/` | Testable code: recipe text parsing, burn time to drain rate, settings limits |

- **Model data:** a script converts the GLB to a small mesh file and textures reduced to 256 px. Run `python scripts/convert-model.py` after changing the GLB.
- **Materials:** always make new materials. Never change a shared game material.
- **Dedicated server:** register the same prefabs, but skip textures and particles.
- **Bad recipe setting:** log a warning and use the default recipe.
- **Model fails to load:** log an error and keep the item usable without its model.
- **License:** the model is "Cigarette - daily3D" by RomanMaksy, CC-BY 4.0. Credit, links and a note of our changes must ship in the README.

## 6. Configuration

| Section | Key | Default | Meaning |
|---|---|---|---|
| `General` | `Enabled` | `true` | Turns the mod on or off |
| `Meadows Lights` | `Recipe` | `Dandelion:2,Resin:1` | Ingredients. Set by the server |
| `Meadows Lights` | `BurnSeconds` | `300` | Burn time while worn. Set by the server |
| Each cig | `StaminaRegenPercent`, `EitrRegenPercent`, `PoisonResistancePercent` or `FrostResistancePercent` | 25 to 60 | Strength of that cig's buff in percent. Set by the server |
| `Visuals` | `SmokeAmount` | `1.0` | Trail and exhale strength. 0 turns them off. Per player |
| `Visuals` | `HazeAmount` | `1.0` | Haze strength. 0 turns it off. Per player |
| `Visuals` | `MouthOffset`, `MouthRotation` | `(0.016, 0.046, 0.147)`, `(6, 14, 0)` | Position of the cig. Per player |

## 7. Phases

### Phase 0: Setup

- [x] Project scaffolded from the template
- [x] Gale profile `Cigarettes` exists, with BepInExPack and Jotunn (owner)
- [x] `setup-references.ps1` run again so `lib/` includes Jotunn and the extra Unity modules
- [x] Jotunn dependency added in `Plugin.cs` and `manifest.json`
- [x] Build deploys to the profile
- [x] Load line appears in `LogOutput.log`
- [ ] Open items in section 4 are verified

### Phase 1: Prototype (go/no-go)

The riskiest part is getting the model to sit in the mouth.

- [x] GLB converted, with smaller textures and a sensible size
- [x] Model loads in game with correct textures and no pink material (owner, in game)
- [x] Test cig can be spawned and equipped as a trinket (owner, in game)
- [ ] It sits in the mouth and follows the head while idle, running and sitting
- [ ] It looks right on both body types
- [ ] It stays visible with an open helmet, a full-face helmet and a big beard
- [x] Default mouth position and rotation are saved
- [x] **Go/no-go:** owner is happy with how it looks ("the meadows light is perfect", 2026-12-28)

### Phase 2: Meadows Lights gameplay

- [ ] Item name, description and health warning
- [x] Inventory icon rendered from the model
- [ ] Recipe works at the workbench
- [ ] Buff starts on equip and stops on unequip
- [ ] Burn time matches the setting on a default world
- [ ] Taking it out pauses the burn, and the remaining burn survives a relog
- [ ] At zero, it shows the custom message and disappears
- [ ] Other items still show the normal "broke" message
- [ ] It can't be repaired
- [ ] Dropping it and picking it up keeps the remaining burn
- [ ] It can't be put in chests, carts, ships or stands, and a message says why
- [ ] It stays in the inventory on death, and everything else goes to the tombstone as normal
- [x] Unit tests for `Logic/` pass

### Phase 3: Smoke

- [ ] Glowing tip, visible at night without lighting up the area
- [x] Thin trail that rises, curls, widens and fades (owner, in game)
- [ ] Trail stays behind in the world when the player moves
- [ ] Exhale puff at slightly random intervals
- [x] Subtle haze around the head and shoulders (owner, in game)
- [ ] Haze doesn't block the view when zoomed in or aiming a bow
- [ ] Smoke looks right in daylight, at night and in fog
- [ ] Smoke doesn't hurt anyone or cause the "Smoked" effect
- [ ] Smoke stops on unequip and burnout, with no leftover objects
- [ ] `SmokeAmount` and `HazeAmount` work, including 0
- [ ] No noticeable FPS drop with several smokers together

### Phase 4: Multiplayer and release 0.1.0

- [x] Loads on a dedicated server with no errors from the mod (local, headless, 2026-12-28)
- [ ] Works on a dedicated server with players on it
- [ ] A second player sees the cig, glow and smoke
- [ ] Server settings override the players' settings
- [ ] A PC player without any mods can join and play normally near a smoker
- [ ] A crossplay player (console or Microsoft Store) can join and play normally near a smoker
- [x] Smoke, glow and haze add no networked objects of their own (from the code: the worn model has no `ZNetView`)
- [x] README says who needs the mod
- [ ] Verification matrix passes
- [ ] README, CHANGELOG, manifest and icon are final
- [x] Model credit, source link, license link and list of changes are in the README
- [x] `scripts/package.ps1` succeeds (`dist/CigarettesWithBuffs-0.1.0.zip`)
- [x] Store icon shows all five cigs, and the README shows the preview image and an in-game screenshot of each cig
- [x] Server details moved out of the repo and its history into the git-ignored `scripts/servers.local.json`
- [ ] Mod is added to catosaur.xyz (see AGENTS.md)

### Phase 5: The other biome cigs (now part of 0.1.0)

Shared work:

- [x] First-pass models for all four cigs approved by the owner ("chefs kiss", 2026-12-28). `scripts/variants.py` makes them from the base model. Preview: `assets/previews/variants.png`
- [x] Each cig has its own reshaped model, icon, smoke color, recipe and health warning
- [x] Each cig has its own config section
- [x] The strength of every buff is a percentage in the config. Resistances use `SE_Cigarette`, because the game only has fixed steps. The strongest resistance counts, as in the base game
- [ ] Changed buff percentages checked in game
- [ ] Switching from one cig to another swaps the model, smoke and buff

| Cig | Made with | Effect | Smoke |
|---|---|---|---|
| Swamp Menthols | Guck | Poison resistance | Green, plus a green glow on the player |
| Frost Menthols | Freeze gland | Frost resistance | Icy blue-white |
| Plains Reds | Cloudberry | Big stamina regen | Thick and warm grey |
| Yggdrasil Cigar | Sap | Eitr regen, burns longer | Golden, with sparkles |

- [ ] **Swamp Menthols:** resistance works against poison
- [ ] **Swamp Menthols:** green glow is visible to others and leaves no color behind
- [ ] **Frost Menthols:** resistance works against frost damage
- [x] **Frost Menthols:** decided that it also prevents Freezing. Frost resistance does this by itself (`Player.UpdateEnvStatusEffects`)
- [ ] **Frost Menthols:** no Cold or Freezing while smoking in the Mountains
- [ ] **Plains Reds:** regen is clearly stronger than Meadows Lights
- [ ] **Yggdrasil Cigar:** eitr regen works
- [x] **Yggdrasil Cigar:** thicker cigar model with a gold band
- [ ] Recipe amounts and crafting stations fit each biome
- [x] All four checked in the game client (owner: "i checked all cigs ingame they are perfect", 2026-12-28)

### Phase 6: Silly features (pipe in 0.2.0, new cigs and cravings in 0.3.0)

- [ ] **Packs:** follow the same container and death rules as cigs. A stackable item that gives one cig when used, with a check for inventory space
- [ ] **Cravings:** mild stamina regen penalty after heavy smoking, cleared by smoking or sleeping, can be turned off
  - [x] Code and per-player settings (`Cravings` section) written, and the count is kept in `Player.m_customData`, which the game saves with the character. Logic tests pass (`Craving` in `Logic/`, 2026-12-29)
  - [ ] In game: the craving starts after `AfterCigs` cigs, and stamina regen is slower by `StaminaPercent`
  - [ ] In game: lighting another cig clears the craving, and waking from sleep clears it
  - [ ] In game: the count survives a relog
  - [ ] In game: `Enabled` set to `false` stops the count and the penalty
  - [ ] In game: loading a character with a cig worn doesn't count as a new cig
- [ ] **Smoke breaks:** stronger buff when sitting by a fire with another smoker

More cigs:

| Cig | Biome | Made with (proposed) | Effect | Smoke |
|---|---|---|---|---|
| Blueberry Blunt | Black Forest | Blueberries, Dandelion | Faster health regen | Blue-violet |
| Salty Seadog | Ocean | Chitin, Dandelion | Wind stays behind the ship you are on | Sea-grey |
| Ashen Cheroot | Ashlands | Fiddlehead (`Fiddleheadfern`), Dandelion | Fire resistance | Dark, with embers falling off the tip |
| Northern Lights | Deep North | Lingonberries, Dandelion | +10% movement speed | Green and violet, like an aurora |

- [x] Models, icons, recipes, health warnings and config sections for all four. They register on a local headless server and all ingredients exist (2026-12-29). Preview: `assets/previews/variants2.png`, made by `scripts/render-preview.py`
- [x] All four checked in the game client (owner: "they work great", 2026-12-29)
- [ ] **Blueberry Blunt:** health regen works
- [ ] **Ashen Cheroot:** resistance works against fire and burning
- [ ] **Northern Lights:** movement speed works
- [x] **Salty Seadog:** uses the game's own `SailingPower` attribute, so no wind patch is needed
- [ ] **Salty Seadog:** wind follows the ship while the cig burns, and returns to normal when it is out
- [ ] **Salty Seadog:** works as a passenger, including when the player steering doesn't have the mod
- [x] **Deep North cig:** name, ingredient and effect chosen: Northern Lights. The owner can still change them

Refillable pipe (approved by the owner, 2026-12-28):

- Model: `assets/glb/pipe1.glb`, "Wooden Tobacco Pipe" by Global Digital Heritage and GDH-Afrika, CC BY 4.0. The README must credit it when it ships.
- It is a trinket like the cigs, but it is never used up. When the bowl is empty it goes out and stays in the inventory.
- To refill it, drag a herb onto it in the inventory. The herb decides the buff and smoke color.
- The empty pipe and each filling are separate items. Filling and going out turn the same inventory item into another one (`Pipes.cs`), so saving, tooltips and the smoke other players see need no extra networking.
- `scripts/convert-pipe.py` makes the model. The empty pipe is made from 5 fine wood and 2 bone fragments at a level 2 workbench. A bowl burns for 10 minutes.

| Herb (3 per bowl) | Buff | Smoke |
|---|---|---|
| Dandelion | -20% running stamina | Pale white |
| Thistle | -30% noise and visibility | Blue |
| Barley | +50 carry weight | Golden |
| Cloudberries | +20% skill gain | Orange |
| Magecap | -50% fall damage | Purple |

- Filling a bowl that isn't empty throws away what was left.
- It follows the same container and death rules as cigs. It can't be repaired, because that would be a free refill.

- [x] Refill method, herbs and buffs approved by the owner
- [x] Model reduced from 100,000 to 6,000 triangles, with the scan's colors baked onto a 512 px texture
- [ ] Model and glowing bowl look right in game
- [x] All six pipe items register, and filling, refusing and saving work on a local headless server (temporary test plugin, 2026-12-28)
- [ ] Sits in the mouth by the stem, and smoke rises from the bowl
- [ ] Filling by dragging, burning, going out and refilling work in game, and the herb and remaining burn survive a relog
- [ ] Other players with the mod see the right smoke color

- [x] 0.3.0 packaged (`dist/CigarettesWithBuffs-0.3.0.zip`)
- [ ] 0.3.0 released

### Ideas, not committed

- Flicking the butt when a cig is finished
- Rain or swimming puts it out
- Haldor sells imported packs
- Hookah, ashtray and smoke ring emote

## 8. Verification matrix

| Test | Expected | Evidence |
|---|---|---|
| Single-player | Craft, equip, burn, pause and burn out all work | |
| Dedicated server, two clients | Both players see the cig and smoke. Server settings apply | |
| Player without the mod joins | Joins normally. Sees no cig or smoke, and gets no errors that affect play | |
| Crossplay player joins | Same as above | |
| Player without the mod uses shared chests | No cigs can be lost, because none can be stored there | |
| Player has the mod, server doesn't | Refused with a clear message | |
| Restart and reload | Remaining burn is kept. A worn cig is still worn and smoking | |
| Death while smoking | Cig stays in the inventory with its remaining burn. No smoke is left behind | |
| Helmets and beards | Cig stays visible and in place | |
| Real trinket equipped | Swaps with the cig cleanly. Real trinkets behave as normal | |
| Mod removed from a test world | World still loads. The cigs are gone | |
