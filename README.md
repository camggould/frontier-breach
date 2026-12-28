# Frontier Breach (Decisional Reference Game)

[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![Unity](https://img.shields.io/badge/Unity-2021.3%2B-black?logo=unity)](https://unity.com/)
[![Harness: Decisional](https://img.shields.io/badge/Powered%20by-Decisional%20IDH-0ea5e9)](https://github.com/camggould/decisional)

**Frontier Breach** is a standalone Unity 3D first-person extraction shooter built as a complete, high-craft reference integration for the [**Decisional**](https://github.com/camggould/decisional) MCP Decision Harness.

It demonstrates how cleanly any real game plugs into Decisional's two-channel WebSocket contract in just **two files** (`IdhProtocol.cs` + `IdhGameClient.cs`):

1. **Game Loop Channel** (`game.spawn_entity` / `harness.player_action` / `game.resolve_entity`): Decisions arrive as glowing Safe House beacons with shootable crystal choices—low-risk fixes trigger EMP shockwaves, high-upside bets trigger Overdrive rapid-fire, and defers grant quick Shards.
2. **Direct Inbox Hook** (`inbox.item_arrived` / `harness.inbox_resolve`): High-nuance or irreversible decisions pop a top-right notification; press **`[I]`** to pause combat and resolve them cleanly in an in-game Inbox modal.

---

## Controls

| Input | Action |
| :--- | :--- |
| `WASD` / `Shift` / `Space` | Move · Sprint · Jump & Jetpack |
| `LMB` / `RMB` | Fire Pulse Rifle · Holographic Sight ADS |
| `G` / `F` / `Q` | Plasma Frag Grenade · Grappling Hook · Kinetic Dash |
| `R` / `E` / `B` | Reload · Interact / Claim Perks / Unlock Gates · Bank Shards |
| `I` | **Pause & Open Direct Decision Inbox** |
| `Tab` / `N` | Warp to Active Decision Sector · Launch Next Wave Early |

---

## Running Locally

1. Start the **Decisional** Rust daemon (`cargo run -- serve` in the `decisional` repo).
2. Open this folder in **Unity Hub** (Unity `2021.3+`).
3. Press **Play ▶** — `IdhFrontierFpsArena` auto-bootstraps the world, 4K HDRI skybox, 2K PBR terrain, and connects to `ws://127.0.0.1:3456/ws/game`.

---

## License

MIT — see [LICENSE](LICENSE). All bundled Poly Haven HDRI/PBR maps and Kenney audio assets are CC0 Public Domain.
