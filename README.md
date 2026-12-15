# Storm

A variant where the tower is pitch black under a thunderstorm. Every few seconds a
lightning bolt lights the whole level for a split second. In between, you play from
memory - where was that ledge, where was he heading - and by ear: footsteps, arrows,
the rumble that warns of the next strike.

A mod for **FortRise 5** (>= 5.3.3).

> **Photosensitivity warning:** this variant flashes the whole screen white at
> irregular intervals. Lower the flash length or skip it if flashing lights bother you.

## Installation

1. Install FortRise 5 and start the game through `FortRise.exe`.
2. Copy `release/Ebe1.Storm` into `<TowerFall>/FortRise/Mods/`.

Settings are under **Options > Mods > Storm**. Log lines go to
`<TowerFall>/FortRise/Logs/`.

## Usage

Tick the **Storm** variant in the `EBE1 MODS` column of the versus variants screen, or
turn on "Variant activated even when variant is not selected". It applies to every
versus mode, not to Quest, Dark World or Trials, which have their own darkness.

## What the storm does

- **Total darkness.** The game's darkness layer is pushed to 100 %, and by default the
  archers give no light at all: you don't even see yourself.
- **Lightning.** On average every 3 seconds (randomly between half and one and a half
  times that), a strike lights everything: one to three quick flashes, like the
  game's own background lightning, then the night falls back over a short afterglow.
  One strike in five is a big one - longer, louder, and the screen shakes.
- **A bolt in the sky**, drawn behind the tower's back walls, for the length of the
  flash.
- **A rumble before each strike**, growing for three quarters of a second: the time to
  look up.
- **Rain** falling in front of everything, visible only in the light, and the game's
  rain sound (unless the tower already has its own).
- **Torches and lanterns are blown out** by default.
- **The background goes dark too**, the same way as in Night: it is painted inside the
  game's lighting, so it lights up with the flash and nowhere else.
- **When the round ends, dawn breaks**: the light comes back so everyone sees who won.

## Settings

Every setting is also reachable from the variants screen: highlight the **Storm** box
and press the left upper shoulder (`Alt2`).

| Setting | Effect |
|---------|--------|
| Variant activated even when variant is not selected | storm in every match |
| Seconds between lightnings | average delay, 1 to 10 (default 3) |
| Flash length (frames) | how long a strike stays lit, 2 to 20 (default 6) |
| Afterglow (frames) | how long the night takes to fall back, 0 to 60 (default 20) |
| Archer light (pixels) | a small halo around each archer, 0 to 40 (default 0) |
| Glowing arrows | arrows in flight carry a light: you only see the shots |
| Thunder warning | the rumble before each strike |
| Rain | the falling rain and its sound |
| Torches and lanterns | keep the tower's own lights (default off) |
| Dark background | the tower's backdrop goes dark with the level (default on) |
