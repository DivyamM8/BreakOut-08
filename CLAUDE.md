# BREAKOUT: 08 — Project Handover (CLAUDE.md)

> **Purpose:** This is the authoritative project reference for BREAKOUT: 08. It replaces the earlier planning conversation. Read it fully at the start of every Claude Code session before inspecting or changing the project.
>
> **Maintenance rule:** Update this file whenever anything in the project is modified or added (files, settings, packages, decisions, status), and commit it together with the change.
>
> **Last updated:** 5 November 2026, **Phase 18 closed (officers, decisions 89–93)**; see §7.23. Credits for the guard and its guns come from the developer at the end (§8).
>
> **Status labels used in this document:**
> - ✅ **Verified**: confirmed by command output or file inspection.
> - 🟡 **Unverified**: done or claimed, but not yet confirmed.
> - 🔵 **Working assumption**: proposed during planning and not objected to. Use it, but it can still be changed.
> - ❓ **Unresolved**: needs a decision from the developer. Do not guess.

---

## 1. Project identity and vision

| Item | Value |
|---|---|
| Title | **BREAKOUT: 08** |
| Genre | First-person action / survival / escape |
| Mode | Single-player, first-person only |
| Platform | Windows PC (developed on Fedora Linux) |
| Engine | Unity 6.6 (`6000.6.4f1`), Universal Render Pipeline (URP) |
| Language | C# |
| Visual target | Dark, semi-realistic, atmospheric indie game. Not AAA fidelity. |
| Setting | Fictional prison on an isolated island, inspired by Alcatraz |
| Time of day | Night, full moon, kept dark |

**Target playtime:** about 24–29 minutes in total.
- **24 minutes** is the hard countdown for reaching extraction (20 until Phase 16, decision 79).
- Up to about **5 minutes** is flexible, untimed time in the spawn room for weapon selection, before the countdown starts.

**Intended experience:** a tense escape against a single global countdown. The player climbs through a physically connected prison, from the underground holding block to a rooftop helicopter. Combat comes from the interaction between enemy types and the spaces they occupy. The story is told mainly through the environment.

**Developer context:** the developer is learning game development. Explain essential manual Unity steps precisely, automate repetitive work, and do not introduce professional-scale systems the game does not need.

---

## 2. Complete game design

### 2.1 Story
- The government is developing a biological weapon and is using imprisoned criminals as test subjects for experimental chemicals and biological agents.
- An experiment goes wrong, and the biological hazard spreads through the prison.
- The protagonist is an ordinary human prisoner who survives the initial incident in the underground section.
- Police-installed bombs are already positioned throughout the prison. The bombing countdown activates when the protagonist leaves the starting room.
- If he is still inside when the bombs detonate, he dies. If he escapes in time, the prison is then destroyed.
- Keep the story simple. Tell it through environmental details: abandoned security posts, barricades, contamination, and evidence of failed containment.

❓ The story paragraph in the original brief was garbled in transit. The wording above is the reconstructed meaning and has not been explicitly confirmed by the developer.

### 2.2 Island and prison
- Alcatraz Island is the architectural inspiration. It is not a requirement to reproduce the real island exactly.
- The environment includes:
  - An island with a rocky coastline, surrounded by ocean.
  - Terrain connecting the coastline to the prison.
  - One large, physically connected prison building. It must never feel like eight disconnected arenas.
- Interior spaces include:
  - Cells and cell blocks, corridors, intersections, and rooms.
  - Security checkpoints and security rooms.
  - Medical and quarantine rooms.
  - Doors, door frames, and locked-door openings.
  - Staircases and floor transitions.
  - An outdoor yard with watchtowers, administration spaces, and a rooftop extraction area.
- **G4 yard placement (confirmed):** the island terrain rises in steps, and the G4 outdoor yard sits on a hillside plateau beside the building's upper levels. This keeps the building physically connected. The terrain and building shell must be designed with this in mind from the first evaluation onward.

### 2.3 Eight-floor structure (exactly eight levels)

| # | ID | Name | Type | In first evaluation |
|---|---|---|---|---|
| 1 | B2 | Holding Block (contains the spawn room) | Underground | Yes |
| 2 | B1 | Contamination Ward | Underground | Yes |
| 3 | G1 | Main Security Wing | Above ground | Yes |
| 4 | G2 | Cell Block East | Above ground | Yes |
| 5 | G3 | Medical & Quarantine | Above ground | No |
| 6 | G4 | Outdoor Yard & Watchtowers | Above ground, outdoor (hillside plateau) | No |
| 7 | G5 | Administration Block | Above ground | No |
| 8 | G6 | Rooftop & Final Extraction | Roof | No |

### 2.4 Progression and navigation
- Progression is upward, from B2 to G6.
- Navigation must be straightforward and readable. Guide the player with:
  - Level layout and doors.
  - Keys, keycards, and simple switches.
  - Basic objectives.
- **Side branches (confirmed):** each floor has optional dead-end rooms and side branches off the main route.
  - Some contain supplies; some contain nothing.
  - They exist to add exploration time.
- **Stairs (changed 11 Oct 2026):** stairs are **not** stacked. The way up from each floor is at a different location, so finding it takes part of the floor's time.
- **Dead-end stairs (changed 11 Oct 2026):** some stairs lead up to an enclosed pocket on the floor above and back down. Some pockets hold supplies, some are empty, and they can look exactly like the real way up. This deliberately reverses the earlier rule that the main route is never misleading. Apart from dead-end stairs, navigation stays readable.
- **Pacing (11 Oct 2026):** each floor is sized for about **2–2.5 minutes** for a first-time player, so all eight floors take about 16–20 minutes. Slow or careless players fail. G4 and G6 may be shorter or longer than average.
- **Stair gates (Phase 16, decision 80):** both stair gates of a floor are locked; each has its own key board nearby with six keys, one of which fits. No keycards or switches so far.

### 2.5 Player
- First-person movement:
  - WASD movement and mouse look.
  - Sprint, crouch, and jump.
  - Full collision with the environment.
- The player starts in a designated spawn room on B2.

**Controls (current):**

| Key | Action |
|---|---|
| W A S D | Move |
| Mouse | Look |
| Space | Jump |
| **C** | Crouch, **toggle** (changed from Ctrl) |
| Shift | Sprint |
| Left mouse | Shoot |
| Right mouse | Aim |
| R | Reload |
| Q / scroll wheel | Switch between available weapons |
| E | Interact |
| **H** | Use medkit |
| Tab | Inventory |
| Esc | Pause |

Ctrl is currently unassigned. Debug keys (Editor and development builds only): **F1** free camera, **F2** (while flying) put the player below the camera, **F3** take 20 damage, **F4** unlock the stair gates of the current floor. **F7** no-damage mode (decision 98). **F6** switches the `[Perf]` frame-time log on and off (`Core/PerfMonitor.cs`, starts by itself in debug builds; one line every 3 s plus a line for every frame over 33 ms).

### 2.6 Weapons
- Weapon selection happens **inside the B2 spawn room**, with **no time limit**.
- The player selects **one primary weapon** for the whole run: assault rifle (AR), submachine gun (SMG), or shotgun.
- A **pistol** is always available.
- No weapon replacement, attachments, or upgrades.
- The B2 spawn room layout must reserve space for weapon selection.

- **Weapon selection (open question 6, resolved 18 Oct 2026, decision 67):** a glass-fronted gun rack on the spawn room's weapon wall. E opens it (it stays open); look at a gun and press E to take it; taking another swaps them, so weapons can be tried in the spawn room. Leaving the spawn room starts the countdown and the spawn door locks behind the player, so the last choice is final.

### 2.7 Health and healing
- Maximum health: **100 HP**. No passive regeneration.
- One medkit type only. Each medkit restores **25 HP**; up to **6** carried (decision 95).
- Supplies (medkits and ammunition) are found mainly in side rooms.

### 2.8 Global countdown
- Starts at **24:00** (20:00 until Phase 16, decision 79) the moment the player exits the B2 spawn room. It starts only once.
- It runs continuously across all floors. It does **not** reset, pause, or change on floor transitions, checkpoints, or respawn.
- **The pause menu (Esc) freezes everything, including the countdown.**
- There is **one authoritative timer system**.
- The countdown is shown on **synchronized digital wall clocks on every floor**, not on a permanent HUD.
  - Before the countdown starts, the clocks show 24:00.
  - 🔵 About 3–6 clocks per floor, placed at stair landings and main rooms.
- Reaching zero before escaping is **always a final death**: Game Over, regardless of remaining respawns.

### 2.9 Death, respawn, and checkpoints
- **Exactly one respawn** per run. The first death uses it; the second death is Game Over.
- Checkpoints are mainly tied to entering a new floor.
- Respawning restores health only. Spent ammunition, used medkits, and elapsed time are **not** restored.
- Countdown expiry never uses the respawn. It is always final.

### 2.10 Enemies (seven standard types, introduced progressively)

| # | Enemy | Defined role |
|---|---|---|
| 1 | Prison Guard | Basic human ranged patroller |
| 2 | Infected Prisoner | Fast, erratic biological melee enemy |
| 3 | Riot Officer | Armored human enemy; creates pressure in corridors and checkpoints |
| 4 | Mutant Crawler | Low-profile biological ambush enemy; strongest in ducts, blind corners, and narrow spaces |
| 5 | Bloated Mutant | Slow, heavy-hitting; can burst on death |
| 6 | Tactical Squad Member | Human enemy; benefits from open spaces and long sightlines |
| 7 | Feral Horror | Fast, hard-hitting biological apex threat |

**Design principle: enemy and environment together.** Encounters are built around how each enemy type plays in its space:
- Human ranged enemies pressure the player from a distance while biological enemies close in.
- Contaminated rooms make biological enemies more dangerous.
- Narrow spaces favor close-range weapons; open spaces favor longer-range weapons.

Keep this practical. No complex AI, scripted-encounter frameworks, or extra mechanics.

**Roster revised by the developer (29 Oct 2026, decision 83; replaces the table above):** one biological enemy and four human ones, getting tougher floor by floor: **Infected Prisoner** (fast melee, all floors), **Prison/Security Guard** (rifle, B2–G1), **Riot Officer** (armour, shotgun, G1–G3), **SWAT Officer** (rifle, groups, G3–G5 and the yard), **Military Soldier** (heavy armour, G5–G6, final roof fight). The Mutant Crawler, Bloated Mutant and Feral Horror are dropped. Every enemy's stats rise per floor (decision 84).

**Infected prisoner dropped (6 Nov 2026, decision 87):** all enemies are human: **Prison/Security Guard** (B2–G1), **Riot Officer** (G1–G3), **SWAT Officer** (G3–G5 and the yard), **Military Soldier** (G5–G6, final roof fight). The biological outbreak stays in the story only through the environment (contamination ward, quarantine rooms, biohazard drums and signs).

❓ **Not yet defined:** specific major encounters; the infected prisoner, riot officer, SWAT and soldier (later phases).

### 2.11 Extraction and ending
- A helicopter extraction on the rooftop (G6).
- Escape before 0:00, and the prison is destroyed afterward. Fail, and the player dies in the detonation.
- There is **one ending only**.
- ❓ The details of the extraction sequence (trigger, presentation, any final encounter) are not designed.

### 2.12 Interface
- **Planned HUD:**
  - Health.
  - Current weapon ammunition.
  - Key and keycard information.
  - Interaction prompts.
- No permanent countdown on the HUD; the wall clocks show it.
- **Game Over screen:** must be visually polished.
  - 🔵 It fades in with a red/desaturation post-processing effect.
  - 🔵 It offers **Restart** (reloads the run) and **Quit**.
- A main menu comes in a later phase.
- ❓ The contents of the Tab inventory screen are not designed. Complex inventory systems are excluded.

### 2.13 Visual and audio direction
- **Visual:**
  - Clear level composition and readable enemy silhouettes.
  - Dark, atmospheric lighting with restrained emergency lighting.
  - Basic contamination effects and convincing materials.
- **Audio:**
  - Weapons and impacts, footsteps, enemy sounds.
  - Doors and alarms, environmental ambience.
  - Cues for major encounters.
  - Basic music and occasional jump-scare sounds.
- 🔵 No audio is required for the first evaluation.
- **Sound exists since Phase 13** (§7.18, decisions 64–66): footsteps, doors, ambience, machines, alarms, helicopter, explosions. Music and jump-scare sounds are not made yet.

---

## 3. Confirmed design decisions

These were explicitly agreed. Do not change them without the developer's approval.

1. Exactly eight floors, in the order given in §2.3. The building is one physically connected structure.
2. The G4 yard sits on a hillside plateau beside the upper levels.
3. Optional side branches and dead-end rooms: some with supplies, some empty. Dead-end stairs are allowed and may look like the real way up (changed 11 Oct 2026, §2.4).
4. The countdown is **24:00** (changed from 20:00 on 29 Oct 2026, decision 79), starts once on leaving the B2 spawn room, and is controlled by one authoritative timer.
5. The pause menu freezes everything, including the countdown. Nothing else pauses or resets it.
6. Synchronized digital wall clocks on every floor communicate the countdown. There is no permanent timer HUD.
7. Countdown expiry is always a final Game Over, regardless of respawns.
8. One respawn per run. The second death is Game Over. Respawn restores health only.
9. Weapon selection happens inside the B2 spawn room with no time limit. The timer starts when the player leaves the room.
10. 24–29 minute total playtime: a 24-minute extraction limit (was 20, decision 79) plus about 5 flexible minutes for weapon selection.
11. One primary weapon (AR, SMG, or shotgun) plus a pistol. No swaps, attachments, or upgrades.
12. 100 HP maximum, one medkit type restoring 25 HP, no regeneration.
13. Crouch is **C**.
14. **First evaluation, seeing the island:** windows on G1/G2 that look out to the ocean, plus a debug free-fly camera.
15. The main menu is deferred to a later phase.
16. **Assets policy:**
    - Use good premade assets (e.g. from the Asset Store) when a suitable one exists.
    - Build custom only when nothing suitable exists and the item is important or unique.
    - The developer acquires and imports Asset Store assets manually.
17. Testing:
    - The first evaluation is run and demonstrated in the Unity Editor on Fedora.
    - Windows builds are tested on the developer's separate Windows laptop.
18. Development proceeds in explicit, approved phases. Never implement a future phase without authorization.
19. **GPU Resident Drawer is disabled** in `PC_RPAsset` (`m_GPUResidentDrawerMode: 0`; `Mobile_RPAsset` already had it off). It is not supported on Fedora/Vulkan and logged a "raw buffer path" warning; disabling it keeps the Console clean and makes the Editor and Windows builds render the same way. Do not re-enable it without the developer's approval (11 Oct 2026).
20. **Crouch is a toggle on C.** Pressing C while crouched stands up only if there is headroom; otherwise the player stays crouched. No jumping or sprinting while crouched.
21. **Keyboard and mouse only.** Gamepad, touch, joystick and XR bindings and control schemes were removed from the input actions (Phase 1). Controller support can be added later only if the developer asks.
22. **No sliding on steep slopes.** The CharacterController refuses to walk up slopes over the 45° limit, but the player does not slide down them and can jump up them. The developer chose to keep this (Phase 1). **Level design consequence:** do not leave reachable steep surfaces (rubble, terrain, roof edges) the player must not climb; block them with walls or colliders instead.
23. **One slab for floor and ceiling.** `Floor_Slab` is the floor of a storey, the ceiling of the storey below, and the roof above the top storey. There is no separate ceiling piece.
24. **Stair cores are U-shaped, 2 × 2 cells (6 × 6 m),** entered from their local −Z edge. **They are not stacked** (§2.4): a stair from floor N to N+1 is a `Stair_Core_Bottom` on floor N plus a `Stair_Core_Top` directly above it on floor N+1. `Stair_Core` (the stacked middle variant) is kept in the kit but is not currently used. Two flights of 10 steps (0.2 m rise, 0.3 m run) with a mid landing and a centre wall. Variants: `Stair_Core_Bottom` (lowest storey), `Stair_Core` (storeys in between), `Stair_Core_Top` (highest storey, or the arrival of a non-stacked stair; no flight up; only the floor landing is covered and the open stairwell is railed, because a slab above the mid landing leaves only 1.7 m of headroom; fixed in Phase 4).
25. **Exterior windows have glass and prison bars.**
26. **Pacing:** about 2–2.5 minutes per floor for a first-time player (§2.4). The countdown stays 20:00.
27. **Shared floor grid:** all floors use the same grid so stair positions line up by coordinate. Was 18 × 12 cells in Phase 3; **enlarged to 28 × 20 cells (84 × 60 m) in Phase 4** (11 Oct 2026) for wide corridors and bigger rooms.
28. **Interior lighting:** temporary flat ambient light in `Main` until Phase 5, which adds ceiling lamps (with a layout character) together with the night lighting.
29. **Doors are open doorways** until the keys/keycards phase (§11 Q7). **Superseded 13 Oct 2026 by item 52:** real doors come in Phase 10, before keys.
30. **Wide corridors (11 Oct 2026):** corridors are at least **2 cells (6 m)** wide, so they feel large and leave room for barricades and other obstacles. Short connecting passages and doorways between rooms are unaffected. B2's 1-cell corridors are revised to match in Phase 4.
31. **Bigger rooms (11 Oct 2026):** rooms are mostly at least 3 × 3 cells (9 × 9 m), with larger halls, so props such as tables can be placed (e.g. to hide keys).
32. **Locked stair gates (11 Oct 2026; opening changed in Phase 16, decision 80):** on every floor, both the real stair and the dead-end stair have a barred gate with a lock in front of them. ~~One key per floor, hidden in the floor, opens both gates~~: replaced by a key board per gate (decision 80).
33. **Lock timing (11 Oct 2026):** the gates are built in Phase 4 but **stay open through the first evaluation**. The working system (E-interaction, key pickup, key on the HUD, locking gates) comes **after the first evaluation**.
34. **Exterior levels (Phase 5):** sea level y = −12; ground around the building at G1 floor level (y ≈ 8), so B2 and B1 are underground; the **G4 yard plateau is north of the building at G4 floor level (y ≈ 20), separated by a 6 m gap** that a bridge will cross in the G4 phase, so G1–G3 keep their north windows.
35. **Custom ocean and night-sky shaders** (HLSL in `Shaders/`), no Asset Store water or sky. Terrain uses generated placeholder textures for now; CC0 textures (Poly Haven / ambientCG) may replace them later.
36. **Interior lighting:** `Ceiling_Lamp` kit piece placed by the `L` layout character; white light only, no shadows (range kept room-sized to limit light passing through walls). Red emergency lights and flicker belong to the visual polish phase.
37. **Countdown (Phase 6):** one `CountdownTimer` at `Level/Systems/CountdownTimer` reads its length from `Config/GameRules.asset` (1200 s) and runs on scaled game time. **The pause menu must pause by setting `Time.timeScale = 0`**; the timer has no pause flag of its own. Other systems use its `Started`, `SecondTicked` and `Expired` events.
38. **Wall clocks (settled with the developer during Phase 6):** a **limited number of hand-picked clocks, about 4–6 per floor**, placed with `K` in the layouts: spawn room, main halls, main corridors (end walls, facing along them) and stair halls, with real and dead-end stairs treated alike so clocks never reveal the real route. **Wall-mounted only, no hanging clocks.** Each `K` clock goes on the solid wall of its cell that faces most towards the middle of its room. Bright red LED 7-segment MM:SS displays (1.2 m wide, built from simple geometry, no font needed), blinking colon while running. Rejected along the way: a clock in every room (too many for a prison), and clocks on the main route only (would give away the real stairs). The player is recognised by the built-in **`Player` tag**.
39. **Evaluation snapshot (12 Oct 2026):** finish the first evaluation (Phase 7) first. Then **tag that commit** (e.g. `evaluation-1`), keep its Windows build, and continue the full game on `main`. For the evaluation, run the saved build or open a separate evaluation folder created with `git worktree` at the tag (e.g. `~/UnityProjects/Breakout08-eval`). The full-game project is never reverted. Rejected: building the full game first and then cutting it down (a mode switch in every system, or old commits without later fixes).
40. **Game Over (Phase 7):** at 00:00 a white detonation flash and camera shake, the world freezes (`Time.timeScale = 0`), the screen fades to dark desaturated red (a `GameOverVolume` blends in), then **"THE BOMBS WENT OFF" / "You didn't make it out in time."** and **Restart** (reloads `Main`) / **Quit**. `GameStateController` (Playing / Paused / Failed) owns the state; the pause menu UI stays in its later phase.
41. **Debug tools (Phase 7), Editor and development builds only (`Debug.isDebugBuild`):** **F1 free-fly camera** (WASD, mouse, Shift fast, Space up, C down; input through `PlayerInputReader`); **F2 while flying** puts the player on the floor below the camera and switches back (Phase 9, so testing can jump ahead; Player action `PlacePlayerHere`) and a **debug countdown** switch in `GameRules` (default 30 s). Release builds ignore both.
42. **Windows builds:** product name **`BREAKOUT 08`** (no colon, because Windows uses it in folder paths), Mono, 64-bit, menus under BreakOut08 → Phase 7; development build in `Builds/Windows-Development/`, release in `Builds/Windows/`.
43. **GitHub (12 Oct 2026):** two private repositories. **`BreakOut-08`** holds the whole project (all of `main` and every tag) and becomes **public after the evaluation** as a portfolio showcase. **`BreakOut-E1`** holds only the first evaluation version (its `main` is the `evaluation-1` commit) and stays private; later evaluations may get their own repos. The public repo is **all rights reserved** (stated in `README.md`); third-party content keeps its own licence. Commits use the GitHub noreply email.
44. **Remaining floors next (13 Oct 2026),** in two phases built bottom-up (the builder stacks floors by list order, so G5 needs G4 below it): **Phase 8 = G3 + G4 (with the yard)**, **Phase 9 = G5 + G6 (with the extraction)**. The developer's chosen split was "two phases"; the order G3+G5 / G4+G6 offered first was not buildable and was corrected.
45. **G4 yard flow (13 Oct 2026): out and back in.** From G4 inside the building the player crosses a bridge over the 6 m gap onto the plateau yard (walls, watchtowers, open ground), then returns into a separate part of G4 by a second bridge or doorway, where the real way up to G5 is. The yard is the large open space for later long-range enemies.
46. **Extraction (13 Oct 2026, open question 9 mostly resolved): simple escape sequence.** Reaching the helipad on G6 starts a short ending: the helicopter lifts off, the prison explodes behind, then an **"ESCAPED"** screen with the time left, Restart and Quit (adds the `Escaped` game state). A final encounter may be added in the enemy phases.
47. **Lighting layers and light zones (Phase 8 fix, 13 Oct 2026).** Lamps light only their own floor through URP rendering layers (already enabled in `PC_RPAsset`): floors cycle through the project's "Light Layer 1–3" (a lamp's 8 m range never reaches three floors away), the yard uses "Light Layer 4", and every generated renderer keeps "Default" for the moonlight. Slabs also take the lamps of the floor below (they are its ceiling); stair cores take both floors they join. At runtime `LightZoneController` (`Level/Systems`) keeps only the lights of the camera's floor ±1 switched on, because URP draws at most 256 extra lights at once on desktop and the building has more. Both are applied by Build Building; nothing to set by hand.
48. **G6 rooftop and the escape (Phase 9, 13 Oct 2026).** G6 is an **outdoor floor in the main floor list** (its slabs are the roof surface and G5's ceiling): open roof with a 1.1 m parapet (plus invisible blocker), two roofed stair houses (arrival with a door out; a sealed one for G5's dead-end stair), floodlights, vents as cover, and the helipad (`X`) with a placeholder helicopter built from boxes (replaceable by an Asset Store model). Stepping onto the pad calls `GameStateController.Escape()`: the countdown stops (`CountdownTimer.Stop()`), the player's controls turn off, and `EscapeSequence` plays the lift-off, the explosion (flash, shake, fireballs) and the **ESCAPED** screen with the time left and **PLAY AGAIN** / **QUIT**. Roof lights use their own rendering layer ("Light Layer 5").
49. **Environment props (13 Oct 2026, changed the same day):** rooms are furnished according to their function, plus police barricades and prison/police props. **Props are built by the project's own editor tools from simple shapes**, like the building kit, generated from config so they are identical everywhere, sized for the 3 m grid and changeable at any time. This is the developer's explicit choice and an exception to the asset policy (decision 16); the look is simple and stylised. Individual props can later be swapped for Asset Store models without changing placement. (First chosen: Asset Store packs, replaced by this.)
50. **Prop placement (13 Oct 2026): automatic by room type.** Each layout file names its rooms (room type at a cell); the building tool furnishes each room by rules for its type, deterministically on every rebuild. Extra hand-placed props go under `Level` and survive rebuilds.
51. **Phase order (13 Oct 2026, extended):** **Phase 10** = interaction (E with on-screen prompt), real doors, stair-gate swing fix; **Phase 11** = prison look (decisions 53–56); **Phase 12** = furnishing all rooms, barricades and props. Weapons, health, keys, enemies, menus and audio follow.
52. **Doors (13 Oct 2026):** every indoor doorway (`D` and the spawn exit `E`) gets a door, **closed at the start**; **E opens it, swinging away from the player, and E closes it.** Yard gateways and stair gates stay as they are (gates get their locks in the keys phase). **Stair gates must all swing out of the stairwell into the room** (they currently swing whichever way the grid edge runs: a bug).
53. **Prison look (13 Oct 2026).** Classic two-tone scheme: inside, dark institutional green-grey lower walls (about 1 m) and off-white above, dark grey concrete floors, steel-grey doors; outside, pale weathered concrete with stains (Alcatraz-like); **cold white fluorescent light**. Materials use textures generated by our own tools (no downloads). The yellow cast came from warm materials and lamps plus post-processing saturation +40, which goes **back to about 0** (exposure 2.0 kept).
54. **Doors (13 Oct 2026, replaces "swing away from the player" in decision 52):** steel security doors with a small barred window; each door has **one fixed direction: out of the smaller room into the corridor/larger space**, worked out by the building tool. An open door does not block the player (its collider only blocks while closed), so a door opening towards the player never snags.
55. **Security cameras (13 Oct 2026):** wall-mounted CCTV props with a blinking red light, slowly panning, in rooms, corridors and stairwells; decoration only.
56. **Phase 11 extras (13 Oct 2026):** yellow/black hazard stripes (stair gates, checkpoints) and painted floor lines in corridors; stencilled wall signs (floor and room names only, never pointing to the real stairs); rotating red emergency beacons in corridors and stairwells (brings forward part of decision 36). Not chosen now: ceiling pipes and cable trays.
57. **Generated textures and metre UVs (Phase 11, 14 Oct 2026):** every generated box uses a mesh from `Art/Meshes/BoxMeshes.asset` whose texture coordinates are in metres (side faces: V = height above the piece's floor), so material tiling = 1 / metres per repeat and the painted wall band lines up on every piece. Exterior walls, windows and exterior doors put plain exterior concrete on their +Z (outside) face via a second submesh.
58. **Beacons (Phase 11 play-test, 14 Oct 2026):** two back-to-back red spot lights (intensity 20, range 12 m) on a rotor turning 300°/s inside a see-through red dome with a visible glowing reflector, so the beam visibly sweeps round the room.
59. **Security equipment (14 Oct 2026, developer request; done in Phase 11b):** many more cameras (every room, several in big halls, stairwells) and different equipment types, plus grilles on windows. Room-independent items go into **Phase 11b**; room-specific ones (CCTV monitors, control panels, surveillance racks, metal detector gates, weapon lockers, ammunition cabinets, tactical and riot-shield racks) into **Phase 12**. Weapon lockers might become the spawn-room weapon selection (open question 6, ask then).
60. **Merged meshes keep the scene small (Phase 11b, 14 Oct 2026):** every kit piece merges its static boxes into one mesh per material (`Art/Meshes/KitMeshes.asset`; boxes with colliders keep a collider-only object; moving parts such as door leaves, gate leaves, camera heads and rotors are non-static and stay separate), and each floor's floor markings are one mesh per material (`Art/Meshes/FloorMeshes.asset`). Merged meshes are overwritten in place by name. Reason: `Main.unity` stores about 3 KB per placed piece plus a rendering-layer override per renderer.
61. **Deterrent texts (Phase 11b, 14 Oct 2026):** stencilled warning signs on corridor and hall walls (texts in `BuildingConfig`, used in turn; plain stencils **red or yellow**, because black did not show on the walls; texts starting WARNING/STOP on yellow plates with black text, RESTRICTED/AUTHORIZED on red plates with white text), floor stencils ("NO INMATES / BEYOND THIS LINE" at every stair gate, "STAY IN LINE / KEEP MOVING" in corridors; "WALK IN SINGLE FILE" was replaced as unclear), cell number plates ("B2-07"), "WARNING / LETHAL FORCE AUTHORIZED" outdoors. The floor-name signs above stair arrivals are now yellow.
62. **Furnishing (Phase 12, 14 Oct 2026):** room types are `@room x z type` lines after the grid in each layout (anything after `//` is a comment); prison cells, corridors (≥ half corridor cells) and the spawn room are recognised automatically, and the spawn room stays empty until the weapon selection (open question 6). Props are **prefab instances** of `Prefabs/Props/Furniture` (not merged per floor: merged mesh data for ~1,000 props would be about 30 MB, instances cost about 3.5 KB each). Rules in `BuildingBuilder.Furnishing.cs`; wall props against solid walls (one per cell, never next to doorways, gates, open cell doors or stair blocks, never in clock cells or on used wall slots); centre props only in cells open on all sides, off the paths between doorways, and only if all doorways stay connected; barricades close one row of a wide corridor at most.
63. **Beacon beams (Phase 12 play-test, 14 Oct 2026):** the beacon lights cast no shadows, so a beam pointing into its own wall lit the room behind. `BeaconLights` fades each beam out while it faces the wall (off below facing −0.15, full above 0.45); beams aim 32° down; range 9 m. A beam grazing a side wall can still tint the other side slightly (real shadows would cost too much); accepted by the developer ("somewhat better").
64. **Sound sources (Phase 13, 17–18 Oct 2026):** recorded sounds are **CC0** (free for any use, no credit required): Kenney *Impact Sounds*, *RPG Audio* and *Sci-fi Sounds*, OpenGameArt *Beach Ocean Waves* (jasinski), *Sea and river wave sounds* (RandomMind) and *Icy Heights* wind (Écrivain), fetched and cut into loops by Claude (ffmpeg); listed in `Audio/CREDITS.md`. Sounds no CC0 library had are **synthesised by our own tool** (`Audio/Generated`). The developer chose CC0 packs over all-generated sound. The first generated sounds and two Kenney sci-fi loops were harsh ("very high pitch"); generated sounds are now smooth and gently low-passed, the computer and generator hums are generated.
65. **One building-wide alarm (Phase 13, developer request):** instead of every wall siren wailing, the `SoundSystem` plays **one 2D alarm wail in waves** (15 s on, 25 s off) once the countdown starts, after the klaxon; silent before the countdown and after Game Over or the escape. Wall sirens are silent props; beacons stay visual. The wail and klaxon keep their original pitch (550–1000 Hz wail, 330/392 Hz klaxon), with a smoother tone.
66. **Helicopter sound only on the roof (Phase 13, developer request):** while idle it is heard only when the listener is up on G6 (fading in over the top of the roof stairs, silent on G5); once the rotors speed up for the escape it is heard everywhere. **Sound Mixer** (editor window): every level and the klaxon, alarm and clock pitches are sliders, heard live in Play Mode with ▶ test buttons; values live in `Config/AudioConfig.asset` (the developer's tuned values: klaxon pitch 1.24, computers 0.22, helicopter 0.69, alarm wail 0.5). An in-game settings panel is left for the pause/main menu phase.
67. **Weapon rack and final choice (Phase 14, 18–19 Oct 2026; open question 6):** see §2.6. The rack's doors open once and never close (a closing door trapped the developer). The spawn-room door (`E`) locks when the countdown starts and closes only once the player is outside and clear of its swing (re-entering keeps it open); E no longer works on it. Guns stand upright at eye level (middles at 1.45 m) on pegs with name plates, lit by a small warm bulb.
68. **Weapons (Phase 14):** hitscan from the camera with spread, range and damage fall-off. Assault rifle (automatic 600 rpm, 24 dmg, 30/90), SMG (automatic 840 rpm, 16 dmg, 35/105), pump shotgun (70 rpm, 8 × 14 dmg, 6/24, loads shell by shell), pistol (semi, 26 dmg, 12/36, always carried). Aim (RMB) zooms and steadies; no firing while sprinting; Q / scroll switches; R reloads. Values in `Config/Weapons/*.asset`.
69. **Weapon look and sound sources (Phase 14; models and most sounds replaced 19–28 Oct 2026, decisions 74 and 77):** the Phase 14 CC0 Quaternius placeholder guns were removed. Set Up Weapons accepts FBX or OBJ, puts each model inside a holder (the model's own root transform is never changed), finds the long axis and the muzzle (the end with the smaller cross-section over the last 3 %), centres the gun on its barrel line, and re-measures hold, aim and hand positions only when a weapon's model (or `MeasureVersion`) changes.
70. **Aiming and crosshair (Phase 14 play-test; aim pose replaced by decision 75):** the crosshair is bigger and becomes an **X** while aiming.
71. **Health and medkits (Phase 15, 19 Oct 2026):** 100 HP, no regeneration; **H** uses a medkit: 25 HP over about 1 s with the weapon lowered (no firing while healing); up to **3** medkits carried. A heartbeat plays below 25 HP; red screen edges flash on every hit and pulse while low. **F3** deals 20 damage in debug builds. Values in `Config/GameRules.asset`.
72. **Supplies (Phase 15):** picked up by looking at them and pressing **E**; the prompt says "full" when there is no room. **Separate pistol ammo** (a magazine's worth, 12) and **primary ammo** (a magazine of whichever primary is held). Carry limits: rifle 180, SMG 210, shotgun 36, pistol 72 (`WeaponData.maxReserve`, 0 = six magazines). Placed **automatically by room type** by Build Building: per floor 2 medkits, 2 primary ammo cans, 1 pistol ammo box (`BuildingConfig`), each in a different side room where possible (medkits mainly medical/lab/storage/guardroom, ammo mainly armoury/guardroom/security/checkpoint), on a desk, counter or table surface (0.4–1.3 m) or on the floor by a free wall; a sealed pocket of type `storage` (a "supplies" pocket) gets one of each; nothing in the spawn room, corridors or cells.
73. **Checkpoints and respawn (Phase 15):** a checkpoint is recorded on stepping out of any stair arrival (real or dead end, not into a sealed pocket), and on leaving the spawn room (1.2 m outside the spawn door, facing out; the spawn room locks behind the player, so a respawn inside it trapped them). **First death:** the screen fades to dark red, "**YOU WENT DOWN – LAST CHANCE**", and the player comes back at the last checkpoint with full health only (ammo, medkits and the countdown are not restored). **Second death:** Game Over "**YOU DIED** / You didn't make it out." without the detonation flash, shake or explosion sound. The countdown Game Over is unchanged ("THE BOMBS WENT OFF"). `GameStateController` records the reason (`FailReason.Countdown` / `Killed`).
74. **Weapon and arms models (developer's downloads, 19–28 Oct 2026):** assault rifle **AK-47** (`AK47/AK47_2.fbx`, metal and wood texture sets), SMG **SIG MPX** (`MPX/MPX.obj`), shotgun **Remington 870 with Magpul furniture** (`Remington870/Remington870.fbx`; its loose shell and red-dot glow are left out, it aims through the centre of its sight glass), **pistol** (`Pistol/Pistol.fbx`; two loose rounds left out), and rigged **first-person arms** (`Art/Models/Arms/FPSArms.fbx`). Texture sets are reduced to ≤ 2K and packed for URP Lit by Claude (metallic + smoothness in one map, 16-bit maps converted); a model folder may hold several sets (`{Part}_BaseColor.png` is used for model materials whose name contains "part"). The first AK-47 (rigged, animated) was dropped: its animation parts (spare magazine, two cartridges) floated beside the gun. **Credits (29 Oct 2026, from the developer's screenshots of the Sketchfab pages):** AK-47 by **Lokeig, CC BY-NC 4.0** (non-commercial only: the game must not be sold while this model is in it), MPX SMG by **nebula075, CC BY 4.0**, Pistol by **DJMaesen, CC BY 4.0**, "Remington 870 with Magpul furniture" by **Medji, CC BY 4.0** (the page first sent, "Remington 870 Shotgun" by Andrei Milin, was a different model), "First Person arms" by **DJMaesen, CC BY 4.0**; all listed with links in `Art/Models/Weapons/CREDITS.md` and in the README's Credits section.
75. **Real sight picture (19 Oct 2026, developer's choice; replaces the angled aim of decision 70):** aiming brings the gun up level and straight with its sight on the crosshair: the sight glass or red dot if the gun has one, else the top of the front sight post. Long guns sit with the butt about 0.2 m behind the eye, the pistol is held out (back 0.45 m ahead). These are only the starting values; the developer tuned every weapon by hand (decision 76).
76. **First-person arms and the Weapon View Tuner (19–29 Oct 2026):** `ViewArms` (on the arms under the camera) bends each arm with two-bone IK every frame so the right hand holds the pistol grip and the left hand the handguard, pump or (pistol) the right hand; the hands are turned by a hand frame measured from the rig (knuckles direction; palm side from the thumb side, because this rig's rest-pose fingers bend backwards) and the fingers curl. **Reach assist:** when a grip is out of reach, the arms move forward just enough, so the hands never come off the gun. **Every value is per weapon and per pose (hip and aim)** and blends as the gun comes up: gun position and angle, both hands (position and angle), shoulders, elbows; per weapon also arm size, palm distance and finger bend (`WeaponData`; `Config/ViewArms.asset` only gives a new weapon its first values). **BreakOut08 → Weapon View Tuner:** weapon dropdown (puts that weapon in the hands in Play Mode), Hip / Aim switch (holds the pose), sliders, copy from the other pose or another weapon; changes are saved at once and Set Up Weapons keeps them. Tuning shared values made one weapon's fix break the others, which is why everything became per weapon and pose. **All four weapons were aligned by the developer (28–29 Oct 2026).**
77. **Weapon sounds (28 Oct 2026):** the assault rifle, pistol and shotgun shots, their reloads (shotgun: one shell insert, played per shell), the shotgun pump and the empty click are the developer's downloaded recordings, trimmed, faded and converted to mono OGG by Claude; the SMG shot (29 Oct 2026) is the one single shot at the start of Pixabay's "smgshoot2" (the rest of that file is bursts; a first cut wrongly used two bursts as variations) (the SMG reload stays CC0). All of these are from **Pixabay** (Pixabay Content License: free in a game, no attribution needed; the uploaders were not noted). Set Up Weapons assigns every weapon's sounds from the files in `Audio/Weapons` on every run (replace a file with the same name to change a sound). The 28 Oct cuts fade out slightly early and end with up to 0.3 s of silence (an ffmpeg seek mistake, fixed for the SMG cuts); harmless, left as the developer approved them.
78. **Shots and interaction ignore the player's own body (Phase 15 play-tests):** the camera sits inside the player's capsule, so rays aimed down (or against a wall) hit the player: shots damaged the player, and supplies on the floor could only be picked up while crouched. `PlayerWeapons` and `PlayerInteractor` now take the nearest hit that is not part of the player (shots also skip the Ignore Raycast layer, i.e. spent shells).
79. **Countdown 24:00 (29 Oct 2026, developer's choice after a full play-through):** with the hidden floor keys the developer used about 17 of the 20 minutes searching (two keys skipped with F4), with no enemies yet. `GameRules.countdownSeconds` 1440. Re-tune after the enemy phase.
80. **Key boards at the stair gates (29 Oct 2026, replaces the hidden floor key of decision 32):** every stair gate (real and dead end) is closed and locked and has its **own key board** on a free wall of the room in front of it, preferably 1–3 cells away (`FindWallNear` walks the room from the gate). The board ("STAIR KEYS") holds **six numbered keys in two rows of three**; one fits, chosen at random each run. E takes a key (the key held before goes back on its hook; the HUD shows "KEY 3"); E on the gate tries it (about 1.5 s): a wrong key plays the error sound and its tag turns from yellow to red once it is back on the hook; the right key opens the gate (it swings into the room and stays open) and stays in the lock. A key from the other gate's board does not fit. Each board has the normal white ceiling lamp 0.9 m in front of it (unless that cell already has one). Keys are the "Old Key" model (decision 82). Rejected on the way: a single key hidden on each floor (too small, too long to find), and a ring of keys taken to the gate (the developer wanted single keys fetched one by one).
81. **"YOU ARE HERE" floor plans (29 Oct 2026):** one wall map per indoor floor near where the player enters (outside the stair arrival; on B2, where the corridor has no free wall, inside the spawn room by the exit), drawn by Build Building from the layout: rooms, walls, doorways, windows, prison bars, both stair gates and stair blocks alike in yellow (it never shows which stair is real), and a red dot where the reader stands. It is turned so the direction the reader faces is "up". Unlit material, title and legend.
82. **Key model and gate sounds (29 Oct 2026):** the keys are "Old Key" by Meerschaum Digital (Sketchfab, CC BY 4.0; textures reduced from 4K to 1K), hung bow-up with the flat side out, 13 cm long, each with a small tag. Gate unlock: Pixabay "heavy door unlocking" (dragon-studio); wrong key: Pixabay "error" (u_31vnwfmzt6); locked rattle (no key) and key pickup: mixed from Kenney CC0 sounds already in the project. Kenney's site now refuses automated downloads (HTTP 403).
83. **Enemy roster (29 Oct 2026, developer's choice):** see §2.10: infected prisoners plus guards, riot officers, SWAT and soldiers; no other mutants. Characters from Sketchfab or Mixamo, animations from Mixamo (Humanoid, shared between characters), guns of their own (never the player's models).
84. **Security guard (Phase 17, 29 Oct–5 Nov 2026):** the developer's Sketchfab security guard (Mixamo skeleton) with Mixamo rifle animations (no run: the walk played faster stands in, the developer is happy with it); five guard guns of their own (MP5, HK MP5, Thompson, AR-18, M4A1; SCAR-L waits for an FBX/glTF download), one picked at random; the gun is placed in front of the chest pointing at the target and Humanoid IK pulls the hands onto it (holding approved by the developer). Behaviour: patrol or sentry post, sight (view cone, line of sight, crouching helps) and hearing of the player's shots, bursts of fire, keep distance, chase, search, give up, alert nearby guards; doors are left out of the navigation mesh and guards open them. Stats per floor in `Config/Enemies/Guard.asset`.
85. **Guard balance and placement (5 Nov 2026, after the developer found the low floors far too deadly):** every combat stat has a value on B2 and on G6, blended along a curve (exponent 1.3, so the first floors stay easy longer): health 60 → 200, damage per hit 3 → 12, aim spread 10° → 2.5°, reaction 1.8 → 0.4 s, view 14 → 35 m and 90° → 130°, hearing 10 → 30 m, alert radius 6 → 20 m, bursts 2–3 → 4–6 shots with 2–3 → 0.6–1 s pauses. On B2–G1 a guard's first burst at the player is a **warning that always misses** (over a shoulder). **Placement (developer's choice):** 2 guards in every major room (hall, checkpoint, security, armoury, guard room, mess, warden's office), 4–5 in every corridor, **none in side rooms or little-used rooms**; at least 4.5 m apart where possible; sentries in checkpoints, security rooms, armouries and guard rooms, patrols elsewhere; never within 15 m (cells) of the spawn room; at most 40 per floor, guards only on B2, B1, G1. All in `Config/Enemies/Guard.asset`.
86. **Lag fixes and runtime guards (5 Nov 2026, after a Profiler capture: ~27 FPS, CPU-bound, rendering 17 ms, guard scripts 2 ms):** (1) **occlusion culling**, baked with **BreakOut08 → Phase 17 → Bake Occlusion** (or **Bake Navigation and Occlusion**; smallest occluder 2.5 m, smallest hole 0.1 m); glass is never an occluder; Build Building clears the data, so bake again after every rebuild. (2) **Moon shadows only outdoors:** `LightZoneController` turns the moonlight's shadows off while the camera is inside the building footprint below the roof floor. (3) **Guards are created when the game starts:** Build Building writes only spawn points into an `EnemySpawner` on each floor's `Enemies` group (floor level, role, rendering layers), so `Main.unity` no longer stores every guard.
87. **No infected prisoners (6 Nov 2026, developer's choice):** the melee biological enemy is dropped to keep the game simpler; every enemy is a human shooter built on the guard's systems (AI, gun holding, animations, placement, runtime spawning). Character downloads checked the same day (`~/Downloads/characters`): `guard/gaurd.fbx` (rigged, 10k triangles, second guard look), `soldier-full-tactical-gear` (`Mark_1`, Character Creator rig, 84k triangles, 4K textures: for the soldier, to be reduced), `game-ready-low-poly-character-tactical` (not rigged, RAR5 archive: for SWAT after a Mixamo auto-rig), `black-squad-soldier-character` (not rigged; licence to check, may be a game rip), `security-guard (2)` (ValveBiped skeleton; licence to check), `re-outbreak-file-1-police-officer` (**not to be used**: ripped from a commercial game). No riot-gear model yet.
88. **Menus last (6 Nov 2026, developer's choice):** pause menu, main menu with the credits screen, intro text and the Project Overview window come in the last phase, before the final evaluation (two evaluations are still to come). The enemies come first.
89. **Officers (Phase 18, 6 Nov 2026; developer: "keep it simple, like a beginner made game, use the existing guns and assets"):** every officer uses the guard's AI, animations, controller and guard guns; types differ only in model, armour, stats, guns and floors (`Config/Enemies/{Guard,RiotOfficer,Swat,Soldier}.asset`, one table in `EnemySetupMenu.Types`). **Riot Officer** (G1–G3): `RiotOfficer.fbx` (the downloaded `gaurd.fbx`, its own pistol and cigarette hidden), body armour 0.5, slow, pushes in close, HK MP5 / Thompson. **SWAT** (G3–G5 and 10 in the yard): the soldier model with a darkened gear texture set, armour 0.3, accurate, keeps its distance, M4A1 / HK MP5. **Military Soldier** (G5 and 12 on the roof around the helicopter): the soldier model (`Mark_1`, textures 4K → 1K), armour 0.5, the best aim, M4A1 / AR-18. **Guard** keeps B2–G1 (MP5 / Thompson / AR-18). Armour reduces body hits only; head shots ignore it. Every enemy drops an ammo box 35 % of the time (primary twice as likely as pistol). Bodies stop animating 5 s after death. Each floor's enemies switch off while the camera is more than one floor away. On a floor with two types the tougher type picks its rooms first; a room is never shared. No shields, squads or new animations.
90. **Officer balance and lighter models (6 Nov 2026, developer: the officers "can kill in less than 1 sec"):** first values were far too strong (soldier 8–16 per hit, bursts of 4–7, no warning burst). Now per hit (B2 value → G6 value): riot 3 → 6, SWAT 3 → 7, soldier 4 → 8; spread riot 9° → 5°, SWAT 8° → 4°, soldier 7° → 3.5°; reaction riot 1.6 → 1.0 s, SWAT 1.4 → 0.9 s, soldier 1.2 → 0.8 s; bursts 2–3 (riot) or 2–4 shots with 1.0–2.8 s pauses; 0.15 s between shots; **every officer's first burst at the player is a warning that misses, on every floor.** Health and armour unchanged. The first play-test also showed 22–45 FPS upstairs: the soldier model was 23 meshes with 84k triangles (up to 1,127 skinned meshes drawn). **Both new models are merged into one mesh in Blender** (soldier reduced to 25k triangles; riot officer 9.7k, with its pistol and cigarette deleted).
91. **Stronger player guns (6 Nov 2026, developer's choice of "stronger guns" over more health, better medkits or damage resistance; changes decision 68):** damage per hit about +40 %: assault rifle 24 → **34**, SMG 16 → **22**, shotgun 14 → **20** per pellet (8 pellets), pistol 26 → **36**. Health (100 HP) and medkits (25 HP, 3 carried) unchanged.
92. **Bodies frozen mid-fall (6 Nov 2026, play-test):** two causes: the body was frozen a fixed 5 s after death, sometimes before the death animation had played (and off-screen bodies were not animated at all), and a floor's enemies switched off and on again (decision 89) had their animators reset, so bodies stood up again. Now a dead enemy animates even off-screen until its death animation has finished (at most 15 s), then stops; animators keep their state when switched off; a body woken mid-fall finishes falling. Dropped guns now go under the floor's enemy group instead of the scene root.
93. **Fewer enemies (6 Nov 2026, after a full play-through: B2 ≈ 2 min 20 s, B1 ≈ 1 min, G1 ≈ 3 min, G2 ≈ 3 min, both lives lost on G3 within 1.5 min; 56 enemies killed; median 104 FPS):** the developer found the fights too intense because too many enemies fire at once. Now **1 per major room and 2 (guards 2–3) per corridor**, and at most per floor: guards B2 14, B1 8, G1 8; riot officers G1 4, G2 10, G3 6; SWAT G3 5, G4 10 (+6 in the yard), G5 8; soldiers G5 6, G6 8 (on the roof, 6 around the helicopter). Before: B2 26, G1 19, G3 22, G4 32, G5 22.
94. **Enemy model credits (6 Nov 2026, from the developer's Sketchfab screenshots):** riot officer = "guard" by **DJMaesen, CC BY 4.0**; soldier and SWAT = "Soldier Full Tactical Gear (LowPolyGameReady)" by **DanlyVostok, CC BY 4.0**; listed in `Art/Models/Enemies/CREDITS.md` and the README. Same day, the rest: security guard = "Security Guard – Rigged 3D Model" by **Q.SARDOR** (13.3k triangles, matches); guns: MP5 "sub machine gun MP5" by **harway**, HK MP5 by **spelunkygamer12**, Thompson by **ljnovoa** (Luis Novoa), AR-18 by **TastyTony**, M4A1 SOPMOD Block II by **Harberth** (credits TastyTony); all **CC BY 4.0**. SCAR-L (abhilash bhaskara, CC BY) not used. **Every model in the game is now credited.** Not used and not to be used: the RE Outbreak police officer and the Black Squad soldier (both taken from commercial games).
95. **More medkits and ammo room (7 Nov 2026, developer's request after a full play-through: reached G4 in about 11 min, first life lost on B2 at 1 min 45 s, the second on G4 at about 13 min; 45 enemies killed):** medkits carried **3 → 6** (`GameRules.maxMedkits`; changes decisions 12/71, still 25 HP each); ammo carry limits doubled to **12 magazines** each: assault rifle 180 → **360**, SMG 210 → **420**, shotgun 36 → **72**, pistol 72 → **144** (`WeaponData.maxReserve`; changes decision 72). Supplies placed per floor are unchanged.
96. **Enemies cannot open doors (8 Nov 2026, developer's idea after another play-through: reached G4 at 8 min 50 s, both lives lost there within 80 s, then twice more within 45 s; median 109 FPS):** the real problem was many enemies joining and firing together. Now `GuardAI` no longer opens doors (the old `OpenDoorsAhead` is removed), and every door carries a carving `NavMeshObstacle` over its doorway (`Door_NavBlocker`, made at runtime on the wall piece) that is on while the door is shut: enemies stay on their side, path round it or wait, and the player can close a door to reload or heal. The player opens and closes doors as before. Changes decision 84 ("guards open them"). Also seen in the run and still open: deaths right at the G4 arrival and the respawn coming back into the same fight (proposed: no enemies near stair arrivals, a short protection after respawning, fewer SWAT on G4).
97. **Roof light and more medkits (9 Nov 2026, after the best run so far: B2 → G6 roof in about 15 min with ~9 min left, 111 enemies killed, 93 FPS median; both lives lost on the roof within 9 s, out of medkits, and the soldiers could not be seen in the dark):** floodlights (roof and yard) widened and brightened: angle 110° → **150°**, intensity 20 → **45**, range 25 → **32 m** (`BuildingConfig` defaults; the asset has no own values); **4 more roof floodlights** in `G6_Rooftop.txt` (outside the arrival house, middle west, east, beside the helipad; 12 in all). Medkits placed per floor B2 4, B1–G2 **3**, G3–G5 **4** (were 2); primary ammo G1–G5 3. **Enemies can now drop a medkit:** the drop list is primary, primary, pistol, medkit (35 % drop chance, so about 1 enemy in 11 leaves a medkit). The door change (decision 96) worked: G4 was cleared in under 2 min.
98. **Weaker soldiers and a no-damage debug key (9 Nov 2026, developer: the roof soldiers are "very very strong"):** military soldier health 160 → 300 becomes **136 → 255** and damage per hit 4 → 8 becomes **3.4 → 6.8** (both −15 %; aim, bursts and armour unchanged). **F7** (Editor and development builds only) switches no-damage mode on and off (`PlayerHealth.Invulnerable`; the health HUD shows "NO DAMAGE (F7)"; also blocks F3), so the roof and the escape can be tested without fighting.
99. **Real helicopter and more roof soldiers (9 Nov 2026):** the helicopter model the developer downloaded for evaluation 1.2 (branch and tag `evaluation-1.2`, commit `2874a53`, built from Phase 13 in the evaluation folder; it was never recorded in this file) is brought into `main`: `Art/Models/Helicopter/` (body, main rotor, tail rotor as OBJ, prepared in metres; albedo, normal, metallic/smoothness, occlusion, emission maps) and `EscapeSetupMenu.BuildModelHelicopterPrefab` (size ×1.5 ≈ 10 m, rotor hubs as pivots so the existing `Spinner`s turn them, two box colliders, material `Materials/Props/Helicopter_Model.mat`); **BreakOut08 → Phase 9 → Set Up Escape** uses the model when it is there and falls back to the box helicopter otherwise. Source download: `~/Downloads/helicopter.zip` (Sketchfab, 2018 textures); credit (2 Dec 2026, from the developer's screenshot): **"Helicopter" by irs1182, Sketchfab, CC BY 4.0** (27.5k triangles), in `Art/Models/Helicopter/CREDITS.md` and the README. Roof soldiers 8 → **11** (`Soldier.asset`: G6 maximum 11, outdoor count 9).

**Working assumptions** 🔵 (proposed and not objected to; all values must be configurable):

| Assumption | Value |
|---|---|
| Units | 1 Unity unit = 1 m |
| Building grid cell | 3 m |
| Floor-to-floor height | 4 m |
| Player height (standing / crouched) | 1.8 m / 1.0 m |
| Speeds (walk / sprint / crouch) | 4 / **7.5** / 2 m/s (sprint raised from 6.5 after the Phase 1 play-test) |
| Jump height | about 1 m |
| Field of view | 75° |
| Mouse sensitivity | Adjustable |
| Floor size | No fixed footprint; each floor is as large as its layout needs, tuned after playtesting |
| Medkit key | H (confirmed in Phase 15) |
| Exterior in prototype | Not walkable; seen only through windows and with the debug camera |
| Debug tools | Free-fly camera on F1, and a short-timer option for testing Game Over. Development builds only, removed from release builds. |
| Performance target | 60 fps at 1080p on the development laptop; textures no larger than 2K; medium shadows |
| Game Over actions | Restart and Quit |

---

## 4. Rejected ideas and exclusions

Do not reintroduce any of these.

### 4.1 Explicit exclusions from the game brief
- Multiplayer.
- Procedural generation of the gameplay world. Procedural or scripted *construction tools* used during development are allowed.
- Open-world traversal.
- Crafting and skill trees.
- Advanced or learning-based AI.
- Weapon attachments and upgrades.
- Complex inventory systems.
- Complex multi-step puzzles.
- Gas and gas-mask mechanics.
- A dedicated stealth system.
- ~~Misleading-path navigation~~: **removed from the exclusions by the developer on 11 Oct 2026.** Dead-end stairs that look like the real way up are now allowed (§2.4). Other misleading-route mechanics stay excluded.
- Multiple endings.

### 4.2 Ideas changed or rejected during planning

| Rejected or obsolete | Replaced by |
|---|---|
| "Fake paths" as misleading routes | Honest side branches and dead-end rooms (§2.4). **Partly reinstated 11 Oct 2026:** dead-end stairs may look like the real way up. |
| Stairs stacked at the same position on every floor | A different stair location per floor, plus dead-end stairs (§2.4) |
| Ctrl for crouch | C |
| A fixed floor footprint of about 50 × 30 m | No fixed footprint; size follows the layout |
| A permanent countdown HUD | Wall clocks on every floor |
| Countdown expiry consuming the respawn | Expiry is always final |
| A walkable exterior balcony on G2 for the evaluation | Windows plus a debug camera |
| A main menu in the first evaluation | Deferred to a later phase |
| Moving `Assets/Settings` (URP assets) into `_Project` | Left in place to avoid breaking references |
| IL2CPP Windows builds | Mono only; IL2CPP for Windows cannot be built from Linux |
| Unity Version Control (Plastic) | Git with Git LFS |
| JetBrains Rider integration | VS Code |
| Visual Scripting | C# only |
| Timeline package | Removed for now; may return only if the extraction needs a cutscene |
| Ubuntu-specific setup commands | Fedora (`dnf`) |
| Creating sandbox scenes in Phase 0 | Each sandbox scene is created in the phase that needs it |
| ProBuilder for architecture | Simple config-generated geometry; Asset Store meshes can replace it later |

---

## 5. Development plan

### 5.1 Workflow rules
- Work in explicit phases. Each phase has:
  - A defined objective and a limited scope.
  - Specific deliverables and a clear definition of done.
  - A testing procedure.
  - A closing report listing changed files, remaining issues, and required manual actions.
- Present each phase's plan and get the developer's approval before implementing it.
- Commit to Git at the end of each verified phase, and before any major change.

### 5.2 First evaluation requirements
1. A visible island with surrounding ocean, at night under a full moon, kept dark.
2. A prison building on the island.
3. Four connected, explorable floors: B2, B1, G1, G2.
4. Reusable architecture and environment components.
5. A working first-person player controller.
6. Collision that lets the player navigate correctly.
7. A 20-minute countdown that starts on leaving the B2 spawn room.
8. A failure state when the countdown expires, with a visually polished Game Over screen.
9. A stable project that can be demonstrated in Unity.

Weapons, enemies, floors G3–G6, advanced interface systems, and extraction come in later phases.

### 5.3 Phases to the first evaluation

| Phase | Objective | Key deliverables | Done when |
|---|---|---|---|
| **0. Setup** | A verified foundation | Project, folders, assemblies, Git, package cleanup | No Console errors, settings verified, clean commit (see §7) |
| **1. Player** | A controller that feels right | Input reader, first-person controller, player prefab, `Sandbox_Player` test scene | All movement works; no clipping through walls; crouch cannot stand up into a ceiling |
| **2. Modular kit** | Reusable architecture pieces | `BuildingConfig`, architecture prefabs, base materials | Pieces snap together; the player passes doorways and stairs without snagging |
| **3. Builder + B2** | Automated construction and the first floor | `FloorLayout` format, `BuildingBuilder` editor tool, B2 with spawn room and reserved weapon-selection area | B2 rebuilds identically every time; hand-placed objects survive a rebuild |
| **4. B1, G1, G2** | Four connected floors | Three layouts, aligned stair cores, side branches, windows on G1/G2 | The player can walk from the B2 spawn room to G2 |
| **5. Exterior** | Island, ocean, night | Terrain (planned for the G4 plateau), ocean material, night sky and moonlight, building set into the terrain | Island visible from the windows and the debug camera; dark but readable |
| **6. Countdown** | A working timer | `CountdownTimer`, start trigger, wall-clock prefab on all four floors | Timer starts once on leaving the spawn room; all clocks stay in sync; pause freezes it |
| **7. Failure + polish** | A demonstrable prototype | `GameStateController`, `GameOverScreen`, debug short timer and free camera, Windows (Mono) build | Expiry shows Game Over smoothly; Restart works. (Windows build test postponed until after the evaluation, §7.9.) |

### 5.4 Later phases (not yet scheduled in detail)
- Weapons and the spawn-room weapon selection.
- Health, medkits, ammunition, checkpoints, and respawn.
- Keys and locked stair gates (§3 items 32–33): E-interaction, key pickups hidden on props, key on the HUD, gates that lock and open.
- Enemies, in order of introduction.
- Floors G3 to G6, including the G4 yard and the extraction.
- Full HUD, inventory, pause menu, main menu.
- Audio, contamination effects, props, and visual polish.

---

## 6. Technical environment

| Item | Value | Status |
|---|---|---|
| OS | Fedora Linux **44** (kernel `7.2.9-200.fc44.x86_64`) | ✅ |
| Unity Editor | **6000.6.4f1** (Unity 6.6, a supported update release, not LTS) | ✅ |
| Other installed editor | `6000.5.7f1` is also installed in Unity Hub. **Never open this project with it.** It can be uninstalled. | ✅ |
| Project path | `~/UnityProjects/Breakout08` | ✅ |
| Template | Universal 3D (URP) | ✅ |
| URP | `com.unity.render-pipelines.universal` 17.6.0 | ✅ |
| Input System | `com.unity.inputsystem` 1.20.0; Active Input Handling = Input System Package (New) | ✅ |
| uGUI (includes TextMeshPro) | `com.unity.ugui` 2.6.0, installed explicitly | ✅ |
| AI Navigation | `com.unity.ai.navigation` 2.0.14 (kept for enemy pathfinding later) | ✅ |
| Test Framework | `com.unity.test-framework` 1.8.0 (kept) | ✅ |
| VS integration | `com.unity.ide.visualstudio` 2.0.26 | ✅ |
| ProBuilder | **Not used** (decided 11 Oct 2026). Never installed. Architecture is simple geometry generated from `BuildingConfig`. | ✅ |
| Windows Build Support (Mono) | Installed for 6000.6.4f1 (`win64_player_development_mono` / `nondevelopment_mono` present) | ✅ |
| GPU | NVIDIA RTX 3050 Laptop, 4 GB VRAM; driver 615.71.09 | ✅ |
| Unity on the dedicated GPU | Unity Hub launched via "Launch using Dedicated Graphics Card"; `nvidia-smi` shows the Unity Editor process | ✅ |
| Laptop | ASUS TUF A15, Ryzen 7445HS (as reported), 16 GB RAM | ✅ (reported) |
| Git | 2.56.0, default branch `main` | ✅ |
| Git LFS | 3.7.1, `git lfs install` run | ✅ |
| .NET SDK | 10.0.112 | ✅ |
| VS Code | Extensions: `visualstudiotoolsforunity.vstuc`, `ms-dotnettools.csdevkit`, `ms-dotnettools.csharp`. Unity's External Script Editor preference is `/usr/bin/code`. | ✅ |
| Claude Code | Local session in VS Code, opened on the project | ✅ |
| Git remotes | `origin` = **github.com/DivyamM8/BreakOut-08** (private until after the evaluation, then public); `evaluation` = **github.com/DivyamM8/BreakOut-E1** (private, evaluation snapshots only). GitHub CLI `gh` installed, logged in as DivyamM8 (HTTPS). | ✅ |

### Version-specific constraints (verified against Unity documentation during planning)
- **Do not upgrade the editor mid-project.** Unity 6.6 is not an LTS release. Any future upgrade (e.g. to 6.7 LTS) must be its own phase, with a Git checkpoint first.
- **URP uses Render Graph only.** Compatibility Mode was removed in Unity 6.3.
  - Do not write custom renderer features unless absolutely necessary; use built-in Volume effects instead.
  - Check that any Asset Store asset with custom render passes supports Render Graph / Unity 6.3+ before using it.
- **uGUI must stay an explicit dependency.** From Unity 6.5, it is no longer included automatically through the render pipeline packages.
- **Windows builds from Linux use the Mono scripting backend.** IL2CPP for Windows cannot be built here.
- **Verify APIs against the Unity 6000.6 documentation** before using them. Do not rely on memory of older Unity versions.
- **Fedora is not an officially supported Unity platform** (Ubuntu and RHEL are). If an editor problem looks platform-specific, identify it as such rather than changing project code to work around it.
- **Ctrl key shortcuts** can conflict with editor shortcuts during Play Mode. Crouch is on C, so this no longer matters for crouch.

### Known harmless Console warnings
- *"GameView reduced to a reasonable size for this system (…)"* repeated on every repaint: the Game view's resolution dropdown is set to a size that does not fit the window (common with Linux display scaling). Editor-only and per user (`UserSettings/`), but it floods Editor.log. Fix: choose **Free Aspect** or **16:9 Aspect** in the Game view's resolution dropdown.
- *"Assembly for Assembly Definition File '…BreakOut08.Runtime.asmdef' / '…BreakOut08.Editor.asmdef' will not be compiled, because it has no scripts associated with it."* Expected until each assembly contains a script (Phase 1 for Runtime).

### Git configuration
- **`.gitignore`** excludes:
  - `Library/`, `Temp/`, `Obj/`, `Build/`, `Builds/`, `Logs/`, `UserSettings/`, `MemoryCaptures/`, `Recordings/`.
  - IDE files: `.vs/`, `.vscode/`, `*.csproj`, `*.sln`, `*.slnx`, and similar.
  - `*.unitypackage` and temporary files.
- **`.gitattributes`:**
  - Marks Unity text assets as text.
  - Tracks large binary files through Git LFS, using case-insensitive patterns: textures, models, `.blend`, audio, fonts, `.mp4`.
  - `Assets/_Project/Art/Terrain/*.asset` (binary TerrainData) is LFS and not text (added in Phase 5).
- Empty project folders contain `.gitkeep` files so Git tracks them.
- **Commit identity:** repository-local `user.email` = `190743196+DivyamM8@users.noreply.github.com` (GitHub noreply), so the personal email never appears in public history. On 12 Oct 2026 all earlier commits were rewritten to this address (§7.11); commit hashes quoted in this document before that date refer to the old history.

---

## 7. Work completed so far

### 7.1 Verified ✅
- Software installed and confirmed:
  - NVIDIA driver, Git, Git LFS, .NET SDK 10.
  - VS Code with the Unity extensions.
- Unity project `Breakout08` created at `~/UnityProjects/Breakout08` with Unity 6000.6.4f1 and the URP template.
- Template tutorial content removed (`TutorialInfo`, `Readme`).
- `SampleScene` renamed to `Main` and moved to `Assets/_Project/Scenes/Main.unity`. The old `Assets/Scenes` folder was removed. `Main` is the only scene in Build Settings.
- Folder structure created:

```
Assets/
  _Project/
    Art/  Config/  Input/ (InputSystem_Actions, moved here in Phase 1)  Materials/  Shaders/
    Prefabs/   Architecture/  Player/  Props/  UI/
    Scenes/    Main.unity
    Scripts/   BreakOut08.Runtime.asmdef
               Core/  Environment/  Player/  Timer/  UI/
               Editor/  BreakOut08.Editor.asmdef
  Settings/    (URP template assets, left in place: PC and Mobile renderers and pipeline assets,
                DefaultVolumeProfile, SampleSceneProfile, URP global settings)
```

- **Assembly definitions:**
  - **`BreakOut08.Runtime`**
    - Root namespace `BreakOut08`; covers all of `Scripts/` except `Editor/`.
    - No references yet.
  - **`BreakOut08.Editor`**
    - Root namespace `BreakOut08.Editor`; Editor platform only.
    - References `BreakOut08.Runtime`; `autoReferenced: false`.
  - Package references (e.g. `Unity.InputSystem`) are added in the phase that first uses them.
- Git repository initialized. `.gitignore` and `.gitattributes` created.
- Initial commit: **`c45b419` — "Phase 0: project setup, folder structure, assemblies"**.
- Unity runs on the RTX 3050.
- **Project inspection against this document (11 Oct 2026):**
  - Project settings confirmed: `activeInputHandler: 1` (New Input System), `m_ActiveColorSpace: 1` (Linear), `m_SerializationMode: 2` (Force Text) in `EditorSettings.asset`, `m_Mode: Visible Meta Files`, Standalone default quality = 1 (PC).
  - `git ls-files | grep -cE '^(Library|Temp|Logs|UserSettings)/'` prints `0`.
  - No `error CS` lines in `Logs/Editor.log` (before the package cleanup).
  - External Script Editor preference = `/usr/bin/code`.
  - Windows Build Support (Mono) installed.
- `CLAUDE.md` added to the project root.
- Package cleanup: removed `com.unity.collab-proxy`, `com.unity.ide.rider`, `com.unity.timeline`, `com.unity.visualscripting` from `Packages/manifest.json`. Unity re-resolved packages (`packages-lock.json` updated, none of the four remain) and `Logs/Editor.log` shows 0 `error CS` lines.
- GPU Resident Drawer disabled in `Assets/Settings/PC_RPAsset.asset` (§3 item 19). Developer confirmed the Console is clean afterward.
- Commit: **"Phase 0: package cleanup, disable GPU Resident Drawer, add CLAUDE.md"**.

### 7.2 Unverified or pending 🟡

None. **Phase 0 is closed** (11 Oct 2026). The developer confirmed that Assets → Open C# Project opens VS Code.

### 7.3 Phase 1 (first-person controller) ✅ closed
Approved plan: input reader, CharacterController-based controller, config asset, cursor lock, one-click editor setup, `Sandbox_Player` scene.

Created or modified so far:
- `Assets/InputSystem_Actions.inputactions` (modified): Player map rebuilt for §2.5. Actions: Move (WASD), Look (`<Mouse>/delta`), Jump (Space), Crouch (C), Sprint (Left Shift), Interact (E), Attack (LMB), Aim (RMB), Reload (R), SwitchWeapon (Q, `<Mouse>/scroll/up`, `<Mouse>/scroll/down`), UseMedkit (H), Inventory (Tab), Pause (Esc). Previous/Next and the template's arrow-key move bindings removed. UI map kept, keyboard and mouse bindings only. Only the `Keyboard&Mouse` control scheme remains. The scroll bindings on SwitchWeapon are untested until the weapons phase reads them.
- `Scripts/BreakOut08.Runtime.asmdef` (modified): references `Unity.InputSystem`.
- `Scripts/Player/PlayerInputReader.cs`: the only input reader; uses the project-wide asset via `InputSystem.actions`, Player map. Exposes `Move`, `Look`, `JumpPressed`, `CrouchPressed`, `SprintHeld`.
- `Scripts/Player/FirstPersonController.cs`: look (pitch clamp), walk/sprint (forward only, not crouched)/crouch speeds with acceleration, toggle crouch with a SphereCast headroom check, jump (from the ground, not crouched), gravity and ground stick. Pivot at the feet; camera child at `height - eyeOffsetFromTop`.
- `Scripts/Player/PlayerMovementConfig.cs`: ScriptableObject with all tunables. Defaults: walk 4, sprint 7.5, crouch 2 m/s; ground accel 40, air accel 8 m/s²; jump 1 m; gravity 15 m/s²; height 1.8/1.0 m; radius 0.35; eye offset 0.15; slope 45°; step 0.3; skin 0.035; FOV 75; sensitivity 0.1°/pixel; pitch limit 85°.
- `Scripts/Core/CursorLock.cs`: locks/hides the cursor while enabled.
- `Scripts/Editor/PlayerSetupMenu.cs`: menu **BreakOut08 → Phase 1 → Build Player and Sandbox**. Creates `Config/PlayerMovementConfig.asset`, `Prefabs/Player/Player.prefab`, `Materials/Sandbox/*.mat` and `Scenes/Sandbox_Player.unity`. Never overwrites existing assets; delete one to recreate it.

Also done:
- `InputSystem_Actions.inputactions` moved to `Assets/_Project/Input/` inside Unity; GUID `052faaac586de48259a63d0c4782560b` unchanged, still the project-wide actions asset.
- Menu run; created `Config/PlayerMovementConfig.asset`, `Prefabs/Player/Player.prefab`, `Materials/Sandbox/Sandbox_Floor|Wall|Obstacle.mat`, `Scenes/Sandbox_Player.unity` (not in Build Settings; test scene only).
- `ProjectSettings/URPProjectSettings.asset`: URP added `m_ProjectSettingFolderPath` automatically (harmless).

Tests (developer play-test in `Sandbox_Player`, 11 Oct 2026; Editor.log: no compile errors):
- Passed: WASD and mouse look; sprint; jump; 0.1–0.3 m steps walkable and 0.4 m needs a jump; 4 m staircase; crouch tunnel needs crouch; walls and corners; 1.2 m and 0.9 m doorways.
- Sprint felt too slow at 6.5 m/s, raised to 7.5 m/s (developer to confirm the feel; tune in `PlayerMovementConfig.asset`).
- 50° ramp: not walkable, but no sliding and climbable by jumping. Kept by decision (§3 item 22).

### 7.4 Phase 2 (modular architecture kit) ✅ closed
Approved plan: config-generated kit prefabs (no ProBuilder), a one-click kit generator, and a `Sandbox_Kit` test building.

Created or modified so far:
- `Scripts/Environment/BuildingConfig.cs` (`BreakOut08.Environment`): ScriptableObject with every architecture dimension. Defaults: cell 3 m, floor height 4 m, slab 0.3 m, wall 0.2 m (wall height 3.7 m), door 1.2 × 2.2 m with 0.08 m frame, window 1.5 × 1.5 m at 1.0 m sill with 4 bars, cell door 1.0 m, bar spacing 0.15 m and thickness 0.04 m, 20 steps per floor, 0.3 m step run, 0.25 m step thickness, railing 1.0 m with a 2.0 m invisible blocker, building origin (0, 0, 0). Derived: wall height, step rise, flight run, stair landing depth (1.4 m).
- `Scripts/Editor/ArchitectureKitBuilder.cs`: menu **BreakOut08 → Phase 2 → Build Architecture Kit**. Creates `Config/BuildingConfig.asset` and `Materials/Architecture/` (Concrete_Floor, Concrete_Wall, Metal_Dark, Glass) only if missing; **overwrites** the 10 prefabs in `Prefabs/Architecture/` every run. Kit prefabs must not be edited by hand. Piece conventions are documented at the top of the file.
- `Scripts/Editor/KitSandboxMenu.cs`: menu **BreakOut08 → Phase 2 → Build Kit Sandbox**. Creates `Scenes/Sandbox_Kit.unity` (three storeys of the same 4 × 4 cell plan: two rooms, corridor, closed and open cells, windows, stair core; roof; ground; flat ambient light; player). Never overwrites the scene.
- `Scripts/Editor/BlockoutGeometry.cs`: shared editor helpers (box, invisible blocker, group, Lit and transparent materials, folder creation).
- `Scripts/Editor/PlayerSetupMenu.cs` (modified): now uses `BlockoutGeometry`; behaviour unchanged.

Also done:
- Both menus run; created `Config/BuildingConfig.asset`, `Materials/Architecture/*.mat`, the 10 prefabs in `Prefabs/Architecture/`, and `Scenes/Sandbox_Kit.unity` (not in Build Settings; test scene only).

Tests (developer play-test in `Sandbox_Kit`, 11 Oct 2026; Editor.log: no compile errors):
- Passed: no gaps or flickering; all doorways passable; closed cell blocks, open cell enterable; windows see-through and blocking; stairs smooth up and down across three storeys; top-storey railings block, including jumps; changing Door Width and rebuilding the kit updated every doorway in the scene (reset to 1.2 m afterward).
- Glass looks like glass from outside but almost invisible from inside. Expected with this lighting: the exterior face is lit by the directional light, the interior face only by dim ambient, and the material is 18% opaque. Acceptable for the night setting (the player should see out); tune the alpha of `Materials/Architecture/Glass` Base Color later if needed.

### 7.5 Phase 3 (layout format, building builder, B2) ✅ closed
Approved plan: text-grid floor layouts, a validated one-click builder that only rebuilds `Building`, and the B2 floor in `Main`.

Created or modified so far:
- `Scripts/Environment/FloorLayout.cs`: ScriptableObject per floor (`floorId`, `displayName`, `underground`, `layoutText`).
- `Scripts/Environment/LayoutMarker.cs`: `LayoutMarker` component and `LayoutMarkerType` (PlayerSpawn, WeaponSelection, TimerStart, WallClock), with scene gizmos. Later phases find markers instead of hard-coding positions.
- `Scripts/Environment/BuildingConfig.cs` (modified): ordered `floors` list (bottom to top).
- `Scripts/Editor/FloorLayoutParser.cs`: parses the text grid; reports invalid characters with line and column.
- `Scripts/Editor/BuildingBuilder.cs`:
  - **BreakOut08 → Phase 3 → Prepare Main Scene** (one-time): removes the template Main Camera, sets temporary flat ambient light, creates the `Building` and `Level` roots, saves `Main`.
  - **BreakOut08 → Build Building**: validates every layout (errors cancel the build without touching the scene), clears and rebuilds only `Building` (one `Floor_<ID>` per floor with Floor, Stairs, Walls, Corners, Ceiling, Markers groups), places the player under `Level` at the spawn marker if no player exists (never moves an existing one), saves the scene, and logs a layout signature (FNV-1a hash of every placement) for the rebuild-is-identical check.
  - Stairs: `U` → `Stair_Core_Bottom`, `V` → `Stair_Core_Top`, rotated so the core's entry faces the doorway side. Roof slabs are added over cells with no floor above.
- `Config/Floors/B2_HoldingBlock.txt` and `Config/Floors/B2.asset` (underground); `BuildingConfig.asset` now lists B2.
- B2 layout: spawn room (SW, 3 × 3 cells, P facing the exit, R along the west wall), exit `E` into the south cell-block corridor (cells both sides, some open), janitor closet (east end), checkpoint (north), west and east halls, storage (west), north cell block, guard room, old stair (NW `U`, dead end once B1's pocket exists), real stairwell (NE `U`, via the east lobby). Five `K` clock spots. Main route about 75 m.

Also done:
- Prepare Main Scene run: template Main Camera removed, flat ambient set, `Building` and `Level` roots created. Build Building run: B2 built into `Main`; the player was placed under `Level`.

Tests (11 Oct 2026):
- Rebuild identical: three builds logged the same signature `49C60F48` (789 pieces and markers) in Editor.log.
- Hand-placed cube under `Level` survived a rebuild (developer confirmed; cube then deleted).
- Play-test (developer): every doorway passable, no gaps, stairs smooth; both stairs end at the ceiling as expected until B1 exists.
- Console: only the two expected "stair ends at the ceiling" warnings. Two `NullReferenceException: SerializedObject of SerializedProperty has been Disposed` errors appeared once during the script reload; the stack trace is entirely inside Unity's `GameObjectInspector`/`SceneView` cleanup (no project code), and they did not recur. Treat as a harmless editor glitch.

**Pacing baseline (B2, no enemies, walking, developer stopwatch):** spawn exit → real stairs **≈ 25 s** knowing the route; full exploration **≈ 1 min 10 s**. A first-time player will land between these. Reaching the 2–2.5 min target depends on enemies, doors and keys in later phases. If B2 still feels short then, enlarge it or lengthen the route. Recheck after the enemy phase.

### 7.6 Phase 4 (floors B1, G1, G2; revised B2) ✅ closed
Approved plan (revised twice by the developer): 28 × 20 grid, corridors ≥ 2 cells, rooms mostly ≥ 3 × 3 cells, stairs at a new position on every floor, dead-end stairs into sealed pockets, a barred gate (open for now) in front of every stair up, windows on G1/G2.

Stairs (grid corner of each 2 × 2 block; entry side in brackets):

| Floor | Arrives from below | Real way up | Dead-end stair up | Sealed pocket |
|---|---|---|---|---|
| B2 | (spawn) | (26, 18) [S] | (0, 18) [S] | — |
| B1 | (26, 18) [S] | (0, 2) [E] | (26, 2) [W] | (0, 18), supplies |
| G1 | (0, 2) [E] | (13, 18) [S] | (0, 9) [E] | (26, 2), empty |
| G2 | (13, 18) [S] | (26, 0) [W], ends at the ceiling until G3 | none yet | (0, 9), supplies |

Created or modified so far:
- `Config/Floors/B2_HoldingBlock.txt` redrawn on 28 × 20; new `B1_ContaminationWard.txt`, `G1_SecurityWing.txt`, `G2_CellBlockEast.txt` and `B1.asset` (underground), `G1.asset`, `G2.asset`. `BuildingConfig.asset` lists B2, B1, G1, G2. Each file's header describes its main route and side branches.
- The layouts were generated from room maps with a throwaway script that also simulated walking them (not part of the project). Results: every room reachable except closed prison cells and the sealed pockets; pockets have no exit except their stair; main route to the real stairs ≈ 123 m (B2), 138 m (B1), 135 m (G1), 129 m (G2). Windows only face the true outside, never next to stair blocks.
- `BuildingConfig.cs`: `stairGateWidth` (1.2 m).
- `ArchitectureKitBuilder.cs`: new piece `Wall_StairGate` (bar wall with a 1.2 m opening and a hinged leaf `Gate`, built swung open at −90°, rotation 0 = closed, with a lock box); cell bars and gate share `BuildBarWall`; `IsKitComplete()` so the builders rebuild the kit when a piece is missing.
- `FloorLayoutParser.cs` / `BuildingBuilder.cs`: `G` edge character → `Wall_StairGate`; counts as a doorway for stair orientation; every `U` entrance must be `G`.

Play-test 1 (developer, 11 Oct 2026): corridors, rooms, stairs and windows good. **Bug found:** a standing player had to crouch halfway up every stair. Cause: `Stair_Core_Top` covered the stairwell with slabs at the upper floor level; the slab over the mid landing (2.0 m) has its underside at 3.7 m, leaving 1.7 m for a 1.8 m player. The bug also existed in `Sandbox_Kit`'s top storey since Phase 2 but was not noticed. **Fix:** `Stair_Core_Top` now covers only the floor landing strip and rails the open stairwell (landing edge on the left half, centre wall); the right half of the landing edge stays open where the flight from below arrives.

Timing: the developer chose **not to record per-floor timing yet**; floors feel right in size while empty, and timing will be measured once obstacles, challenges and enemies exist.

Play-test 2 after the fix (developer, 11 Oct 2026): all stairs climbed standing with no head bumps; railings block walking and jumping; dead-end stairs lead into their sealed pockets and back.

Evidence (Editor.log): kit rebuilt with 11 prefabs; three four-floor builds all logged signature `63E2B573` (5369 pieces and markers); only warning: G2's stair ends at the ceiling (expected until G3); no compile errors. The kit rebuild also regenerated `Stair_Core.prefab` and `Stair_Core_Bottom.prefab` (same geometry, new internal IDs).

### 7.7 Phase 5 (island, ocean, night) ✅ closed
Approved plan: config-driven island terrain with holes under the building and the G4 plateau, custom ocean and night-sky shaders, moonlight/fog/ambient/post-processing, and ceiling lamps replacing the temporary flat light.

Created or modified so far:
- `Scripts/Environment/IslandConfig.cs`: terrain size (512 m, 1 sample per metre), base height −40, range 100; island centre offset (0, 20) from the building centre; sea −12, seabed −35; ground floor index 2 (G1), plateau floor index 5 (G4), ground 0.05 m below those floors; island radii 170 × 145 m, cliff band 28 m, coast noise 0.16, flat pad 30 m around the building, hills 4 m; plateau gap 6 m, depth 60 m, side margin 10 m, outer slope 18 m (2 m drop on the building side); moonlight rotation (28, 205, 0), colour, intensity (brightened after play-test 1, see below); fog colour and density (exponential squared); trilight ambient colours.
- `Scripts/Editor/IslandBuilder.cs`:
  - **BreakOut08 → Phase 5 → Build Island**: reads the building footprint from the floor layouts; creates `Art/Terrain/IslandTerrainData.asset` (heights, holes under every cell that has a floor at G1 or above, rock/grass/dirt painted by slope, shoreline and yard) and generated placeholder textures and terrain layers in `Art/Terrain/`; places `Environment/Island` (terrain) and `Environment/Ocean` (4 km plane, `Materials/Environment/Ocean.mat`). Asks before replacing an existing terrain (hand sculpting would be lost).
  - **BreakOut08 → Phase 5 → Apply Night Setup**: the scene's directional light becomes `Moonlight` (also `RenderSettings.sun`); skybox `Materials/Environment/NightSky.mat` (horizon synced to the fog colour); fog; trilight ambient (replaces the Phase 3 flat light); the Global Volume uses the new `Config/Rendering/NightVolumeProfile.asset` (ACES tonemapping, bloom 0.35, vignette 0.32, post-exposure 0.8, contrast 12, saturation −18, white balance −12). `SampleSceneProfile` is no longer used by `Main` but is left in place.
- `Shaders/Ocean.shader` (`BreakOut08/Ocean`): unlit-style URP shader; ripples from four travelling sine waves (no textures), fresnel sky reflection, moon glint from the main light, per-pixel fog.
- `Shaders/NightSky.shader` (`BreakOut08/NightSky`): gradient, procedural twinkling stars, full moon with glow drawn in the direction of `_MainLightPosition`. **Deviation from the plan:** the planned `SkyMoonSync` component was not needed, because URP sets `_MainLightPosition` globally every frame.
- `BuildingConfig.cs`: lamp colour, intensity 4, range 8. `ArchitectureKitBuilder.cs`: `Ceiling_Lamp` piece (housing, emissive panel `Materials/Architecture/Lamp_Emissive.mat`, point light without shadows); 12 kit pieces. `BlockoutGeometry.cs`: emissive material helper. `FloorLayoutParser.cs` / `BuildingBuilder.cs`: `L` cell → `Ceiling_Lamp`. `BuildingBuilder.GetOrCreateRoot` is now `internal` (shared with `IslandBuilder`).
- `BreakOut08.Editor.asmdef`: references `Unity.RenderPipelines.Core.Runtime` and `Unity.RenderPipelines.Universal.Runtime` (volume profile).
- All four layouts regenerated with `L` lamps (about one per 3 cells per room, anchored to each room's corner; prison cells and stair blocks unlit): B2 50, B1 56, G1 64, G2 48. Walls, routes and pockets unchanged.

Play-test 1 (developer, 11 Oct 2026): everything works (island, plateau, ocean, sky, terrain holes, lamps, windows); Editor.log shows no compile or shader errors (kit 12 pieces; building signature `411D8D06`, 5587 pieces and markers; terrain 5040 hole samples). **Too dark outside and somewhat dark inside**, and the evaluation must also be shown from outside. Brightened (in the assets and the script defaults):
- `IslandConfig.asset`: moonlight intensity 0.4 → **1.0**, colour (0.62, 0.72, 0.95) → (0.7, 0.78, 0.95); fog density 0.006 → **0.0035**, fog colour (0.02, 0.03, 0.045) → (0.045, 0.06, 0.085); ambient sky/equator/ground (0.05, 0.06, 0.09) / (0.03, 0.035, 0.05) / (0.01, 0.01, 0.012) → **(0.16, 0.19, 0.27) / (0.1, 0.12, 0.16) / (0.04, 0.04, 0.045)**.
- `NightVolumeProfile.asset`: post-exposure 0.3 → **0.8**.
- `BuildingConfig`: lamp intensity 2.5 → **4**, range 7 → **8 m**.

How to tune further: outside → edit `Config/IslandConfig` and run Apply Night Setup; lamps → edit `Config/BuildingConfig` and run Build Architecture Kit; overall exposure → edit `Config/Rendering/NightVolumeProfile` (applies live).

Play-test 2 (developer, 11 Oct 2026): after the brightening, inside and outside both approved ("everything is right"). Editor.log: no compile or shader errors.

Git: `IslandTerrainData.asset` is binary (Unity always writes TerrainData in binary, 2.2 MB). Because `.gitattributes` marks `*.asset` as text, a more specific rule now sends `Assets/_Project/Art/Terrain/*.asset` through Git LFS as binary.

### 7.8 Phase 6 (countdown timer and wall clocks) ✅ closed
Approved plan: one authoritative timer, a start trigger at the spawn exit, 7-segment wall clocks at the `K` spots, pause through `Time.timeScale`.

Created or modified so far:
- `Scripts/Core/GameRules.cs`: `countdownSeconds` (1200).
- `Scripts/Timer/CountdownTimer.cs`: `[DefaultExecutionOrder(-100)]`; holds the full length until `StartCountdown()` (first call only); `RemainingSeconds`, `RemainingWholeSeconds` (rounded up), `HasStarted`, `HasExpired`, `IsRunning`; events `Started`, `SecondTicked(int)`, `Expired`; logs start and expiry; stops at 0.
- `Scripts/Timer/CountdownStartTrigger.cs`: `BoxCollider` trigger; on the first `Player`-tagged entry calls `StartCountdown()` and disables its collider.
- `Scripts/Timer/WallClockDisplay.cs`: 4 digits × 7 segments plus colon dots, switched by swapping lit/unlit materials; full time before the start, blinking colon while running, 00:00 after expiry.
- `Scripts/Editor/CountdownSetupMenu.cs`: **BreakOut08 → Phase 6 → Set Up Countdown** creates `Config/GameRules.asset` (kept), rebuilds `Prefabs/Props/WallClock.prefab` (0.9 × 0.36 m housing at 2.5 m height; materials `Materials/Props/Clock_Housing`, `Clock_SegmentLit` (emissive red), `Clock_SegmentUnlit`, kept), tags `Player.prefab` as `Player`, and adds `Level/Systems/CountdownTimer` if the scene has none.
- `Scripts/Editor/BuildingBuilder.cs`: places wall clocks under `Floor_<ID>/Clocks` (see play-test 1 below for the final rule), and a `CountdownStartTrigger` (door width + 0.4 m wide, door height tall, 1 m deep, starting 0.3 m outside the exit) at each `E` exit under `Markers`. Both are connected to the scene's `CountdownTimer`; the log reports the counts and warns if the timer or prefab is missing.
- `Scripts/Editor/PlayerSetupMenu.cs`: new player prefabs get the `Player` tag.

Play-test 1 (developer, 11 Oct 2026): the clocks appeared but **showed the wrong time** and the developer **did not like them**.
- Cause of the wrong time: the clock face was built to be read from behind (the viewer looks along local −Z, so local +X is their left). Digits appeared in reverse order and mirrored (20:00 read like "00:0S"). Fixed in `CountdownSetupMenu.FaceBox` by mirroring x.
- Look: the clock is bigger (1.2 × 0.46 m housing at 2.6 m, 0.17 × 0.3 m digits). The lit red was HDR 4.0, which ACES tonemapping shifts towards orange; now (1.8, 0.02, 0.01) with base (0.25, 0, 0). Unlit segments darker (0.025, 0.006, 0.006). Both `.mat` files were edited directly, as the tool keeps existing materials.
- **Design change by the developer:** a clock in every room instead of the `K` spots (decision 38). `BuildingBuilder.PlaceRoomClocks` finds rooms (cells joined by open edges, not stair blocks), skips rooms with no doorway (`D`/`E`/`G`) or no solid wall, and mounts one clock on the solid wall whose middle is furthest from the nearest doorway. `K` cells now only add an optional extra clock on their first solid wall; hanging clocks were removed. The `K` spots were removed from the four layouts (lamps, walls and routes unchanged). Expected clocks (independent count from the layout files): B2 20, B1 15, G1 16, G2 12 = **63**.

Play-test 2 (developer, 11 Oct 2026): clocks read correctly and work; requested **fewer clocks** ("it's a prison") and a **more visible red**.
- Clocks: the developer chose hand-picked spots (decision 38). The per-room placement was removed again; `BuildingBuilder.PlaceClock` mounts a clock at each `K` on the cell's solid wall that faces most towards the middle of its room. 20 `K` spots added to the layouts: B2 5 (spawn room by the exit, south corridor end, main hall, old-stair room, real stairwell), B1 5 (decontamination, ward corridor end, isolation ward, both ends of the south corridor), G1 6 (records, south corridor end, entrance hall, north corridor west end, stair hall, dead-end stair room), G2 4 (guard gallery, cell hall corridor end, south corridor end, stair lobby). A simulation on the layout files confirmed each lands on a solid wall facing into its room.
- Red: `Clock_SegmentLit` emission (1.8, 0.02, 0.01) → **(8, 0.04, 0.02)**, base (0.25, 0, 0) → (0.4, 0, 0); green and blue stay near zero so ACES keeps it red.

Play-test 3 (developer, 11 Oct 2026): 20 clocks, all tests good; **red still too weak**. **Root cause (bug since Phase 5):** emission never worked on the generated glowing materials. A new `Material` has `globalIlluminationFlags = EmissiveIsBlack` (`m_LightmapFlags: 4`), and URP's Lit material validation then strips the `_EMISSION` keyword; both `Clock_SegmentLit.mat` and `Lamp_Emissive.mat` had `m_ValidKeywords: []`, so only the dark base colour showed (the lamp panels never glowed either; their lights were unaffected). **Fix:** `BlockoutGeometry.GetOrCreateEmissiveMaterial` sets `MaterialGlobalIlluminationFlags.RealtimeEmissive`; both `.mat` files edited to `m_LightmapFlags: 1` and `m_ValidKeywords: [_EMISSION]`. Clock emission set to (5, 0.025, 0.012), since 8 would be far too bright once the glow actually works.

Play-test 4 (developer, 11 Oct 2026): red glow and everything else approved; developer asked to commit.

Evidence (Editor.log): `Placed 20 wall clock(s) and 1 countdown start trigger(s); connected to CountdownTimer`; several `Countdown started`; no compile errors; `GameRules.countdownSeconds` back at 1200; Time Scale back at 1.

**Open items found while preparing the commit:**
1. **Expiry test not evidenced.** Neither Editor.log nor Editor-prev.log contains `[CountdownTimer] Countdown expired.`, so test 6 (15 s countdown reaching 00:00) has no log record. To confirm before Phase 7.
2. **Input System error flood.** Editor.log reached about 400 MB: about 22,000 repetitions of `Map index out of range in ProcessControlStateChange` / `Control index out of range` / `Binding index out of range` and about 20,000 of `NullReferenceException thrown from state change monitor 'InputActionState' on 'Delta:/Mouse/delta'`, all inside the Input System package (`InputActionState.cs`), on mouse movement during Play Mode. They began this editor session and every Play Mode entry logs `Entering Playmode with Reload Domain disabled` / `Reload Scene disabled`: the URP template enabled **Enter Play Mode Options** with no domain or scene reload (`EditorSettings.asset`: `m_EnterPlayModeOptionsEnabled: 1`, `m_EnterPlayModeOptions: 3`) since Phase 0. Likely cause: stale Input System action state surviving between Play sessions without a domain reload. Proposed fix (needs the developer's approval): turn Enter Play Mode Options off (reload domain and scene on Play), at the cost of a few seconds when entering Play Mode.

**Both resolved (12 Oct 2026):**
- The developer set **Edit → Project Settings → Editor → When entering Play Mode = Reload Domain and Scene** and restarted Unity. `EditorSettings.asset`: `m_EnterPlayModeOptions: 3` → `0` (`m_EnterPlayModeOptionsEnabled` stays 1; options 0 means nothing is skipped). The new Editor.log has **0** Input System errors and no "Reload Domain disabled" lines. Keep this setting.
- Expiry test run: Editor.log contains `[CountdownTimer] Countdown expired.`; `countdownSeconds` back at 1200.

### 7.9 Phase 7 (Game Over, debug tools, Windows build) ✅ closed (Windows build test postponed)
Approved plan: polished Game Over with Restart/Quit, game state machine, F1 free camera, debug countdown, Windows (Mono) build menus, then the `evaluation-1` snapshot.

**Finding (12 Oct 2026): post-processing was never active in Play.** The player camera had no `UniversalAdditionalCameraData` in `Player.prefab`, so URP added one at runtime with its default `renderPostProcessing = false`. The Phase 5 night profile (ACES, bloom, vignette, exposure, colour) only ever showed in the Scene view, and the Phase 5/6 look approvals were made without it. Phase 7 switches it on (the Game Over effect needs it), so **the look in Play changes and must be re-checked**.

Created or modified so far:
- `Scripts/Core/GameRules.cs`: `useDebugCountdown`, `debugCountdownSeconds` (30), `DebugCountdownActive`, `EffectiveCountdownSeconds`. `Scripts/Timer/CountdownTimer.cs`: uses `EffectiveCountdownSeconds` and warns when the debug countdown is on.
- `Scripts/Core/GameStateController.cs`: `GameState` Playing / Paused / Failed; `StateChanged` event; on `CountdownTimer.Expired` disables the listed player components and sets `Time.timeScale = 0`; `SetPaused`, `Restart` (reload the active scene, timeScale 1), `Quit` (stops Play Mode in the Editor); `Awake` resets `Time.timeScale = 1`.
- `Scripts/UI/GameOverScreen.cs`: unscaled-time sequence (flash fade 1.4 s, shake 0.9 s / 0.12 m on the player camera, volume and tint fade 2.5 s, content from 1.6 s over 1.2 s), then buttons interactable with Restart selected.
- `Scripts/Core/DebugFreeCamera.cs`: F1 toggle; separate camera copied from the player camera (including its post-processing setting); disables the player controller while flying; removes itself in release builds.
- `Scripts/Player/PlayerInputReader.cs`: `JumpHeld`, `CrouchHeld`, `FreeCameraTogglePressed`. Input actions: new Player action **ToggleFreeCamera** (`<Keyboard>/f1`).
- `Scripts/Editor/GameOverSetupMenu.cs`: **BreakOut08 → Phase 7 → Set Up Game Over and Debug** (needs TMP Essential Resources): player prefab camera post-processing on and `DebugFreeCamera` added; `Level/Systems/GameStateController` (timer; disables DebugFreeCamera, FirstPersonController, CursorLock, PlayerInputReader on failure); `Level/Systems/GameOverVolume` (global, priority 10, weight 0, `Config/Rendering/GameOverVolumeProfile.asset`: saturation −85, colour filter (1, 0.45, 0.4), post-exposure −0.4, dark red vignette 0.5, chromatic aberration 0.35; kept once created); `Level/UI/EventSystem` (InputSystemUIInputModule with its default actions); `Level/UI/GameOverCanvas` (rebuilt every run).
- `Scripts/Editor/WindowsBuildMenu.cs`: Build Windows (Development / Release).
- `Scripts/Editor/PlayerSetupMenu.cs`: new players get camera post-processing and `DebugFreeCamera`. `IslandBuilder.AddOverride` is now `internal`.
- Assemblies: Runtime references `UnityEngine.UI`, `Unity.RenderPipelines.Core.Runtime`, `Unity.RenderPipelines.Universal.Runtime`; Editor also references `UnityEngine.UI`, `Unity.TextMeshPro`, `Unity.InputSystem`.

Tests (developer, 12 Oct 2026): TMP Essential Resources imported (`Assets/TextMesh Pro`); setup menu run; Game Over sequence, Restart and Quit work; F1 free camera works. Editor.log: no compile errors; two `[GameState] Failed` after `Countdown expired`; F1 in and out twice; no Input System errors. `GameRules.countdownSeconds` had been left at **15** after testing (the old method instead of Use Debug Countdown) and was reset to **1200**.

Look with post-processing on: **darker than before**; developer asked for a little brighter. `NightVolumeProfile`: post-exposure 0.8 → **1.2**, vignette 0.32 → **0.25** (asset and `IslandBuilder` defaults).

**Windows build check postponed by the developer** (12 Oct 2026): the first evaluation is shown in the Unity Editor on Fedora (§3 item 17), so the Phase 7 Windows build test is moved to after the evaluation. The build menus exist but have not been run.

Brightness at post-exposure 1.2 / vignette 0.25 approved by the developer. **Later (12–13 Oct 2026) the developer retuned it in Unity to post-exposure 2.0 and saturation +40** (more colourful) and confirmed it is intended; `IslandBuilder` defaults updated to match. `evaluation-1` keeps 1.2 / −18. Final checks (Editor.log): no compile errors; `GameRules`: `countdownSeconds` 1200, `useDebugCountdown` off. The imported `Assets/TextMesh Pro` (4 MB) is text YAML except the `.ttf` font, which `.gitattributes` already sends to LFS.

### 7.10 First evaluation snapshot ✅
- The Phase 7 commit is tagged **`evaluation-1`** (annotated). It contains everything required by §5.2 except the postponed Windows build test.
- Evaluation folder: **`~/UnityProjects/Breakout08-eval`**, a `git worktree` checked out at `evaluation-1` (detached HEAD). Open it in Unity Hub (**Add → project from disk**) with editor 6000.6.4f1 for the demo; the first open imports the whole project into its own `Library/`, which takes a while. **Do not develop or commit there.** The main project at `~/UnityProjects/Breakout08` continues on `main`.
- To refresh or remove it later: `git worktree list`, `git worktree remove ~/UnityProjects/Breakout08-eval`.
- **`evaluation-1.1` (14 Oct 2026, developer request; option chosen: "new look, 4 floors"):** the evaluation folder is now on branch **`evaluation-1.1`**, made from `main` `7457bf0` (Phase 11b) with one change: `BuildingConfig.asset` lists only B2, B1, G1, G2 and no annexes; the building was rebuilt there (two builds, signature `CBF7CF56`, 6777 pieces; only the expected warnings: G2's two stairs end at the ceiling, no helipad). Commit `62562fe`, annotated tag **`evaluation-1.1`**, both pushed to `origin`. Brightness is main's 2.0 (developer's choice); the eval folder's earlier tweak (post-exposure 2.45) and Unity's automatic light-data additions are kept in `git stash` ("eval folder edits before evaluation-1.1"). The branch and the tag share a name, so push them with full refs (`refs/heads/…`, `refs/tags/…`). For a later refresh: in the eval folder, merge `main` into `evaluation-1.1` (keep the 4-floor `BuildingConfig.asset`), rebuild in Unity, commit, tag `evaluation-1.2`. **`BreakOut-E1`** (developer's choice: one clean commit): its `main` and tag `evaluation-1.1` are a single squashed commit `e3aa3e1` on top of `evaluation-1` with exactly the same files as `62562fe`, so that repo holds only evaluation versions and none of the full-game history (made with `git commit-tree`, pushed with `git push evaluation <sha>:refs/heads/main <sha>:refs/tags/evaluation-1.1`).

### 7.11 GitHub and history rewrite ✅
- On developer request (public showcase repo plus private evaluation repo), with approval for the rewrite before anything was pushed:
  - Repository `user.email` set to the GitHub noreply address; all 17 existing commits rewritten with `git filter-branch --env-filter` (author and committer email only). Verified: every commit's tree hash is unchanged, so the files are identical; all commits now show the noreply address. The Phase 7 commit `3fba79e` became `bac4953`.
  - `evaluation-1` re-created as an annotated tag on `bac4953`; the evaluation worktree moved to it (identical files, no changes).
- `README.md` added: showcase description, features, how it is built, tech, controls, how to open, development note (built with Claude Code as a coding assistant), licence (© 2026 Divyam, all rights reserved; third-party content keeps its own licence).
- Repositories created with `gh`, both **private**: `DivyamM8/BreakOut-08` (`main` and tags, remote `origin`) and `DivyamM8/BreakOut-E1` (only `evaluation-1` as its `main`, plus the tag, remote `evaluation`).
- **After the evaluation:** make `BreakOut-08` public (GitHub → Settings → Danger Zone → Change visibility, or `gh repo edit DivyamM8/BreakOut-08 --visibility public --accept-visibility-change-consequences`). Adding screenshots to the README is recommended.

### 7.12 Phase 8 (floors G3 and G4 with the yard) ✅ closed
Approved plan (13 Oct 2026): G3 Medical & Quarantine; G4 inside the building in two parts joined only by the outdoor yard on the plateau; a dead-end stair added to G2; new yard kit pieces and layout characters.

Stairs (grid corner of each 2 × 2 block; entry side in brackets):

| Floor | Arrives from below | Real way up | Dead-end stair up | Sealed pocket |
|---|---|---|---|---|
| G2 (changed) | (13, 18) [S] | (26, 0) [W] | **(0, 18) [S], new** | (0, 9), supplies |
| G3 | (26, 0) [W] | (6, 16) [S] | (20, 9) [W] | (0, 18), empty |
| G4 | (6, 16) [S], west part | (16, 1) [E], east part; ends at the ceiling until G5 | (2, 2) [N], west part; ends at the ceiling until G5 | (20, 9), east part |

Created or modified so far:
- `FloorLayout.cs`: `outdoor`, `cellOffset`. `BuildingConfig.cs`: `Annex` (layout + floor index) list `annexes`; yard settings (wall height 4.5 m, thickness 0.4 m, gateway 2.4 × 3.2 m, watchtower roof 3 m above the lookout) and floodlight settings (colour, intensity 20, range 25 m, angle 110°, pole 6 m).
- `FloorLayoutParser.cs`: cells `T`, `C`; edge `R`.
- `ArchitectureKitBuilder.cs`: 7 new pieces (19 in total): `Wall_Yard` and `Wall_Yard_Door` (with barbed wire), `Wall_Yard_Corner`, `Wall_Railing` (railing with the 2 m invisible blocker), `Watchtower` (a `Stair_Core_Bottom` flight up to a `Stair_Core_Top` lookout one floor height up, invisible blockers round the lookout, roof on four posts; the layout's yard walls around the 2 × 2 block enclose the base and form a 0.5 m parapet), `Floodlight` (pole, emissive head, downward spot light without shadows), `Cover_Block` (2.4 × 1.0 × 1.2 m).
- `BuildingBuilder.cs`: reads and validates extra areas; one `BuildFloor` builds floors and extra areas (floor index → height, `cellOffset` → position; outdoor: yard wall pieces, floodlights for `L`, no roof); watchtowers placed like stair cores; cover blocks; railings without corner posts; clocks on yard walls use the yard wall thickness.
- Layouts (generated with a new throwaway script that also simulates walking them; the earlier script was lost when the scratch folder was cleared, so G2 was edited by hand):
  - `G2_CellBlockEast.txt`: dead-end stair at (0, 18) in the recreation room (two exterior windows there became walls).
  - `G3_MedicalQuarantine.txt` (+ `G3.asset`): 68 lamps, 5 clocks; main route ≈ 114 m; pocket sealed.
  - `G4_YardLevel.txt` (+ `G4.asset`): two parts with no inside connection (west 260 cells, east 236); arrival → west yard exit ≈ 21 m; east yard entrance → real stair ≈ 90 m; 51 lamps, 5 clocks; pocket sealed.
  - `G4_Yard.txt` (+ `G4_Yard.asset`, outdoor, `cellOffset` (0, 20)): rows 0–1 are the 6 m gap with two railed bridges (x 3–4 and 23–24), rows 2–19 the walled yard (84 × 54 m) with 3 watchtowers, 12 floodlights, 12 cover blocks, 2 clocks; everything reachable; ≈ 72 m between the bridges. It fits on the existing plateau (x −10…94 m, z 66…126 m), so the island does not need rebuilding.
  - `BuildingConfig.asset`: floors B2, B1, G1, G2, **G3, G4**; annex **G4_Yard** at floor index 5.
- Whole G4 route ≈ 195 m (inside west, bridge, yard, bridge, inside east).

Play-test 1 (developer, 13 Oct 2026): "very good"; FPS around and above 100 (Game view Stats). **Bug:** while walking, lights seemed to switch on, and light appeared to come from the floor (sometimes floor and ceiling). Causes, both confirmed in the installed URP source:
1. **Light leaking between floors.** Lamps have no shadows (decision 36) and an 8 m range; a lamp hangs 0.7 m under the slab, so it lit the lower part of the walls on the floor above, and lamps below lit the upper walls of the floor above.
2. **Light limit.** `k_MaxVisibleLightCountDesktop = 256` (`com.unity.render-pipelines.universal-config`, `ShaderConfig.cs`); with G3 and G4 the building has about 349 lights (lamps + 12 floodlights). Lights are culled by the camera's view, not by walls, so views through the building exceed 256 and URP drops different distant lights as the camera moves.

**Fix (decision 47):** `BuildingBuilder.AssignLighting` sets renderer rendering-layer masks and each light's `UniversalAdditionalLightData.renderingLayers` per floor, and adds a `FloorLights` component (level index + its lights) to every `Floor_<ID>`; `BuildingBuilder` also ensures `Level/Systems/LightZoneController` (new `Scripts/Environment/LightZoneController.cs`, `FloorLights.cs`), which keeps floors within ±1 of `Camera.main`'s floor lit (checked every 0.2 s of real time). `DebugFreeCamera` now tags its camera `MainCamera` so the zones follow it.

Play-test 2 after the fix (developer, 13 Oct 2026): "all seem good" (no popping, no light from floors or ceilings, stairwells and yard fine).

Evidence (Editor.log): 0 compile errors, no Input System errors; three builds all logged `Built 6 floor(s) and 1 extra area(s), 8737 pieces and markers`, signature `3C4D9F91`; `Placed 32 wall clock(s)` (B2 5, B1 5, G1 6, G2 4, G3 5, G4 5, yard 2); only the two expected warnings (G4's stairs end at the ceiling); `Added Level/Systems/LightZoneController`. `GameRules` at 1200, debug countdown off.

**Watch:** `Main.unity` is 25.7 MB of text (one scene holds the whole generated building). GitHub warns above 50 MB and rejects files above 100 MB. After G5/G6, check the size; if it approaches 50 MB, consider moving the generated `Building` into its own scene or prefab.

### 7.13 Phase 9 (floors G5 and G6, the escape) ✅ closed
Approved plan (13 Oct 2026): G5 Administration Block; G6 rooftop as an outdoor floor with stair houses, parapets and the helipad; the escape sequence and screen; placeholder helicopter.

Stairs (grid corner; entry side in brackets):

| Floor | Arrives from below | Real way up | Dead-end stair up | Sealed pocket |
|---|---|---|---|---|
| G5 | (16, 1) [E] | (0, 16) [E], warden's office | (26, 16) [W], east office | (2, 2), empty |
| G6 | (0, 16) [E], arrival stair house | — (helipad at (22, 4)) | — | (26, 16), sealed stair house |

Created or modified so far:
- Runtime: `CountdownTimer.Stop()` and `HasStopped`; `GameStateController`: `Escaped` state, `Escape()` (stops the timer, disables the player components, keeps time running); new `ExtractionZone`, `Helicopter` (static `Current`, `Seat`, rotor speed), `Spinner`, `Fireball` (swell/collapse sphere + fading point light), `UI/EscapeSequence` (board 1.5 s, flight 6 s climbing 18 m and travelling 45 m away from the building while the camera looks back, explosion at 4.5 s with 9 fireballs over 1.8 s plus flash and shake, screen at 8 s with "with MM:SS left on the clock").
- `BuildingConfig.cs`: parapet height 1.1 m / thickness 0.3 m, helipad size 9 m. `FloorLayoutParser.cs`: `H`, `X`, `A`. `ArchitectureKitBuilder.cs`: `Wall_Parapet` (with blocker), `Wall_Parapet_Corner`, `Helipad` (pad, glowing H marking, 12 edge lights); 22 pieces.
- `BuildingBuilder.cs`: `SceneLinks` (was `CountdownLinks`) also carries the `GameStateController` and the helicopter prefab; outdoor floors in the main list roof their stair blocks and covered rooms (`CoveredCells`, `BuildCoveredRoofs`); parapet edges and low parapet corners (no tall corner where only parapets meet); `BuildExtraction` places the helipad, the helicopter (nose away from the building centre) and the `ExtractionZone` trigger (7.2 × 3 × 7.2 m) at `X`; `ValidateHelipad`; lighting: annex → "Light Layer 4", outdoor main-list floor → "Light Layer 5", main-list floors keep the slab/stair rules.
- `Scripts/Editor/EscapeSetupMenu.cs`: **BreakOut08 → Phase 9 → Set Up Escape** builds `Prefabs/Props/Helicopter.prefab` and `Fireball.prefab` (materials `Helicopter_Body`, `_Metal`, `_Glass`, `_Light`, `Fireball` in `Materials/Props`) and `Level/UI/EscapeCanvas` (EscapeSequence wired to the game state, timer and fireball; building bounds from the floor grid and floor count). `GameOverSetupMenu` UI helpers are now `internal` and `MenuButton` takes a colour.
- Layouts (new throwaway generator for G5/G6 with walk checks): `G5_Administration.txt` (+ `G5.asset`): 61 lamps, 5 clocks; route to the real stair ≈ 144 m, dead-end stair ≈ 81 m from the arrival (passage to the north corridor moved east so the dead end comes first); pocket sealed. `G6_Rooftop.txt` (+ `G6.asset`, outdoor): arrival house → helipad ≈ 96 m; 76 parapet edges; 8 floodlights + 2 house lamps; 8 vents; 2 clocks; sealed house has no exit. `BuildingConfig.asset` floors: B2 … G6 (8).

Compile fix (13 Oct 2026): the first compile failed with `CS0246: TMPro / TMP_Text not found` in `UI/EscapeSequence.cs` (the Phase 9 menu therefore did not appear). The runtime assembly lacked the TextMeshPro reference; `BreakOut08.Runtime.asmdef` now also references `Unity.TextMeshPro`.

Play-test 1 (developer, 13 Oct 2026): everything works ("its good"). Editor.log after the compile fix: kit 22 pieces; Set Up Escape built the helicopter and fireball; `Built 8 floor(s) and 1 extra area(s), 10259 pieces and markers`, signature `8F7B73A6` (one build only so far); no stair warnings; an escape was logged (`Countdown stopped with 781 s left`, `[GameState] Escaped`). `Main.unity` 30.2 MB.

**Developer request:** enhance the bombing at the end with fire and smoke covering the building (stylised, not realistic). Added:
- `Scripts/Core/Flicker.cs`: fire-like light flicker (Perlin noise).
- `EscapeSequence`: after the explosion starts, `Burn()` spawns 14 burn points over 2.5 s (even ones on the roof, odd ones on an outer wall in the upper 55 % of the building), each a `Fire` and a `Smoke` prefab; the screen appears at 10 s (was 8 s).
- `EscapeSetupMenu`: generated soft round particle texture `Art/VFX/SoftParticle.png`; URP `Particles/Unlit` materials `Materials/Props/Fire` (additive, HDR orange) and `Smoke` (alpha, dark); `Prefabs/Props/Fire.prefab` (looping world-space particles, cone upwards, 30/s, 0.8–1.4 s, flickering orange point light) and `Smoke.prefab` (7/s, 7–10 s life, 5–10 m particles growing ×2.5, slow rotation); the escape screen's dark overlay is lighter (alpha 0.5, was 0.78) so the burning prison shows behind the text.

Play-test 2 (developer, 13 Oct 2026): fire and smoke "very good". Two requests:
1. **The ocean looked static.** Cause: it was one 4 km Unity plane of 10 × 10 quads (400 m each), so it could not form waves; the shader only faked small ripples in the lighting. Fix: new `Scripts/Environment/OceanSurface.cs` (`[ExecuteAlways]`, generates a grid mesh at runtime and in the Editor, never saved: 5 m spacing over the middle 1400 m, spacing growing ×1.12 per row to the 4 km edge, UInt32 indices); `Ocean.shader` rewritten with four Gerstner rolling waves moving the vertices (height 0.7 m, main wavelength 38 m, steepness 0.55; fading out between 400 and 650 m from the island so they stay on the dense part), wave normals plus the old ripples, a lighter crest colour, moon glints, fresnel and per-pixel fog. `IslandBuilder.BuildOcean` now creates the `OceanSurface` (not static) and a new **BreakOut08 → Phase 5 → Rebuild Ocean** replaces only the ocean.
2. **The take-off view looked like a camera glitch.** Cause: the camera sat at the pilot's seat inside the helicopter and looked backwards through the cabin, tail and rotor. Fix: `EscapeSequence` uses a chase camera beside the helicopter (8 m to the side, 3 m up, 6 m beyond it away from the prison) that looks back past it at the prison (75 % towards the prison's centre). The unused `Helicopter.seat` was removed.

Debug helper added on request (13 Oct 2026): **F2 while flying** the F1 camera puts the player on the floor below it (`DebugFreeCamera.PlacePlayerBelowCamera`, new Player action `PlacePlayerHere`). The earlier instruction to fly to the roof with F1 and press F1 again was wrong: F1 returns to where the player was left.

Play-test 3 (developer, 13 Oct 2026): ocean waves and the chase camera approved ("better than before"); everything else approved earlier.

Evidence (Editor.log): last compiles succeeded; three escapes logged (`Countdown stopped with 781 / 676 / 1182 s left`, each followed by `[GameState] Escaped`), one after an F2 placement; `Rebuilt the ocean`; Set Up Escape run three times. `GameRules`: 1200, debug countdown off. `Main.unity` 30.2 MB.

**Not evidenced this phase (to check next time):** a second Build Building for the rebuild-is-identical check (only one 8-floor build logged, signature `8F7B73A6`); the Game Over test (test 6) since the Escaped state was added.

### 7.14 Phase 10 (interaction, doors, gate fix) ✅ closed
Approved plan (13 Oct 2026, decisions 51–52).

Created or modified so far:
- `Scripts/Core/Interactable.cs`: abstract base (`Prompt`, `CanInteract`, `Interact(user)`); found through the collider the player looks at (`GetComponentInParent`).
- `Scripts/Environment/Door.cs` (`Interactable`): the component sits on the hinge object inside `Wall_Door`; closed at start (option `startOpen`); `Open(awayFrom)` swings 95° to the wall side away from the user (in 0.4 s), `Close()`; prompt "Open door" / "Close door"; public for enemies later.
- `Scripts/Player/PlayerInteractor.cs`: raycast from the player camera (reach 2.5 m, triggers ignored); `Focus`; E uses it. `PlayerInputReader.InteractPressed` (existing Interact action, E).
- `Scripts/UI/InteractionPrompt.cs`: shows "**E**   Open door" etc. while something is in focus.
- `ArchitectureKitBuilder.BuildWallDoor`: hinged leaf "Door" (1.14 × ~2.15 × 0.05 m, `Door_Panel` material, handle on both sides, BoxCollider), **non-static** (static batching would freeze it); `Door` component on the hinge. Every indoor `D` and the spawn exit `E` therefore get a door; yard gateways do not.
- `BuildingBuilder.BuildWalls`: `G` gates are rotated so their leaf (which swings to local +Z) points away from the stair block into the room, on every floor (fix for decision 52).
- `Scripts/Editor/InteractionSetupMenu.cs`: **BreakOut08 → Phase 10 → Set Up Interaction** adds `PlayerInteractor` to `Player.prefab`, adds it to `GameStateController.disableOnFailure` (Game Over and escape), and builds `Level/UI/HudCanvas` with the prompt (rebuilt every run). `GameOverSetupMenu` and `PlayerSetupMenu` also include `PlayerInteractor` now.

Play-test (developer, 13 Oct 2026): "doors are working good". Evidence (Editor.log): compiles succeed; kit 22 pieces; **two builds with the same signature `B7CE7637`** (10259 pieces; the Phase 9 rebuild check is now done; the signature changed from `8F7B73A6` because the gates were re-oriented); Set Up Interaction run; countdown started after the spawn door. **Carried into Phase 11's tests:** stair-gate swing direction, Game Over and the escape with the interactor (not exercised since Phase 10).

**Developer feedback that starts Phase 11:** the building, doors and colours look like a hotel, not a prison (yellow walls, wooden-looking doors, doors swinging both ways). Decisions 53–56.

### 7.15 Phase 11 (prison look) ✅ closed
Approved plan (13 Oct 2026, decisions 53–56).

Created or modified:
- `Scripts/Editor/BoxMeshLibrary.cs` (new): unit-cube meshes with metre UVs, cached as sub-assets of `Art/Meshes/BoxMeshes.asset` (decision 57); optional "split" mesh whose +Z face is a second submesh. `BlockoutGeometry.Box` uses it and has an overload taking a +Z-face material.
- `Scripts/Editor/PrisonLookMenu.cs` (new): **BreakOut08 → Phase 11 → Apply Prison Look** generates tileable textures with normal maps in `Art/Textures/Prison/` (`Wall_Interior` 3 × 4 m with the dark band, trim line, chips and scuffs; `Wall_Exterior` weathered with streaks; `Floor_Concrete` with joints every 1.5 m; `Metal_Worn`; `Hazard_Stripes`), applies them and the colours to the architecture materials, sets the night look's saturation to **0** (exposure 2.0 kept), then rebuilds the kit and the building. Re-running it resets these materials; tune the colours in `BuildingConfig`.
- `BuildingConfig.cs`: Prison look section (wall paint, band, trim, band height 1 m, exterior and floor concrete, joint spacing, steel colour), cold lamp colour (0.86, 0.93, 1), security section (camera minimum room 4 cells, second camera from 24 cells, 6 beacons per floor, beacon colour/intensity 20/range 12).
- `ArchitectureKitBuilder.cs`: **29 pieces**. New: `Wall_Solid_Exterior`, `Wall_Door_Exterior`, `Wall_Corner_Exterior`, `Security_Camera` (corner mount, panning head, LED), `Emergency_Beacon` (decision 58), `Floor_Hazard`, `Floor_Line`. Changed: `Wall_Door` is a steel door (leaf with a barred vision window, kick plates, three hinges, lock plate, levers); `Ceiling_Lamp` is a caged fluorescent tube; windows get exterior concrete outside; yard walls, parapets, cover blocks and watchtowers use exterior concrete. New materials: `Concrete_Exterior`, `Paint_Yellow`, `Hazard_Stripes`, `Camera_Body`, `Camera_Lens`, `LED_Red`, `Beacon_Red`, `Beacon_Glass`.
- `Scripts/Environment/Door.cs`: always opens towards its wall's local +Z; while open, `Physics.IgnoreCollision` between the leaf and whoever opened it, restored when fully closed (decision 54). `Scripts/Environment/SecurityCamera.cs` (new): pan ±35° over 10 s and LED blink, scaled time, random phase.
- `BuildingBuilder.cs`: room map per layout; doors rotated to open into the larger room (out of stairwells into the room, outwards in exterior walls); exterior wall/door/corner variants where an edge or post touches the outside; automatic placement under each floor of `Cameras` (inner corners between two solid walls, furthest from the room's middle; second camera in the farthest corner for big rooms; high on yard walls outdoors), `Beacons` (beside every stair entrance, then the two largest rooms; never in clock cells), `Markings` (hazard stripes at stair gates, the spawn exit and outdoor gateways; yellow lines along corridor walls), `Signs` (TextMeshPro "B1 / CONTAMINATION WARD" above every stair arrival, inside and outside, real and dead-end alike, and inside the spawn exit). The log reports the counts.
- `IslandBuilder.cs`: default saturation 0. `NightVolumeProfile.asset`: saturation 0.

Play-tests (developer, 13–14 Oct 2026): the new look approved ("the whole look changes and it become so good"); doors open one way out of the room and do not snag; stair gates correct; cameras pan and blink. Beacons needed a brighter red and a visible circular rotation → decision 58, then approved ("everything is good now"). The developer reported the rest of the game as good; Game Over and the escape were not separately logged this phase.

Evidence (Editor.log): 0 compile errors; kit 29 pieces; two builds with the same signature **`0726F801`** (11408 pieces and markers); 39 clocks, 178 security cameras, 40 beacons, 902 floor markings, 29 signs. Some red Console entries were reported once but none appear in Editor.log; not reproduced.

**Scene size:** `Main.unity` is now **36.4 MB** (was 30.2). Measured: each placed prefab costs about 3 KB of overrides, plus about 0.2 KB per renderer for its rendering-layer mask (27,420 such overrides). Phase 11b plans to merge floor markings and grilles into per-floor meshes and merge small kit parts per material to keep it under GitHub's 50 MB warning.

### 7.16 Phase 11b (security equipment, deterrent texts) ✅ closed
Approved plan (14 Oct 2026, decision 59).

Created or modified:
- `Scripts/Editor/MeshMerger.cs` (new): merging for kit pieces and floor markings (decision 60). `Scripts/Environment/Blinker.cs` (new): toggles renderers in a repeating pattern (motion detector LED, strobe flash).
- `ArchitectureKitBuilder.cs`: **39 pieces**. New: `Security_Dome` (ceiling PTZ dome, pans ±90°), `Motion_Detector`, `Warning_Strobe`, `Siren`, `Alarm_Button`, `Fire_Alarm_Panel`, `Intercom`, `Exit_Sign` (green, letters built from bars), `Searchlight` (pedestal, sweeping head, spot light 60 / 55 m / 16°), `Vehicle_Barrier` (raised striped boom). Changed: `Wall_Window` has a full steel grille with a frame; yard walls, yard gateways and roof parapets carry razor wire coils; every `Watchtower` has a sweeping searchlight; the stair gate leaf is non-static (it will swing in the keys phase). New materials `Paint_Red`, `Exit_Green`, `Exit_White`. Every piece is merged after building.
- `BuildingConfig.cs`: `windowGrilleSpacing` (0.15 m, replaces `windowBarCount`); security equipment settings (camera per 15 cells up to 4, dome per 25 cells up to 4, motion detectors from 6 cells, 6 strobes and 2 sirens per floor, searchlight colour/intensity/range); warning sign settings (8 per floor, 12 texts, gate/corridor floor texts, outdoor text, 4 outdoor signs).
- `BuildingBuilder.cs`: cameras in every room, spread over the corners furthest apart, plus one inside every stairwell; motion detectors in a free corner; domes in large rooms away from lamps; beacons and other wall fittings share a per-floor set of used wall slots (clock cells excluded); EXIT sign above and alarm button beside every stair gate; fire alarm panels and intercoms beside the doors into the two largest rooms; strobes spread along corridor walls (≥ 9 m apart); sirens in the largest rooms; vehicle barriers at yard gateways; searchlights on the roof's outer parapet corners (searchlights also light the Default layer so their beams reach outside); floor markings merged per floor; `BuildWarnings` (decision 61). `BuildWalls` returns the placed doors.

Play-tests (developer, 14 Oct 2026): equipment "all is good"; asked for deterrent texts and markings, then for red/yellow instead of black text and a clearer corridor text; then "all good". One compile error along the way (a duplicate local variable name in `BuildWarnings`), fixed.

Evidence (Editor.log): kit 39 pieces; two builds with the same signature **`C0779479`** (12137 pieces and markers); 396 corner cameras, 85 domes, 67 motion detectors, 40 beacons, 141 other fittings, 902 floor markings, 247 signs and plates. `Main.unity` **35.6 MB** (36.4 MB before Phase 11b despite about 1,000 more objects; the merge brought it to 33.9 MB before the signs).

### 7.17 Phase 12 (furnishing) ✅ closed
Approved plan (14 Oct 2026, decisions 49–50, 59).

Created or modified:
- `Scripts/Editor/PropKitBuilder.cs` (new): **BreakOut08 → Phase 12 → Build Props Kit** (also run automatically by Build Building when a prop is missing) builds **45 props** from boxes into `Prefabs/Props/Furniture` (merged per material like the kit; invisible blockers for their footprint), with materials in `Materials/Props/Furniture` (created only when missing; painted metals use the generated worn-metal texture). Wall props: bunk bed, toilet and sink, desk with chair and computer, filing cabinet, bookshelf, notice board, locker row, weapon locker, ammunition cabinet, tactical rack, riot shield rack, CCTV monitor wall, control panel, surveillance rack, medical bed with IV stand, medicine cabinet, lab counter, biohazard drums, shelving unit, crates, barrels, electrical cabinet, serving counter, kitchen counter, fridge, shower stall, washing machines, bench, guard desk, vending machine. Centre props: mess table, table with chairs, meeting table, warden's desk, lab table, gurney, crate stack, generator, laundry cart, prep table, free bench, metal detector gate (walk-through), police barricade, scattered papers, overturned chair.
- `Scripts/Editor/BuildingBuilder.Furnishing.cs` (new; `BuildingBuilder` is now `partial`): room types and rules (decision 62): hall, corridor, office, warden, security, armoury, checkpoint (metal detector on the path), guardroom, medical, lab, storage, mess, kitchen, showers, laundry, utility, meeting, lounge, empty, cell (bunk on a side wall, toilet/sink on the back wall); story clutter (papers, overturned chairs); up to `barricadesPerFloor` police barricades per floor.
- `FloorLayoutParser.cs`: `@room` directives (`FloorGrid.RoomTypes`); `BuildingBuilder` validates the cell and the type. Layouts B2–G5: 94 `@room` lines with the room names from each file's header.
- `BuildingConfig.cs`: `furnishingDensity` (1), `barricadesPerFloor` (3); beacon range 9 m.
- `Scripts/Environment/BeaconLights.cs` (new) and `Emergency_Beacon` change (decision 63).

Play-test (developer, 14 Oct 2026): "everything is good enough"; the beacon light leak found and improved.

Evidence (Editor.log): 0 compile errors; props kit 45 prefabs; kit 39 pieces; three builds with the same signature **`D5C25F43`** (13151 pieces and markers), the last after the beacon change; **1014 props**. `Main.unity` **38.9 MB**.

### 7.18 Phase 13 (sound) ✅ closed
Approved plan (17 Oct 2026; sources: CC0 packs, decision 64).

Created or modified:
- `Assets/_Project/Audio/` (Git LFS): `Footsteps/Concrete|Grass|Metal|Landing`, `Doors/Open|Close`, `Explosions`, `Loops/Sea_Loop|Wind_Loop|Fire_Loop`, `Generated/*` (written by the setup menu), `CREDITS.md`.
- `Scripts/Audio/` (new, `BreakOut08.Audio`): `AudioConfig` (all clips, volume groups, per-sound levels and pitches, alarm waves; `LoopLevel`/`LoopClip`), `SoundSystem` (`Level/Systems/SoundSystem`: pool of 24 positional and 4 flat voices; `Play(SoundCue)`, `PlayAt`, `PlayFlat`; klaxon and the building alarm waves on `CountdownTimer.Started` (`AlarmsActive`, `AlarmsStarted`); nearest wall clock beeps in the last `beepFromSeconds`; detonation and after-blast drone on Game Over; master volume via `AudioListener.volume`), `AmbienceMixer` (sea, wind, building hum, underground hum, drips, mixed by whether the listener is inside the building grid on an indoor floor, underground, or near the outer walls), `FootstepAudio` (stride-based steps, surface from a downward ray: terrain = grass, helipad = metal, else concrete; landing after ≥ 0.3 s in the air), `LoopingSound` (looping positional sound with its level followed live), `HelicopterSound` (decision 66).
- Hooks: `Door` plays open/close; `Helicopter.RotorSpeed`; `EscapeSequence` plays explosions and gives every third fire a roar; `PropKitBuilder` adds computer hums (CCTV monitor wall, control panel, surveillance rack) and generator sounds; wall sirens silent (decision 65).
- `Scripts/Editor/SoundSetupMenu.cs` (new): **BreakOut08 → Phase 13 → Set Up Sound** synthesises klaxon, alarm wail, clock chime, helicopter rotor, drips, building/underground/computer/generator hums and the after-blast drone; sets import settings (mono; loops compressed in memory, short sounds decompressed); creates `Config/AudioConfig.asset` and fills empty fields (generated clips always re-assigned); adds `FootstepAudio` to `Player.prefab` and the `SoundSystem` + `AmbienceMixer` to the scene; rebuilds kit, props and building. `Scripts/Editor/SoundMixerWindow.cs` (new): **BreakOut08 → Sound Mixer** (decision 66).

Play-tests (developer, 18 Oct 2026): helicopter and explosions good from the start; everything else first too harsh → softened (decision 64); one global alarm instead of the sirens (65); helicopter only on the roof and the original alarm pitch (66); pitch sliders added; then "everything's good now".

Evidence (Editor.log): 0 compile errors; three builds with the unchanged signature **`D5C25F43`**. `Main.unity` 38.9 MB.

### 7.19 Phase 14 (weapons) ✅ closed
Approved plan (18 Oct 2026); choices: CC0 gun models, look-and-press-E selection, CC0 recordings.

Created or modified:
- `Art/Models/Weapons/` (OBJ + MTL, `CREDITS.md`), `Audio/Weapons/` (19 sounds; `Audio/CREDITS.md` extended), `Art/VFX/Muzzle_Flash.png`, `Bullet_Hole.png`, `Materials/Weapons/`, `Materials/Props/Muzzle_Flash|Impact_Spark|Impact_Dust|Bullet_Hole`.
- `Scripts/Weapons/` (new, `BreakOut08.Weapons`): `WeaponData` (stats, view positions, aim rotation, sounds), `PlayerWeapons` (slots, ammo, fire modes, pellets, spread, recoil, reload incl. one-by-one, switching, aim zoom, `GivePrimary` swaps and returns the previous weapon), `WeaponViewPose` (hip/aim blend, sway, bob, kick, sprint pose, lowering, wall pull-back; view models on all rendering layers, no shadows), `WeaponEffects` (pooled muzzle flash + light, shells, sparks, dust, bullet holes), `WeaponRack` / `RackWeapon` (decision 67), `ShootingTarget`. `Scripts/Core/IDamageable.cs`. `Scripts/UI/WeaponHud.cs` (ammo, weapon name, spread crosshair, X while aiming).
- Changed: `PlayerInputReader` (Attack, Aim, Reload, SwitchWeapon), `FirstPersonController.AddRecoil`, `Door` (`IsLocked`, `LockWhenClear`), `CountdownStartTrigger` (locks the nearest door, outside = its forward), `AudioConfig.gunshotLevel` + Sound Mixer row, `SoundSystem.PlayFlat` group, `BuildingBuilder.PlaceWeaponRack` (on the wall shared by the `R` cells), `EscapeSetupMenu.GetOrCreateParticleMaterial` and `InteractionSetupMenu.BuildHud` now `internal`.
- `Scripts/Editor/WeaponSetupMenu.cs` (new): **BreakOut08 → Phase 14 → Set Up Weapons** (import, view prefabs `Prefabs/Weapons/*`, `Config/Weapons/*`, rack `Prefabs/Props/Weapon_Rack.prefab`, player prefab: `PlayerWeapons`, `WeaponHolder`, `WeaponEffects`, near clip 0.02 m; Game Over list; `Level/UI/WeaponHudCanvas`; rebuild) and **Build Weapons Sandbox** (`Scenes/Sandbox_Weapons.unity`: range with targets at 5–55 m, a steel plate, the rack, the player, HUD; not in Build Settings).

Play-tests (developer, 18–19 Oct 2026): guns, shooting and HUD work. Requested and done: guns at eye level, warm bulb, bigger crosshair and an X while aiming, a better aim view (decision 70), freely swappable weapons in the spawn room and the door locking behind (decision 67). Bugs found and fixed: the closing rack doors trapped the player; re-entering before the spawn door closed shut the player in (now closes only when the player is outside). The last door fix was confirmed during Phase 15.

Evidence (Editor.log): 0 compile errors; Set Up Weapons ran (models measured); two builds with the same signature **`58E042B2`** (13152 pieces); `[WeaponRack] Took the Assault Rifle`. `Main.unity` 38.9 MB.

### 7.20 Phase 15 (health, supplies, checkpoints, respawn) ✅ closed
Approved plan (19 Oct 2026; choices: look and press E, separate pistol and primary ammo, automatic by room type, fade out and back at the floor's entry). Decisions 71–73, 78.

Created or modified:
- Runtime: `Player/PlayerHealth.cs` (`IDamageable`; health, medkits, healing over time, heartbeat, F3; events `Damaged`, `Changed`, `Died`), `Player/RespawnController.cs` (`Level/Systems/RespawnController`; checkpoint, one respawn, overlay fade, Game Over on the second death), `Player/CheckpointTrigger.cs`, `Items/Pickup.cs` (`BreakOut08.Items`; medkit, pistol ammo, primary ammo), `UI/HealthHud.cs`. Changed: `GameRules` (max health, medkit heal/seconds/carry, respawns, low-health mark, debug damage), `PlayerInputReader` (`MedkitPressed`, `DebugHurtPressed`; new Player action **DebugHurt** on F3), `WeaponData.maxReserve`, `PlayerWeapons` (`AmmoRoom`, `AddAmmo`, `PrimaryName`; no firing while healing; shots ignore the player, decision 78), `PlayerInteractor` (ignores the player), `GameStateController` (`Die()`, `FailReason`), `GameOverScreen` ("YOU DIED" texts, no flash or shake), `SoundSystem` (no detonation sound for a death), `AudioConfig` and the Sound Mixer (hurt, heartbeat, pickup, respawn levels), `CountdownStartTrigger` (first checkpoint outside the spawn door).
- Editor: `HealthSetupMenu.cs` (**BreakOut08 → Phase 15 → Set Up Health**: pickup prefabs `Prefabs/Props/Pickups/Medkit|Ammo_Pistol|Ammo_Primary` built from boxes with materials in `Materials/Props/Pickups`; `PlayerHealth` on the player prefab; `Level/Systems/RespawnController` with `Level/UI/RespawnCanvas`; `Level/UI/HealthHudCanvas` with the generated `Art/VFX/Damage_Edges.png`, hidden outside Play; Game Over title/subtitle wiring; sounds; rebuild), `BuildingBuilder.Supplies.cs` (supplies and checkpoints, decision 72–73), `BuildingConfig` (supply counts), `SoundSetupMenu` (generated `Heartbeat_Loop`, `Respawn_Sting`; fills the new clips), `GameOverSetupMenu` (wires the title and subtitle).
- Sounds: `Audio/Items/` (Kenney CC0: `Pickup_Ammo` = RPG Audio `beltHandle1`, `Pickup_Medkit` = `clothBelt`, `Medkit_Use` = `cloth2`, `Hurt_1–3` = Impact Sounds `impactPunch_heavy_000–002`), listed in `Audio/CREDITS.md`.

Tests (developer, 19–29 Oct 2026): damage, heartbeat, medkits and ammo pickups good; the first death respawns at the floor's stair exit (B1) and, after the fix, at the spawn door (B2); the second death shows "YOU DIED"; the countdown Game Over still works; supplies can be picked up standing (after decision 78); the Phase 14 spawn-door fix confirmed. Bugs found and fixed: respawning inside the locked spawn room; supplies only reachable while crouched; the health HUD hanging over the building in the Scene view.

Evidence (Editor.log): 0 compile errors; two builds with the same signature **`A82B7427`** (13200 pieces and markers); **41 supply pickups and 7 checkpoints**; `[Respawn] Down; back at the checkpoint (13.20, 0.03, 7.50)` after the countdown started (the spawn-door checkpoint) followed on the next death by `[GameState] Failed`. `GameRules`: 1200 s, debug countdown off. `Main.unity` 39.2 MB.

### 7.21 Weapons rework (19–29 Oct 2026, during Phase 15) ✅ closed
Developer requests after Phase 14: better gun models, hands holding the guns, a proper aim view, different gun sounds. Decisions 69, 74–78.

Created or modified:
- Runtime: `Weapons/ViewArms.cs`, `Weapons/ViewArmsConfig.cs` (`Config/ViewArms.asset`, first values for new weapons); `WeaponData` (hip angle; per-weapon arm settings; aim-pose arm and hand fields; `PoseAt` blend); `WeaponViewPose` (`AimBlend`, hip angle); `PlayerWeapons` (arms reference, `PreviewAim`, `EquipForTuning`); `WeaponEffects` (the muzzle flash follows the muzzle instead of being parented to the gun: swapping guns destroyed it and silenced every later shot).
- Editor: `WeaponSetupMenu` (holder object per model, end cross-section muzzle test, barrel-line centring, several texture sets per model, sight-picture aim pose, hand grips, arms under the camera, per-weapon arms, sounds always assigned from files, `MeasureVersion` "@v5"); `WeaponViewTunerWindow.cs` (**BreakOut08 → Weapon View Tuner**, decision 76).
- Assets: `Art/Models/Weapons/AK47|MPX|Remington870|Pistol/`, `Art/Models/Arms/`, materials in `Materials/Weapons/` (`AK47_2_Metal|Wood`, `MPX`, `Remington870`, `Pistol`, `FPSArms`, `Sight_Glass`, `Sight_Dot`), new sounds in `Audio/Weapons/`; the Quaternius OBJs and their materials and the old second/third shot variations were deleted.

Problems met on the way (all fixed): the MPX was held backwards (its raised front sight fooled the old muzzle test); the rigged first AK came out deformed, then backwards, then invisible, and was replaced; the single-node new AK came out 100 times too small (the setup overwrote its root's 100× scale); the arms first faced the wrong way (palm side from the rest pose); shared arm values made the pistol and the long guns undo each other's tuning.

Tests (developer, 28–29 Oct 2026): all four weapons visible, held and aimed correctly after hand tuning; new sounds "good, nicely implemented".

### 7.22 Phase 16 (locked stair gates, key boards, floor plans, 24-minute countdown) ✅ closed
Approved plan (29 Oct 2026): keys and locked stair gates. First built with one hidden key per floor (`@key` layout lines, a small key model, a key HUD). The developer's full play-through used about 17 of the 20 minutes on key searching, so the design changed (decisions 79–82): countdown 24:00, a key ring at each gate (rejected after a look), then the key board with single keys; floor plans added.

Created or modified:
- Runtime: `Environment/StairGate.cs` (locked gate, tries the held key, `Unlock`), `Environment/KeyBoard.cs`, `Environment/HangingKey.cs`, `Player/PlayerKeys.cs` (the key in hand; F4), `UI/KeyHud.cs`; `PlayerInputReader.DebugGiveKeyPressed` (new Player action **DebugGiveKey** on F4); `AudioConfig` (key pickup, gate locked, gate unlock, wrong key, key and gate levels) and two Sound Mixer rows; `GameRules` 1440 s.
- Editor: `KeySetupMenu.cs` (**BreakOut08 → Phase 16 → Set Up Keys**: `Prefabs/Props/Key_Board.prefab` with the key model, materials `Materials/Props/Pickups/Key_*`; `PlayerKeys` on the player prefab; `Level/UI/KeyHudCanvas`; sounds; rebuild of kit and building), `BuildingBuilder.Supplies.cs` (`SetUpGates`, `PlaceKeyBoards` with a ceiling lamp, `FindWallNear`), `BuildingBuilder.FloorPlans.cs` (new; textures `Art/Textures/FloorPlans/`, materials `Materials/Props/FloorPlans/`, quad `Art/Meshes/FloorPlanQuad.asset`), `ArchitectureKitBuilder` (the stair gate is built closed with a `StairGate` and an invisible panel so the look-at ray hits it between the bars), `WeaponSetupMenu.TexturedMaterialAt` now `internal` with a folder parameter, `HealthSetupMenu` HUD helpers `internal`, `SoundSetupMenu` (fills the key and gate clips).
- Assets: `Art/Models/Props/Key/OldKey.fbx` + textures; `Audio/Items/Key_Pickup`, `Gate_Locked`, `Gate_Unlock`, `Wrong_Key`; credits updated (`Art/Models/Weapons/CREDITS.md`, `Audio/CREDITS.md`, README). Removed again during the phase: the hidden-key pickup, the key ring, the `@key` layout lines, the warm bulb over the board, the generated gate creak.

Tests (developer, 29 Oct 2026): full play-through with the first version (keys found, F4 works; too slow, see above); key boards "look good"; keys visible under the ceiling lamp; new sounds "good". Bugs found and fixed: the first wall search found no wall in big halls, leaving 4 gates without a board and 4 floors without a plan (`FindWallNear` now searches the whole room); B2's plan had no free corridor wall (falls back to the spawn room).

Evidence (Editor.log): 0 compile errors; two builds with the same signature **`50D0435B`** (13234 pieces and markers); **14 key boards and 7 floor plans**, no "no free wall" warnings; `[StairGate] A B2 stair gate was unlocked.` `GameRules`: 1440 s, debug countdown off. `Main.unity` 39.5 MB.

### 7.23 Phase 17 (enemies: the security guard) ✅ closed (5 Nov 2026)
Approved plan (29 Oct 2026): navigation mesh, the security guard with its own guns, simple behaviour, placement by room type, difficulty by floor, lag measurement. Decisions 83–84.

Created so far:
- Runtime (`BreakOut08.Enemies`): `EnemyConfig`, `EnemyHealth`, `EnemyHitbox` (head ×2), `EnemyGun` (muzzle, grip, handguard, flash, 3D gunshot, dropped on death), `GuardRig` (gun placement and hand IK, look-at), `GuardAI` (patrol / sentry, investigate, combat, search; `NavMeshAgent`). `PlayerWeapons.ShotFired` (guards hear shots).
- Editor: `EnemySetupMenu.cs` (**BreakOut08 → Phase 17 → Set Up Guards**: agent size 0.35 m / 1.8 m, guard model Humanoid import, 15 animations, `Animations/Guard.controller`, gun prefabs `Prefabs/Enemies/Guns/*`, `Prefabs/Enemies/Security_Guard.prefab`, `Config/Enemies/Guard.asset`, kit and building rebuild, navigation bake; **Bake Navigation** on its own, data in `Scenes/Main_NavMesh.asset` on the `Building` root's `NavMeshSurface`), `BuildingBuilder.Enemies.cs` (placement), `ArchitectureKitBuilder` (door leaves carry a `NavMeshModifier` that leaves them out of the bake), `BreakOut08.Editor.asmdef` references `Unity.AI.Navigation`; `BuildingConfig` supplies per floor (B2 4 medkits, 4 primary ammo, 3 pistol ammo).
- Assets: `Art/Models/Enemies/SecurityGuard/`, `Art/Models/Enemies/Weapons/*` (converted to FBX with Blender 5.2 from the developer's downloads; M4A1 reduced from 32k to 8k triangles; textures ≤ 1K), `Art/Animations/Guard/*.fbx`.

Tests so far (developer, 29 Oct–5 Nov 2026): guards shoot, are killed with death animations; "till now it's good"; gun holding approved; no run animation needed (the faster walk is fine). First version too deadly on the low floors; after the rebalance (decision 85) "it's good".

Evidence (Editor.log, 5 Nov 2026): 0 compile errors, no exceptions; build signature `68CCA26C` (13295 pieces and markers); **55 guards** (B2 26, B1 10, G1 19; 16 sentries), 47 supply pickups; navigation mesh 7974 triangles; 21 guards killed in the play-test. `Main.unity` 41.2 MB.

**Lag fixes (decision 86), tested 5 Nov 2026:** new `Enemies/EnemySpawner.cs`, `GuardAI.Configure`, `Editor/OcclusionBakeMenu.cs`; `MeshMerger` (glass not an occluder), `LightZoneController` (moon shadows), `BuildingBuilder` (fills the controller's moonlight, footprint and roof level; clears occlusion data), `BuildingBuilder.Enemies.cs` (spawn points instead of instances). Evidence: kit rebuilt; build signature `68CCA26C` (unchanged, 13295 pieces and markers); 55 guard spots (B2 26, B1 10, G1 19), guards spawned and killed on all three floors; navigation 7974 triangles; occlusion bake 20 s, `Scenes/Main/OcclusionCullingData.asset` 14 MB; **`Main.unity` 41.2 → 38 MB**. Profiler (Maximize On Play, ~2000 frames): **median 13.8 ms (~72 FPS), was 37.6 ms**; min 9.2 ms; rendering 4.1 ms mean (was 17.4); scripts 1.7 ms; about 30 % of frames above 16.7 ms (editor overhead and ~5 ms garbage collections). Recheck in a Windows build. **Without the Profiler open** (`[Perf]` log, ~3 min on B2 with ~25 guards killed): quiet areas 90–110 FPS, fights 56–85 FPS average; guard scripts 1.3 ms, animation 0.3 ms, physics 0.3 ms; a ~30 ms frame now and then everywhere (not from the guards; likely the editor, check in a build). The Profiler window itself roughly halved the frame rate in fights.

Rebuild check: two builds with the same signature `68CCA26C`. Lag: solved in the Editor (decision 86 and the numbers above).

**Carried over from Phase 17 (not blocking):** the occasional ~30 ms frame (check in a Windows build); dead guards keep animating their last pose (cheap so far); SCAR-L (needs an FBX/glTF download); credits for the guard and guns (developer, at the end).

### 7.24 Phase 18 (officers) ✅ closed (6 Nov 2026)
Decision 89. Created or modified: `Enemies/EnemyHealth.cs` (armour, `TakeUnarmoured`), `EnemyHitbox.cs`, `EnemyConfig.cs` (armour, ammo drops, outdoor count), `GuardAI.cs` (ammo drop, body freeze), `EnemySpawner.cs` (far floors asleep), `Editor/EnemySetupMenu.cs` (**BreakOut08 → Phase 18 → Set Up Enemies**, same as Phase 17 → Set Up Guards: every type), `Editor/BuildingBuilder.Enemies.cs` (all types, yard and roof), `BuildingBuilder.cs` (enemies also on outdoor floors). Assets: `Art/Models/Enemies/RiotOfficer/`, `Soldier/`, `Swat/` (1K textures). Then decisions 90–93 (officer balance, merged models, stronger player guns, bodies frozen mid-fall, fewer enemies).

Tests (developer, 6 Nov 2026): officers appear on G1–G6 and the yard, models look right, 91–94 FPS after the merge; full play-through to G3 (above); after the reductions "yeah good". Evidence (Editor.log): placement per floor B2 13, B1 5, G1 6 + 4, G2 7, G3 5 + 6, G4 10 + yard 6, G5 6 + 4, G6 8 (80 enemies, was about 150); build signature `2F520699` (13320 pieces and markers); navigation 7974 triangles; occlusion baked. Not yet re-checked: a second build for the signature; a play-through past G3 with the new numbers.

---

## 8. Current project state

### Exists
- An empty URP project shell:
  - Folders and assemblies as listed in §7.1.
  - `Main.unity`, still containing the template's default Main Camera, Directional Light, and Global Volume.
  - `Assets/_Project/Input/InputSystem_Actions.inputactions` (configured in Phase 1, §7.3). **It is assigned as the project-wide actions asset** (`com.unity.input.settings.actions` in `ProjectSettings/EditorBuildSettings.asset`, GUID `052faaac586de48259a63d0c4782560b`).

- Phase 1 player: `Player.prefab` (CharacterController, `PlayerInputReader`, `FirstPersonController`, `CursorLock`, child `PlayerCamera`), `PlayerMovementConfig.asset`, and the `Sandbox_Player` test scene. The player is **not** in `Main.unity` yet; it is placed there in Phase 3 (B2 spawn room).
- Phases 3–4: `Main.unity` contains `Building/Floor_B2`, `Floor_B1`, `Floor_G1`, `Floor_G2` (generated from `Config/Floors/*.txt`, 28 × 20 cells, 84 × 60 m; B2 floor at y = 0, G2 floor at y = 12) and `Level/Player` (at the B2 spawn). The template Main Camera is gone; flat ambient light is temporary.
- Phase 5: `Environment/Island` (terrain with holes under the building, G4 plateau north), `Environment/Ocean`, `Moonlight`, night skybox, fog, trilight ambient, Global Volume using `NightVolumeProfile`; ceiling lamps on all four floors.
- Phase 6: `Level/Systems/CountdownTimer` (with `GameRules`), 20 `WallClock`s under `Floor_<ID>/Clocks`, and `CountdownStartTrigger` at the B2 spawn exit.
- Phase 7: `Level/Systems/GameStateController`, `Level/Systems/GameOverVolume`, `Level/UI/EventSystem`, `Level/UI/GameOverCanvas`; the player camera renders post-processing; F1 debug free camera on the player; `Assets/TextMesh Pro`.
- Phase 8: `Building/Floor_G3`, `Floor_G4`, `Floor_G4_Yard` (outdoor, on the plateau north of the building); `Level/Systems/LightZoneController`; every floor has a `FloorLights` component and rendering-layer masks.
- Phase 9: `Building/Floor_G5`, `Floor_G6` (outdoor roof with the helipad, helicopter and `ExtractionZone`); `Level/UI/EscapeCanvas`; `Environment/Ocean` is an `OceanSurface`.
- Phase 10–11: steel doors on every indoor doorway; prison look (generated textures, two-tone walls, cold lamps); per floor `Cameras`, `Beacons`, `Markings`, `Signs` groups; `Level/UI/HudCanvas` (interaction prompt).
- Phase 11b–12: per floor `Domes`, `Equipment`, `Warnings`, `Props` groups (security equipment, warning signs, furniture by room type).
- Phase 13: `Level/Systems/SoundSystem` (with `AmbienceMixer`), `Config/AudioConfig.asset`, `Assets/_Project/Audio/`; footsteps on the player.
- Phase 14: weapons on the player (pistol + rack choice), the weapon rack in the B2 spawn room, `Level/UI/WeaponHudCanvas`, `Sandbox_Weapons` test scene.
- Phase 15: `PlayerHealth` on the player, `Level/Systems/RespawnController`, `Level/UI/RespawnCanvas` and `HealthHudCanvas`; per floor `Supplies` and `Checkpoints` groups (41 pickups, 7 checkpoints).
- Weapons rework: downloaded gun models and first-person arms (`ViewArms` under the player camera), per-weapon hip and aim tuning (Weapon View Tuner).
- Phase 16: locked stair gates with a key board each (14), "YOU ARE HERE" floor plans (7), `PlayerKeys` on the player, `Level/UI/KeyHudCanvas`; countdown 24:00.
- Phase 2 architecture kit: `BuildingConfig.asset`, 10 generated prefabs in `Prefabs/Architecture/`, materials in `Materials/Architecture/`, and the `Sandbox_Kit` test scene.

### Not implemented
- Enemies: only the security guard so far (Phase 17 in progress). No pause or main menu, music, or in-game settings yet.
- No Asset Store assets. The guns and arms are the developer's downloads (decision 74); everything else is generated (the helicopter is the downloaded model since decision 99).

### Immediate next tasks
1. **Push every commit to `origin`** (`git push`); evaluation repos only receive evaluation snapshots.
2. Credits: every model and sound up to Phase 16 is credited (decision 74). **The AK-47 is CC BY-NC: no commercial use while it is in the game.** All models are credited (decision 94). A helicopter model may still replace the placeholder (decision 48).
2a. **Phase 17 (in progress, §7.23):** remaining items listed there. **`Main.unity` is 41.2 MB** (every placed guard is stored in it; GitHub warns at 50 MB): split the generated building out of the scene, or move guard placement to runtime, before it passes about 45 MB. **Credits must ship with the game** (CC BY needs attribution visible to players): a Credits screen in the main menu or a `CREDITS.txt` next to the `.exe` in every Windows build.
2b. ~~Update the evaluation version~~ done: `evaluation-1.1` in `BreakOut-08` and, squashed, in `BreakOut-E1` (§7.10).
3. ~~Phase 12 (furnishing)~~ done (§7.17). **Next:** plan the next phase with the developer; weapons and the spawn-room weapon selection need open question 6 first. `Main.unity` is 38.9 MB: before adding many more placed objects, consider splitting the generated building out of `Main` (GitHub warns at 50 MB). Remaining after that (§5.4): weapons and the spawn-room weapon selection (needs §11 Q6); health, medkits, ammunition, checkpoints and respawn; keys and locked stair gates; enemies (needs §11 Q8); HUD, pause menu, main menu; audio and visual polish.
4. Small open checks: Windows build test (§7.9); per-floor timing once enemies exist; Later: keys and gates; enemies; pause and main menus; music; visual polish.

---

## 9. Architecture and maintainability requirements

### 9.1 Principles
- **Small, independent, reusable components.** No monolithic "GameManager" that controls everything.
- **Keep these areas separate:** architecture/environment, player control, timer logic, UI, and gameplay behavior.
- **Communicate through C# events and serialized references.** New systems (health, respawn, checkpoints, enemies) must plug in without restructuring existing ones.
- **Prefer built-in Unity features and reliable packages** over custom systems:
  - CharacterController, Input System, Terrain, URP Volumes, uGUI/TextMeshPro, Shader Graph, AI Navigation.
- **No unnecessary dependencies.** Verify that a package is installed and compatible before referencing it.
- **Configuration over hard-coding.** Dimensions, floor heights, timings, and rules live in ScriptableObject config assets.
- **Clear naming:**
  - Namespaces under `BreakOut08.*`.
  - Folders as listed in §7.1.
  - Prefabs named by kit category (e.g. `Wall_Door`).

### 9.2 Planned architecture

These are designs, not yet implemented.

**Configuration (ScriptableObjects in `_Project/Config`):**
- `GameRules`: countdown length, max HP, respawn count, and other tunable rules.
- `BuildingConfig`: grid cell size, floor height, wall thickness, building origin.
- `FloorLayout`: one per floor (ID, name, underground flag, reference to a `.txt` grid in `Config/Floors/`). Format decided in Phase 3:
  - Every 3 m cell is one character; the walls between cells are the characters in between. A W × D floor is (2W + 1) columns × (2D + 1) lines; the top line is north; lines starting with `//` are comments. Cell (x, z): x from the left, z from the bottom.
  - Cells: ` ` nothing, `.` floor, `P` player spawn, `R` weapon-selection area, `K` wall clock (mounted on the cell's wall facing the room), `L` ceiling lamp (Phase 5; a floodlight on outdoor layouts), `U` stair up (2 × 2), `V` stair arriving from below (2 × 2), `T` watchtower (2 × 2, enclosed, one doorway; Phase 8), `C` cover block (Phase 8), `H` covered cell (Phase 9: on outdoor floors every room containing an `H`, and every stair block, gets a roof, and its `L` lamps are ceiling lamps), `X` helipad centre (Phase 9: exactly one; the 8 cells around it must be plain floor).
  - Edges: ` ` open, `#` wall, `D` doorway, `E` spawn-room exit (timer start), `W` window, `B` cell bars, `O` open cell bars, `G` stair gate (Phase 4), `R` railing (Phase 8), `A` parapet (Phase 9). On outdoor layouts `#` is a yard wall and `D` a yard gateway. Corners (`+`) are ignored; posts are automatic (none for railings).
  - **Extra areas (Phase 8):** `BuildingConfig.annexes` lists layouts outside the floor grid, each with a floor index (height). Their `FloorLayout` has `outdoor` (no roof, yard walls, floodlights, no open-edge warnings) and `cellOffset` (position on the building grid). Extra areas may have any grid size but no `U`/`V`, `P` or `E`.
  - Rules the builder enforces: all floors the same grid size; `U`/`V` blocks exactly 2 × 2, enclosed by walls/doorways, doorway on one side only; every `U` entrance is a `G` gate (§3 item 32); every `U` has a `V` at the same cells on the floor above (top floor: warning); `V` doorway on the same side as the `U` below; one `P` in the building; `E` must lead out of the spawn room.
  - The legend can grow in later phases (locked doors, supply spots, lights).

**Modular prison architecture:**
- Grid-snapped architecture prefabs (Phase 2): `Floor_Slab`, `Wall_Solid`, `Wall_Door` (with frame), `Wall_Window`, `Wall_CellBars`, `Wall_CellBars_Open`, `Wall_Corner`, `Stair_Core_Bottom`, `Stair_Core`, `Stair_Core_Top`.
- Built from simple geometry with colliders first; meshes can be swapped for better art later without changing the layouts.
- **Stairs are not stacked** (§2.4, §3 item 24). Each floor-to-floor stair is a `Stair_Core_Bottom` on the lower floor and a `Stair_Core_Top` at the same cells on the floor above. Dead-end stairs arrive in an enclosed pocket on the floor above.
- The building lives in the single connected `Main` scene, one root per floor: `Building/Floor_B2`, `Floor_B1`, and so on.
- Adding G3–G6 means adding `FloorLayout` assets and rebuilding. No architectural changes.

**Editor tooling (Editor assembly only):**
- `BuildingBuilder` is a menu command that reads the layouts and builds the floors.
- It only clears and rebuilds its own generated objects. **Hand-placed objects live under a separate root and must never be destroyed by a rebuild.**
- Editor tools must never be included in builds.
- Prefer one-click editor menu tools over long manual Unity instructions.

**Runtime components planned for the first evaluation:**

| Component | Responsibility |
|---|---|
| `PlayerInputReader` | The only script that reads input; wraps the input actions asset |
| `FirstPersonController` | CharacterController-based: move, look, sprint, crouch (with a ceiling check), jump, gravity |
| `CountdownTimer` | The single authoritative timer; raises per-second and expiry events; reads its duration from `GameRules` |
| `CountdownStartTrigger` | Trigger at the spawn-room exit; starts the timer once |
| `WallClockDisplay` | Shows MM:SS from the timer; placed as a prefab |
| `GameStateController` | Small state machine: Playing / Paused / Failed now, Escaped later |
| `GameOverScreen` | Fade-in overlay, post-processing pulse, Restart and Quit |
| `FloorLights` / `LightZoneController` | Per-floor light lists; only the camera's floor ±1 stays lit (Phase 8) |
| `Interactable` / `Door` / `PlayerInteractor` / `InteractionPrompt` | Things usable with E; steel doors opening one fixed way, not blocking while open (Phase 11); look-at check within 2.5 m; HUD prompt (Phase 10) |
| `SecurityCamera` | Decorative camera / dome / searchlight: panning head, blinking LED (Phase 11) |
| `Blinker` | Blinking LEDs and strobes (Phase 11b) |
| `SoundSystem` / `AmbienceMixer` / `FootstepAudio` / `LoopingSound` / `HelicopterSound` | Sound hub and alarms, ambience beds, footsteps, machine loops, helicopter rotor (Phase 13) |
| `PlayerWeapons` / `WeaponViewPose` / `WeaponEffects` / `WeaponRack` / `RackWeapon` / `WeaponHud` / `IDamageable` | Weapons, view pose, shot effects, spawn-room rack, ammo HUD and crosshair, damage interface (Phase 14) |
| `ViewArms` / `ViewArmsConfig` | First-person arms holding the weapon (two-bone IK, per-weapon hip/aim poses, reach assist) |
| `PlayerHealth` / `RespawnController` / `CheckpointTrigger` / `Pickup` / `HealthHud` | Health and medkits, the one respawn, checkpoints at stair exits and the spawn door, supply pickups, health HUD (Phase 15) |
| `StairGate` / `KeyBoard` / `HangingKey` / `PlayerKeys` / `KeyHud` | Locked stair gates, their key boards and keys, the key in hand, key HUD (Phase 16) |
| `ExtractionZone` / `Helicopter` / `Spinner` / `Fireball` / `EscapeSequence` | Helipad trigger, helicopter (seat, rotors), rotor spin, explosion fireball, escape ending and screen (Phase 9) |

**Environment:**
- Unity Terrain for the island, stepped to allow the G4 plateau.
- A large ocean plane with a simple Shader Graph water material, or a suitable premade asset.
- Night skybox with cool, low-intensity directional moonlight and a moon in the sky.
- A URP Volume for fog, tonemapping, and vignette.

### 9.3 Testable phases
- Each phase must be testable on its own, using a dedicated sandbox scene where useful (e.g. `Sandbox_Player`).
- Debug helpers (free camera, short timer) are restricted to development builds.

---

## 10. Rules for future Claude Code sessions

1. **Read this file first.** If the conversation contradicts it, ask the developer which is correct, then update this file.
2. **Work directly in the existing project** at `~/UnityProjects/Breakout08`. Never create a new project or restructure approved folders and architecture.
3. **Inspect before editing.** Read the relevant files, check `Packages/manifest.json` for installed packages and versions, and check `git status` before making changes.
4. **One approved phase at a time.** Present each phase plan (objective, scope, files, tests, definition of done) and wait for approval. Do not implement future phases or add unrequested features.
5. **Make small, incremental changes.** No large unrelated edits. Never silently overwrite or delete files. State which files will be created or modified before doing it.
6. **Preserve existing decisions.** Everything in §3 and §4 is settled. Raise ambiguities and contradictions explicitly; never resolve them by guessing.
7. **Avoid unnecessary complexity.** This is an indie project built by a learning developer. Choose the simplest robust solution and prefer built-in Unity features.
8. **Code standards:**
   - Complete, compilable files only. No TODOs or placeholder implementations.
   - Namespaces under `BreakOut08`.
   - Runtime code goes in `BreakOut08.Runtime`; editor-only code goes in `Scripts/Editor` (`BreakOut08.Editor`).
   - Configurable values go in serialized fields or ScriptableObjects.
9. **Verify Unity APIs** against Unity 6000.6 / URP 17.6 / Input System 1.20 documentation before using them.
10. **Check compilation after changes.**
    - Read the most recent part of `~/UnityProjects/Breakout08/Logs/Editor.log` for `error CS` lines. (Unity writes this project's log there, not to `~/.config/unity3d/Editor.log`; the previous session is in `Logs/Editor-prev.log`.)
    - The developer must give Unity focus to trigger a recompile.
    - Report any errors exactly as logged.
11. **Know what Claude Code cannot do.** It cannot click in the Unity Editor, enter Play Mode, or judge visuals. For those steps, give precise, numbered manual instructions. Prefer automating editor work with editor menu tools.
12. **Test after each phase** using the phase's test procedure. **Never claim a test passed without evidence:** command output, log contents, or the developer's confirmation of an in-editor test.
13. **Explain failures plainly.** State what failed, the likely cause, and the proposed fix. Do not hide or work around errors silently.
14. **Git:**
    - Recommend a commit before major changes and at the end of each verified phase.
    - Use clear messages, e.g. `Phase 1: first-person controller`.
    - Never run destructive Git commands (reset, force-push, history rewrites) without explicit approval.
15. **Close every phase with a report:**
    - Files created and modified.
    - Tests performed and their results.
    - Remaining issues.
    - Manual actions required.
    - Updates needed to this `CLAUDE.md`. Keep §7 and §8 current.
16. **Keep this file current.** Whenever anything in the project is modified or added, update the affected sections here (and "Last updated") in the same piece of work, and commit this file with the change.

---

## 11. Open questions (❓ resolve before the phase that needs them)

| # | Question | Needed by |
|---|---|---|
| 1 | Confirm the reconstructed story wording (§2.1) | Before environmental storytelling work |
| ~~2~~ | ~~ProBuilder?~~ Resolved: not used (§4.2) | — |
| ~~3~~ | ~~FloorLayout legend and format~~ Resolved in Phase 3 (§9.2) | — |
| ~~4~~ | ~~Wall clocks per floor~~ Resolved in Phase 6 by the developer: **hand-picked `K` spots, about 4–6 per floor** (20 on B2–G2), wall-mounted only | — |
| ~~5~~ | ~~Game Over actions~~ Resolved in Phase 7: Restart and Quit | — |
| ~~6~~ | ~~Form of weapon selection~~ Resolved: gun rack, look and press E, swappable until leaving the spawn room (decision 67) | — |
| ~~7~~ | ~~Key, keycard, and switch progression~~ Resolved in Phase 16: a key board per stair gate (decision 80). Keycards or switches may still be added later if the developer asks. | — |
| 8 | Enemy distribution, introduction order, major encounters, statistics, and the full Tactical Squad Member definition | Enemy phases |
| 9 | Extraction sequence details. **Mostly resolved:** simple escape sequence (§3 item 46). Open: presentation details, any final encounter. | Phase 9 / enemy phases |
| 10 | Tab inventory contents (must stay simple) | UI phase |
| ~~11~~ | ~~Git remote~~ Resolved: GitHub, two private repos (§7.11) | — |
| ~~12~~ | ~~Fedora version~~ Resolved: Fedora 44 (§6) | — |

---

## 12. Manual verification checklist before development continues

- [x] Package cleanup applied to `Packages/manifest.json`.
- [x] Unity resolved packages after the cleanup.
- [x] The Unity Console shows **0 errors** (log checked; developer reported only the GPU Resident Drawer warning).
- [x] GPU Resident Drawer warning gone after disabling it (developer confirmed).
- [x] Project settings match §7.1 (inspection).
- [x] `git ls-files | grep -cE '^(Library|Temp|Logs|UserSettings)/'` prints `0`.
- [x] Package cleanup and `CLAUDE.md` committed; `git status` is clean.
- [x] VS Code is the External Script Editor.
- [x] Assets → Open C# Project opens VS Code (developer confirmed).
- [x] Windows Build Support (Mono) is installed.
- [x] Claude Code in VS Code is opened on `~/UnityProjects/Breakout08` and can read this `CLAUDE.md`.
- [x] §11 question 2 answered: no ProBuilder.
