# STRANDED — Unity 6 Starter Scripts
## Setup Instructions

### Required Unity Packages (install via Package Manager)
- **Netcode for GameObjects** — com.unity.netcode.gameobjects
- **Unity Gaming Services** — com.unity.services.core
- **Cinemachine** — com.unity.cinemachine
- **TextMeshPro** — com.unity.textmeshpro
- **AI Navigation (NavMesh)** — com.unity.ai.navigation

### Render Pipeline
Use **Universal Render Pipeline (URP)**. Create a URP Asset and assign it in Project Settings → Graphics.

---

## Script Overview

### Player/
| Script | Purpose |
|--------|---------|
| `PlayerController.cs` | Movement, camera, survival stat drain, damage, death, respawn |
| `ScientistClass.cs` | ScriptableObject — defines per-class bonuses (Pilot, Biologist, Engineer, Combat) |
| `BiomeZone.cs` | Trigger zone — applies radiation, oxygen drain, ambient audio per biome |

### Inventory/
| Script | Purpose |
|--------|---------|
| `SurvivalInventory.cs` | Network-synced item slots, add/use/remove |
| `ItemData.cs` | ScriptableObject — item stats and on-use effects |
| `CraftingSystem.cs` | Recipe crafting with time and class speed bonus |

### AI/
| Script | Purpose |
|--------|---------|
| `CreatureAI.cs` | Full state machine: Idle, Wander, Detect, Chase, Attack, Flee, Taming, Tamed |
| `LootTable.cs` | ScriptableObject — creature drop table with chances |
| `CompanionAbility.cs` | ScriptableObject — tamed creature special ability |
| `CreatureCompanionManager.cs` | Tracks all tamed companions, crew-wide commands |
| `ResourceHighlight.cs` | Highlights resource nodes (used by Skitterling ability) |

### Ship/
| Script | Purpose |
|--------|---------|
| `ShipManager.cs` | 5-stage rebuild, network-synced progress, story event triggers |
| `StoryEventManager.cs` | Triggers narrative events by ID, drives Act 1–4 progression |

### Network/
| Script | Purpose |
|--------|---------|
| `NetworkGameManager.cs` | Lobby, player spawn, class selection, ending vote system |
| `ARIACompanion.cs` | AI ship companion — contextual hints, disconnected player proxy |

### UI/
| Script | Purpose |
|--------|---------|
| `UIManager.cs` | Central HUD, ARIA messages, narrative text, death/ending screens |
| `TamingUI.cs` | Wrapper so CreatureAI can reach UIManager taming methods |
| `AmbientAudioManager.cs` | Crossfades ambient audio between biomes |

---

## Scene Setup Checklist

1. **Create a NetworkManager** GameObject → add `NetworkManager` component → assign `PlayerController` prefab
2. **Add `NetworkGameManager`** to a persistent GameObject
3. **Add `ShipManager`** to the ship wreck prop — assign 5 stage visual children
4. **Add `StoryEventManager`** — wire up Unity Events for each story beat
5. **Add `UIManager`** to a DontDestroyOnLoad Canvas
6. **Add `ARIACompanion`** to a persistent GameObject
7. **Add `ItemDatabase`** to a persistent GameObject — assign all ItemData assets
8. **Add `BiomeZone`** trigger colliders around each biome region
9. **Tag players** with Layer "Player", creatures with Layer "Creature", resources with Layer "Resource"
10. **Bake NavMesh** for each scene (AI Navigation window)

---

## ScriptableObject Assets to Create

In `Assets/_Game/ScriptableObjects/`:
- **4x ScientistClass** — one per class type
- **Items/** — one ItemData per item (debris, food, ore, glands, etc.)
- **LootTables/** — one per creature type
- **CompanionAbilities/** — Glider-Fin, Skitterling, etc.
- **Recipes/** — add to CraftingSystem in Inspector

---

## Multiplayer Quick Start

```csharp
// Host a game
NetworkGameManager.Instance.StartHost();

// Join as client (with Unity Relay join code)
NetworkGameManager.Instance.StartClient("JOIN-CODE");

// Single player
NetworkGameManager.Instance.StartSinglePlayer();
```

---

## Creature Setup (CreatureAI)

1. Add `NavMeshAgent` + `CreatureAI` to creature prefab
2. Set `creatureType` (Hostile / Neutral / Tameable / Companion / Boss)
3. For tameable creatures: check `isTameable`, set `trustRequired`, add `preferredFoodIds`
4. Assign a `LootTable` ScriptableObject
5. Add `Animator` with parameters: `Speed` (float), `Attack` (trigger), `Die` (trigger)
6. Add creature to the NavMesh-baked scene

Good luck building STRANDED! 🚀
