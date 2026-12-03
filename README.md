# Unholy Trinity

A two-player, simultaneous-turn arena shooter on a hex grid, inspired by the Quake duel. Each round both players secretly plan three ticks of actions, then both plans resolve at the same time. Reading your opponent replaces reflexes.

Built in Unity 6 for COMP 7082 at BCIT.

## Running the game

**Release build (Windows 10 or 11)**

1. Download the Windows build from the [0.1.0 release](https://github.com/brysonomicon/unholy-trinity/releases/tag/0.1.0).
2. Unzip it and run `UnholyTrinity.exe`.

No other software, accounts or setup are needed. The game uses mouse and keyboard.

**From source**

Requires Unity Hub with Unity Editor **6000.3.23f1**, plus Git and Git LFS.

```
git lfs install
git clone https://github.com/brysonomicon/unholy-trinity.git
cd unholy-trinity
git checkout 0.1.0
```

1. In Unity Hub choose **Add > Add project from disk**, select the folder and open it with 6000.3.23f1. The first import takes several minutes; packages restore automatically.
2. Open `Assets/Scenes/TitleScreenScene/TitleScreenScene.unity` and press Play.
3. To build: **File > Build Profiles > Windows > Build**.

Audio uses FMOD. The plugin and built sound banks are committed, so FMOD Studio is only needed to edit audio.

## How to play

The game is hotseat: two players share one screen, and the waiting player looks away while the other plans.

1. On the title screen, press **Start** and pick a map.
2. **Player One plans three ticks.** For each tick choose:
   - **Shoot**: a weapon, or Hold
   - **Aim**: rotate CCW or CW, or Hold
   - **Move**: a direction, or Brake

   Then press **Next**. Ghosts and the aim cone show where your plan leaves you. Press **End Turn** when done.
3. **Player Two plans** the same way.
4. **Resolution:** both plans play out together, one tick at a time. Within each tick every shot happens first, then every rotation, then every movement (Shoot, Aim, Move). A shot fires from where you stood at the end of the previous tick.

**Weapons:** you start with the lightning gun and can pick up the railgun and rocket launcher. Weapons target tiles, not players, so you have to predict where your opponent will be.

**Pickups:** walk over them to collect weapons, ammo, health and armour.

**Scoring:** killing your opponent scores +1. Dying to your own rocket or a hazard scores -1. Killed players respawn at the end of the turn with full health and the lightning gun. The first player to **5 frags** wins; a tie at the limit goes to sudden death. After a match, choose **Play Again** or **Main Menu**.

**Replays:** every match is recorded. Choose **Replays** on the title screen to watch one.

**Camera:** the **Camera Mode** button switches between top-down, close, free and overview cameras. In free camera, hold the right mouse button to look, use WASD to move, Q/E to go down/up, Shift to move faster, and the mouse wheel to change speed.

## Known issues

- Many visual effects and some sound effects are missing.
- Hotseat only: there is no player vs CPU mode (on the backlog) and no online play.
- There is no tutorial, so some mechanics, such as momentum, are not explained in game.
- Windows only; other platforms were not tested.

## Tests

The hex map rules (coordinates, layout, walls, portals, movement and line of sight) are covered by EditMode unit tests in `Assets/Tests/EditMode/HexMap`. Run them in the editor from **Window > General > Test Runner > EditMode > Run All**.

## Documentation

- [High-level design](https://docs.google.com/document/d/1iiKryYmnlF_x1AS3ABidn-9P1t_trzd3YljxfpZXeEM/edit): architecture decisions, diagrams, challenges and lessons learned.
- [Credits](Credits.md): third-party models and assets.
