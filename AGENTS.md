# CigarettesWithBuffs development

Adds craftable cigarettes that are worn as trinkets, show in the player's mouth and give a buff while they burn. Required on the server, optional for players.

## Source of truth

- Plan: [DOCS/devplan.md](DOCS/devplan.md). If the plan and the code disagree, correct the plan with evidence first.
- Tick a checkbox only when its evidence exists. A build or a plugin load line isn't gameplay proof.

## Hard rules

- **Every successful build deploys to the Gale test profile UNLESS IT IS A SERVER-SIDE-ONLY MOD.** Build only with `scripts/build.ps1`. Never call a build deployed if the script reported a failure.
- Only touch this mod's own folder in the profile and on the servers. Never change other plugins or their configs.
- Never mutate a shared Unity material or prefab asset.
- Game APIs on the main thread only.
- Keep pure logic in `src/CigarettesWithBuffs/Logic/`, without game or Unity types, so the tests can compile it.
- Never commit DLLs, decompiled game code, logs, worlds, passwords or tokens.
- Players without the mod must be able to join and play normally. Smoke and glow stay local: no networked objects.
- Cigs must never end up in a container or tombstone. A game without the mod deletes them from there. See section 4 of the plan.
- Don't use `m_questItem` to keep cigs on death. It also blocks dropping them and picking them up again.
- The model is CC BY 4.0. Keep the credit in `README.md`.

## Layout

```text
Directory.Build.props     version, target framework, shared build settings
src/CigarettesWithBuffs/          the plugin: Plugin.cs (entry), ModConfig.cs (settings), Logic/ (testable code)
tests/CigarettesWithBuffs.Tests/  console tests for Logic/
scripts/                  build, deploy, package, setup-references, convert-model.py and variants.py (GLB to embedded files), render-icons.py
thunderstore/             manifest.json and icon.png (256x256)
README.md, CHANGELOG.md   shipped in the Thunderstore package
assets/                   source art and screenshots
DOCS/                     plan and research notes
lib/                      reference DLLs, git-ignored
```

## Environment

- Game: `C:\Program Files (x86)\Steam\steamapps\common\Valheim`
- Gale profile: `C:\Users\magni\AppData\Roaming\com.kesomannen.gale\valheim\profiles\Cigarettes`
- Log: `BepInEx\LogOutput.log` in that profile
- Target: `net48`, BepInEx 5, Harmony
- Decompiler: `ilspycmd`, run with `DOTNET_ROLL_FORWARD=Major`. Write its output to a temporary folder, not this repo.

## Build and test

```powershell
.\scripts\setup-references.ps1    # once, and after game updates
.\scripts\build.ps1               # build, then deploy to the Gale profile
.\scripts\build.ps1 -Servers      # also upload to test1 and test2
.\scripts\package.ps1             # build, then create the zip in dist/
dotnet run --project tests\CigarettesWithBuffs.Tests -c Release
```

For a release, set the same version in `Directory.Build.props`, `Plugin.cs` and `thunderstore/manifest.json`, and update `CHANGELOG.md`.

## Test servers

Use these only for mods that run on a server.

The address, server IDs and paths are in `scripts/servers.local.json`, which is git-ignored. `scripts/servers.example.json` shows the format. This repo is public: never put those details in a tracked file.

- Login is by SSH key, no password.
- **Touch only test1 and test2.** Live game servers share this machine. Never restart them, the panel or the machine.
- Don't restart a test server unless the owner asks. Check that nobody is playing first.

## Website

On release, add the mod to catosaur.xyz. The site files are in `C:\Users\magni\Documents\catosaur-xyz-website`. Follow the `AGENTS.md` there.
