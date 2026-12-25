# Phase 4 — Ghosts: Completion Report

Project: `TheLastHouse` (Unity 6 + URP, Netcode for GameObjects 2.2.1)

## 1. Completed Features

- **Five unique ghosts** (`Assets/Scripts/Data/GhostDefinition.cs`): The Stalker, The Shadow, The Crawler, The Mimic, The Phantom. Each has distinct speeds, senses, jumpscare range/damage, accent color, and behavior flags (phase, mimic voice, teleport, crawl, float). `CreateDefaults()` supplies runtime definitions when no ScriptableObject assets exist, and `Find()` resolves by `GhostType`.
- **Server-authoritative ghost AI** (`Assets/Scripts/Ghosts/GhostController.cs`): FSM with Patrol, Investigate, Chase, Hide, Ambush, Jumpscare, Vanish, Stunned. Sight cone + `Physics.Raycast` line of sight, noise/hearing, flashlight attraction, per-ghost special rules (Shadow vanishes under close flashlight, Stalker/Mimic hide and ambush, Mimic voice lure ClientRpc, Phantom/Shadow relocate on vanish). Only the server runs `Update()`; clients receive `NetworkTransform`, `StateValue`, `IsVisible`, `TargetClientId`, and `GhostTypeValue`.
- **Identity synchronization across all 5 players** (`GhostController.GhostTypeValue`, `GhostSpawner.SpawnGhosts`): `GhostTypeValue` is a `NetworkVariable<int>` set on the server after `NetworkObject.Spawn(true)`. On every client `OnValueChanged` (and initial `OnNetworkSpawn`) calls `ApplyGhostType()`, which resolves the definition and rebuilds the procedural rig via `GhostVisuals.ApplyDefinition()`. Unsubscribe happens in `OnNetworkDespawn()`.
- **Procedural 3D ghost rigs** (`Assets/Scripts/Ghosts/GhostVisuals.cs`): real mesh body/shroud/tatters/skull/jaw/glowing eyes/mouth/claws/legs, per-type silhouette (Stalker taller with long arms, Crawler hunched low, Mimic face plate, Phantom halo), transparent URP Lit fade driven by `IsVisible`, bob/arm/head/jumpscare-lunge animation, cheap no-shadow aura light, `ApplyQuality()` hook. Can be replaced by a Blender/GLB rig by setting `BuildOnAwake = false`.
- **Jumpscare feedback** (`Assets/Scripts/Ghosts/JumpscareEffect.cs`): camera shake, red flash, full-screen ghost portrait from `Assets/Art/Ghosts`, triggered by `GameEvents.OnJumpscare` from `GameSessionState.PlayJumpscareClientRpc` for the targeted client only. Positional 3D stinger is played once by `GhostController.TriggerJumpscareVisualClientRpc` (for the victim and nearby players).
- **Host-only spawning** (`Assets/Scripts/Ghosts/GhostSpawner.cs`): respects host-selected 1–5 ghost count and active ghost mask, samples spawn positions onto the runtime-navmeshed level, assigns patrol points and difficulty scaling, broadcasts the haunted-by toast.
- **Runtime prefab registration** (`Assets/Scripts/Ghosts/GhostPrefabFactory.cs`, `Assets/Scripts/Player/PlayerPrefabFactory.cs`, `Assets/Scripts/Network/GameNetworkManager.cs`): when Inspector prefab slots are empty, `RegisterPrefabs()` builds and registers working `NetworkObject` prefabs for ghosts (NetworkTransform server authority + NavMeshAgent + GhostController + GhostVisuals) and players (owner-authoritative NetworkTransform + CharacterController + camera + flashlight + PlayerNetworkState + FirstPersonController + PlayerInteractor + GlobalVoiceChat). `MaxConnections = 4` (host + 4 clients = 5).
- **Door state synchronization and unique door IDs** (`Assets/Scripts/World/LevelBuilder.cs`, `WorldStateNetwork.cs`, `InteractableDoor.cs`): deterministic 50 unique door IDs (0-49); ground-floor locked doors are IDs 1, 2, 3 (ID 1 = 1 key, IDs 2-3 = 2 keys); `WorldStateNetwork.DoorOpenMask` (`ulong` bitmask) replicates open/closed state, server re-verifies key count (`RequiredKeysForDoor`), door leaf + collider rotate only when `WorldStateNetwork.Instance` reports open.

## 2. Fixes Applied During the Phase 4 Audit

1. Replaced Unity 6-deprecated `FindObjectsOfType` / `FindObjectOfType` with `FindObjectsByType<T>(FindObjectsSortMode.None)` / `FindFirstObjectByType<T>`.
2. Removed nonexistent `NavMeshAgent.remainsAtDestination`; arrival now uses `!pathPending && (!hasPath || remainingDistance <= 0.9f)`.
3. Updated `NetworkTransform` field names for NGO 2.2 (`SyncRotAngle*`, `SyncScale*`) and set player `AuthorityMode = Owner` (required because `FirstPersonController` is owner-authoritative).
4. Fixed `GhostController.Perception` scoring bug (`best.Distance` was overwritten instead of a separate `best.Score`).
5. Fixed `GhostTypeValue.OnValueChanged` delegate lifetime (named handler subscribed/unsubscribed in `OnNetworkSpawn`/`OnNetworkDespawn`) and added `Resources.LoadAll<GhostDefinition>("Data/Ghosts")` lookup with defaults fallback.
6. Fixed `TargetClientId` `ulong`→`int` cast to guard against overflow.
7. Converted `GhostSpawner` from an unspawned `NetworkBehaviour` to a server-side `MonoBehaviour` and auto-create it in `GameplayDirector.TryInitialize()` on the server (previously ghosts would never spawn in a fresh scene).
8. Aligned locked-door ID range (1–3) and required key counts between `LevelBuilder`, `InteractableDoor.Prompt`, and `WorldStateNetwork.RequestToggleDoorServerRpc` (previously ID 3 was shown as locked but enforced as unlocked, and ID 0 was enforced as locked while actually open).
9. Removed duplicate jumpscare stinger playback (kept the single positional 3D ClientRpc stinger).
10. Rebuilt `GhostVisuals` with URP-compatible transparent material setup (`_Surface`, `_Blend`, `_SrcBlend`, `_DstBlend`, `_ZWrite`, keywords) and per-type silhouette details.

## 3. Remaining Bugs / Known Limitations

- **Unity-native compilation has NOT been run** because Unity 6 is not installed on this machine. All API checks were done against published Unity 6 / NGO 2.2 docs plus an offline C# 5 stub compiler; real Unity package APIs may still reveal compile errors on import.
- **No multiplayer runtime tests have been performed.** Ghost identity replication, 5-client door sync, navmesh pathing on all floors, jumpscare targeting, and voice relay are statically verified but untested at runtime.
- `GhostVisuals` uses shared cached materials per ghost type; if two ghosts of the exact same type were ever spawned together, their fade would be shared. Current design spawns at most one of each of the five types, so this is not hit.
- Ghosts use procedural primitive meshes, not animated skinned Blender/GLB models. `GhostVisuals` and `GhostController.animator` provide the hooks to swap in authored assets with an Animator controller.
- `GhostController.CanPhaseThroughDoors` and `CanMimicVoice` flags exist; phase-through-doors is not implemented as NavMesh area masking (ghosts currently navigate through open doorways), and the Mimic voice lure currently plays a synthesized `whisper` clip rather than recorded player voice.
- `GhostSpawner.StartDelay = 2.5f` gives clients time to load the gameplay scene; on very slow devices this delay may need increasing.

## 4. Tests Actually Performed

- **Offline C# compilation:** `& 'C:\Users\Asish Koirala\Documents\Default Project\TheLastHouse\Tools\compile_check.ps1'` — final result: `COMPILE OK: 49 scripts checked.` (only stub/unused-field warnings CS0067 and CS0169). This validates syntax and internal type usage against `Tools/UnityStubs.cs`, **not** real Unity assemblies.
- **Static audit:** read and cross-checked `GhostController.cs`, `GhostVisuals.cs`, `GhostSpawner.cs`, `GhostPrefabFactory.cs`, `JumpscareEffect.cs`, `PlayerPrefabFactory.cs`, `GameNetworkManager.cs`, `GameSessionState.cs`, `GameplayDirector.cs`, `WorldStateNetwork.cs`, `LevelBuilder.cs`, `InteractableDoor.cs`, `FirstPersonController.cs`, `GhostDefinition.cs`, and `AudioManager.cs`.
- **Unity installation check:** searched standard install paths, Unity Hub path, and Windows uninstall registry — **Unity 6 / Unity Hub is not installed** on this laptop. Unity package import, Unity Editor compilation, and 5-client runtime testing are therefore outstanding and must be run on a machine with Unity 6 installed.
- **API documentation verification:** checked Unity 6 `Object.FindObjectsByType` / `FindFirstObjectByType`, `NavMeshAgent`, and NGO 2.2 `NetworkTransform` property names against official docs.

## 5. Next Verification Steps (Requires Unity 6)

1. Open `TheLastHouse` in Unity 6 (6000.0.x) and let URP + NGO 2.2.1 + Lobby 1.1 + Relay 1.0.5 import; fix any Unity-only compiler errors.
2. Run a LAN host + 4-client test (`GameNetworkManager.StartLocalHost()` / `StartLocalClient()`), select 1–5 ghosts, and verify on every client that each ghost's silhouette, color, and state match the host's selection.
3. Toggle doors 0-49 and confirm open/closed state and colliders match on all 5 clients; verify locked doors 1-3 reject players below the required key count.
4. Trigger a jumpscare and confirm only the targeted player gets the full-screen overlay while nearby players hear the 3D stinger.
5. Verify global voice chat, key/fuse pickups, fuse box, and team escape gate with all 5 clients.
