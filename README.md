# BREAKOUT: 08

A first-person prison escape shooter made in Unity. An experiment on a prison island has gone wrong, the island is sealed, and bombs are set to destroy the building. You have **24 minutes** to fight your way up eight floors, from the underground cells to a helicopter on the roof.

**Version 1.0** · Windows · free

## The game

- **One 24-minute countdown** starts the moment you leave the first room. It never stops, and red wall clocks around the building show the time left.
- **Eight floors**, B2 to G6, inside one building on a night-time island, including an outdoor yard and the rooftop helipad.
- **Locked stair gates.** Every gate has a board of keys next to it and only one of them fits.
- **Weapons:** choose an assault rifle, an SMG or a shotgun from the rack in the first room, and carry a pistol as well.
- **Enemies get tougher as you climb:** security guards, riot officers with armour, SWAT teams and military soldiers on the roof.
- **Enemies cannot open doors.** Close one behind you to reload or heal.
- **Medkits and ammunition** are spread over every floor, and enemies sometimes drop them.
- **One respawn:** the first time you go down, you come back at the last floor you entered.

## Controls

| Key | Action |
|---|---|
| W A S D / Mouse | Move / look |
| Shift | Sprint |
| Space | Jump |
| C | Crouch |
| Left mouse | Shoot |
| Right mouse | Aim |
| R | Reload |
| Q / mouse wheel | Switch weapon |
| E | Interact (doors, keys, weapons, supplies) |
| H | Use a medkit |
| Tab | Inventory |
| Esc | Pause menu |

Settings (in the main menu and the pause menu): mouse sensitivity, volume, graphics quality and fullscreen.

## Playing the Windows build

Unzip the download, keep all the files together and run `BREAKOUT08.exe`. If Windows SmartScreen warns you, choose **More info → Run anyway**.

## How it is made

- **Floors are plain text files.** Each 3 m cell is one character, so a floor is drawn in a text editor and built in Unity with one click (`Assets/_Project/Config/Floors/`).
- **Editor tools build the rest:** the building pieces, the island terrain, doors, lights, props, supplies and enemy positions are all generated from config assets, so the game stays easy to change.
- **Small runtime components that talk through events:** one countdown timer, a game state machine, a single input reader, and enemy AI built as a state machine on Unity's NavMesh.
- Custom HLSL shaders for the ocean and the night sky.

## Tech

- Unity 6.6 (6000.6.4f1), Universal Render Pipeline
- C#, Input System, NavMesh (AI Navigation), uGUI and TextMeshPro
- Developed on Fedora Linux; Windows builds use the Mono backend
- Git with Git LFS

## Opening the project

1. Install [Git LFS](https://git-lfs.com/) and clone the repository.
2. Open it in Unity Hub with **Unity 6000.6.4f1**.
3. Open `Assets/_Project/Scenes/MainMenu.unity` and press Play.

## Licence

© 2026 Divyam. All rights reserved. The source is shared for viewing only; no permission is granted to copy, modify or redistribute it.

Third-party content keeps its own licence (below). Because the AK-47 model is licensed for non-commercial use only, this game must not be sold or used commercially while it is included.

### Credits

The full list is in `Assets/_Project/Config/Credits.txt`, shown in the game's Credits screen and shipped as `CREDITS.txt` with every build.

- **Player weapons** (Sketchfab): "AK-47" by Lokeig (CC BY-NC 4.0), "MPX SMG" by nebula075, "Remington 870 with Magpul furniture" by Medji, "Pistol" and "First Person arms" by DJMaesen (CC BY 4.0). Details: `Assets/_Project/Art/Models/Weapons/CREDITS.md`.
- **Enemies** (Sketchfab, CC BY 4.0): "Security Guard – Rigged 3D Model" by Q.SARDOR, "guard" by DJMaesen (riot officer), "Soldier Full Tactical Gear (LowPolyGameReady)" by DanlyVostok (soldier and SWAT). Enemy guns: "sub machine gun MP5" by harway, "hk-mp5-9mm-submachine-gun" by spelunkygamer12, "Thompson Submachine Gun- Luis Novoa" by ljnovoa, "Low-Poly AR-18" by TastyTony, "Low-Poly M4A1 SOPMOD Block II" by Harberth. Details: `Assets/_Project/Art/Models/Enemies/CREDITS.md`.
- **Props** (Sketchfab, CC BY 4.0): "Helicopter" by irs1182, "Old Key" by Meerschaum Digital.
- **Animations:** Mixamo (Adobe).
- **Sounds:** Kenney (CC0), OpenGameArt contributors (CC0) and Pixabay contributors (Pixabay Content License). Details: `Assets/_Project/Audio/CREDITS.md`.
- **Font:** Liberation Sans (SIL Open Font License), from Unity's TextMeshPro resources.

Models were resized, merged, reduced and retextured for the game.
