# Frontier Breach

[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![Unity](https://img.shields.io/badge/Unity-2021.3%2B-black?logo=unity)](https://unity.com/)
[![Powered by Decisional](https://img.shields.io/badge/Powered%20by-Decisional%20IDH-0ea5e9)](https://github.com/camggould/decisional)
[![Protocol: JSON-RPC 2.0](https://img.shields.io/badge/Protocol-JSON--RPC%202.0%20WebSocket-7c3aed)](https://github.com/camggould/decisional/blob/main/docs/GAME_INTEGRATION.md)

**Frontier Breach** is a standalone 3D sci-fi first-person extraction roguelite built in Unity as the official reference game integration for [**Decisional**](https://github.com/camggould/decisional) — the open-source Rust MCP Isomorphic Decision Harness.

Start a dozen AI coding tasks in your editor, drop into an alien canyon battlefield, fight finite escalating waves and multi-phase bosses, and resolve real engineering tradeoffs by blasting energy crystal relays inside Safe House domes—or press **`[I]`** to pause and answer high-nuance Inbox decisions without ever alt-tabbing.

---

## How It Connects to Decisional

The entire integration with [**Decisional**](https://github.com/camggould/decisional) lives in just **two self-contained C# files** (~260 lines total):

- [**`IdhProtocol.cs`**](Assets/IdhHarness/Scripts/IdhProtocol.cs) — Declares `harness.register_game` (including Frontier Breach's own `translator_context` prompt so the Translator Agent understands our mechanics) and strongly-typed DTOs for both channels.
- [**`IdhGameClient.cs`**](Assets/IdhHarness/Scripts/IdhGameClient.cs) — Manages a single auto-reconnecting WebSocket to `ws://127.0.0.1:3456/ws/game`.

```mermaid
flowchart LR
    Core["Decisional Rust Core<br/>(github.com/camggould/decisional)"]
    WS["IdhGameClient.cs<br/>ws://127.0.0.1:3456/ws/game"]
    Arena["Safe House Beacons<br/>(game.spawn_entity / player_action)"]
    Inbox["In-Game [I] Pause Inbox<br/>(inbox.item_arrived / inbox_resolve)"]

    Core <--> WS
    WS --> Arena
    WS --> Inbox
```

1. **Game Loop Channel (`game.*`)**: Abstract tradeoffs arrive as glowing Sector Safe House beacons with shootable faceted crystals:
   - **Risk-reducing moves** trigger a massive **EMP Shockwave** wiping nearby swarm units.
   - **High-upside bets** trigger **14s Overdrive** unlimited rapid-fire.
   - **Low-effort defers** award instant Shards.
   - After resolving a decision, the Safe House shield runs a **3-second collapse countdown** before combat resumes.
2. **Direct Pause-and-Focus Inbox (`inbox.*`)**: High-nuance (`ESCAPED_TO_RAW`) or irreversible (`CONFIRMING`) decisions pop a top-right notification; press **`[I]`** to freeze time (`Time.timeScale = 0`), read the full direct pass-through context, choose an option, and jump straight back into the fight.

---

## Gameplay Highlights

- **4 Sculpted Walk-In Zones**: Elevated **Armory Bunker (N)**, underground **Crystal Cavern (E)**, roof-sealed 2-story **Aeon Citadel (W)**, and pillared **Sunken Sanctum Vault (S)** across a sculpted 2K PBR normal-mapped canyon with a 4K HDRI skybox.
- **Finite Escalating Waves & Multi-Phase Bosses**: Up to 24 concurrent hostiles across 3 distinct ground archetypes (Recon Spider-Stalker, Assault Strider, Heavy Shield Juggernaut), Stealth Interceptors, Heavy Gunships (every 12th enemy), and alternating **Goliath Ground Siege Bosses** & **Aerial Command Dreadnoughts** (every 25th enemy).
- **Tactical Combat & Scaling**: Smooth **RMB Holographic Sight ADS**, **`[G]` Plasma Frag Grenades**, **`[F]` animated energy Grappling Hook**, **`[Q]` Kinetic Dash**, **Jetpack**, **2.5x head/core critical weakpoints**, finite reserve ammo + enemy ammo drops, physical weapon attachments, and infinite **`MK+` Weapon Overclocking**.

---

## Controls

| Input | Action |
| :--- | :--- |
| `WASD` / `Shift` / `Space` | Move · Sprint · Jump & Jetpack |
| `LMB` / `RMB` | Fire Pulse Rifle · Holographic Reflex Sight ADS |
| `G` / `F` / `Q` | Plasma Frag Grenade · Grappling Hook · Kinetic Dash |
| `R` / `E` / `B` | Reload · Interact (Perks / Gates / Decisions) · Bank Shards & Heal |
| `I` | **Pause & Open Direct Decision Inbox** |
| `Tab` / `N` | Warp to Priority Decision Sector · Launch Next Wave Early |

---

## Running Locally

1. Clone and start the [**Decisional**](https://github.com/camggould/decisional) Rust daemon:
   ```bash
   git clone https://github.com/camggould/decisional.git
   cd decisional
   cargo run -- serve
   ```
2. Open this repository (`frontier-breach`) in **Unity Hub** (**Unity 2021.3+**).
3. Press **Play ▶** — `IdhFrontierFpsArena` auto-bootstraps the world, textures, audio, and connects live to `ws://127.0.0.1:3456/ws/game`.

---

## Related

- [**Decisional (Core Rust MCP Decision Harness)**](https://github.com/camggould/decisional)
- [**Decisional Game Integration Guide**](https://github.com/camggould/decisional/blob/main/docs/GAME_INTEGRATION.md)

## Asset Credits (CC0 / Public Domain)

- **Boss Battle Drum Loop**: *142 BPM Industrial Drum Loop #18342 (WAV)* by **looplicator** — https://freesound.org/s/887755/ — License: Creative Commons 0 (CC0)
- **Sci-Fi Energy Rifle 3D Model**: *Energy Rifle* (OpenGameArt, cleaned & fitted with a see-through reflex optic in Blender) — License: CC0
- **Laser Weapon SFX**: *Laser Fire* (OpenGameArt) & Kenney Sci-Fi / Blaster SFX — License: CC0
- **4K Space Skybox & Planets**: NASA SVS Deep Star Map, NASA Hubble OPAL Jupiter, and NASA LRO Moon — Public Domain
- **PBR Canyon Textures & Boulders**: Poly Haven — License: CC0

## License

MIT — see [LICENSE](LICENSE). All bundled third-party textures, 3D models, and audio assets are CC0 / Public Domain.
