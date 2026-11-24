# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

<!-- Entries are short one-liners ready to paste as Steam Workshop change notes: what changed for the player, no rationale, no def names, no sub-bullets. -->

<!-- Convention: unreleased changes accumulate under the [Unreleased] heading at the top,
     directly below this intro, so a merged contribution is recorded where the release
     flow finds it. Each release renames that heading to its version and date and adds a
     link reference at the bottom of the file. The release workflow lifts the tagged
     version's section into the GitHub release body verbatim and FAILS a stable release
     if the section is missing, so write the section before tagging. Release candidates
     (X.Y.Z-rc.N) get no section: their changes land in the stable version's section at
     promotion. The /release skill walks through all of this. -->

## [Unreleased]

### Added

- More Injuries support: an adrenaline shot also works as its epinephrine, and a new setting lets a shot stop a cardiac arrest

### Fixed

- Lowering the shot capacity setting no longer breaks reloading on shoulders that held more shots
- The mechanite dressing no longer spends kits again and again on a wound that tending cannot settle

## [1.0.0] - 2026-11-07

### Added

- The Medic, a spacer-tier combat medic warcasket set for VFE Pirates
- Mechanite dressing: the armor tends every wound on a nearby patient, worst first
- The armor holds a suite of medicine kits, with a gauge to set how full colonists keep it
- The helmet lets the dressing treat disease and infection, and improves tend quality
- Adrenaline shot: a go-juice surge that fades into a long crash, or stops a heart attack
- Autocast gives every dressed patient a shot
- The pilot can still do doctor work, and the shoulders tend faster
- Raider medics dress and revive their own downed between fights
- Optionally, the stranger in black can arrive in a black medic warcasket
- Mod settings for the dressing, the shot, the pilot's caring work and every optional behavior
- Combat Extended support
- Vanilla Gravship Expanded and Save Our Ship 2 support
- Machine-assisted translations for nine languages

[Unreleased]: https://github.com/sam-hunt/MedicWarcasket/compare/v1.0.0...HEAD
[1.0.0]: https://github.com/sam-hunt/MedicWarcasket/releases/tag/v1.0.0
