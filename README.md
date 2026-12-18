# Tower-Defense (RIFT-KEEP)
> CS583 3D Game Project - San Diego State University, Fall 2026
> **Unity version:** 6000.6.0f1

## Group Members

| Name | GitHub |
|------|--------|
| Gerrycho Morales | `gmolol` |
| Bao Tran | `TuiLaKem` |
| Jalen Jallorina | `jaljoestar` |

## Game Description
**Title:** RIFT-KEEP

**Perspective:** Top-down

**Art style:** Low poly

**Inspiration:** *Slay the Spire 2* (randomized cards), *Bloons TD* (path preview, wave flow)

**Genre** Rogue-like Tower Defense

**Setting:** A haunted graveyard at night, where ghosts rise from a cemetery and follow the road to a purple rift. The riftkeepers must protect their rift by working together to defeat the ghosts.

**Core loop:**
1. Main menu: play, champions, settings
2. Start a run: the map, road, hills and graveyard decoration are procedurally generated (new map every run)
3. Roll for tower cards & place towers along the road (random towers every roll)
4. Survive waves; ghosts scale in number and health, new ghost types are introduced over time, and a boss arrives every 10 waves
5. Repeat until the base reaches 0 health or the player clears wave 10
6. Summary screen: retry or return to menu

## Planned Goals for Each Member
| Members | Goals |
|------|--------|
| Gerrycho | Automatic waves w/ difficulty scaling, Enemy types (armor, flying, shielded), Enemy debuff effects on towers, Enemy dropping coins, Base health/ model |
| Jalen | Tower attack (first, last, strong weakest), Tower cost, Projectile visuals, flash?, Summary screen |
| Bao | Card data, card draw. End of round, show 3 cards. Deck manager |

## Features
### Enemies and Waves (Gerrycho)
- **7 ghost types**, each with its own stats and behavior: White (basic), Orange (tank), Flying (only air-targeting towers can hit it), Axe (speeds up as it loses health), Shield (shield absorbs damage before health), Debuff (stuns nearby towers), and the **Boss** (armor, every 10 waves, with a floating "BOSS" label and red aura)
- **Wave system** with difficulty scaling: more ghosts, more health and slightly more speed each wave
- **Ghost info panel** that pauses the game and explains each new ghost type the first time it appears
- **Elite ghosts**: a rare gold version of any ghost (from wave 3) with 2.5x health and 3x coins, announced with a one-time banner
- **Wave HUD**: next-wave preview (ghost count, new ghost types, boss warning), live "ghosts left" counter and ghost health % during a wave, and a "WAVE X CLEARED" banner showing the coin bonus
- **Path arrows**: Bloons-style arrows slide along the road before wave 1 to show which way the ghosts will walk
- **Ghost feedback**: ghosts rise out of the grave, flash red and pop up damage numbers when hit, release a soul when they die, drop a gold coin popup, and get sucked into the rift when they reach the base
- Health bars, shield bars and coin rewards for every ghost

### Map/Environment (Gerrycho/Bao)
- **Procedural road** with rounded corners
- **Rift base** at the end of the road, surrounded by a ring of standing stones
- **Hills** that act as raised tower spots
- **Spawn cemetery**: a fenced graveyard around the spawn, with the road leaving through a gate
- **Graveyard decoration**: grave plots, monuments, landmarks, trees around the edges, and small props (candles, mushrooms, stumps, broken stones, pumpkins at the cemetery gate)
- **Ground texture** painted in code (grass patches) and **flickering lanterns** along the road (some dead or sputtering)

### Towers, Champions and Economy (Jalen)
- Tower attacks with targeting modes, projectiles and effects, tower upgrades and shapes
- Hill / ground / hybrid tower placement rules
- Playable **champions** with their own bonuses (move with WASD, F to follow)
- Economy balancing: coin rewards grow with ghost health, wave bonus grows each wave, roll odds change with the wave
- HUD redesign

### Cards, UI and Audio (Jalen/Bao)
- Roll-based random tower card hand with 3D tower previews and a dice roll animation
- x1 / x2 game speed button
- Background music, tower and hurt sound effects, volume setting
- Pause / settings menu (Esc)
- Camera shake when the base is hit, and a low health warning

## Controls
| Input | Action |
|-------|--------|
| WASD | Move camera (or move the champion while following it) |
| Q / E | Rotate camera |
| Scroll | Zoom |
| F | Toggle following the champion |
| Left Shift | Sprint |
| 1 - 5 | Select a tower card from your hand |
| Left-click | Place tower / select a placed tower |
| Space | Start next wave / skip countdown / close ghost info panel |
| Enter | Close ghost info panel |
| Esc | Settings / pause |
| K | *(testing only)* Deal 5 damage to all enemies |
| H | Show all controls |

## Gameplay Video
[https://drive.google.com/file/d/1GoMm-WPm5AgsCzShhTD28H0DzSPJFRdH/view?usp=sharing]
