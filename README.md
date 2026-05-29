# STARFALL: LOST WORLD — Unity Scripts

Complete Unity 6 script package for the STARFALL: LOST WORLD survival co-op game.

---

## Required Unity Packages

Install via **Window → Package Manager**:

| Package | ID |
|---|---|
| Netcode for GameObjects | com.unity.netcode.gameobjects |
| Unity Gaming Services | com.unity.services.core |
| Cinemachine | com.unity.cinemachine |
| TextMeshPro | com.unity.textmeshpro |
| AI Navigation (NavMesh) | com.unity.ai.navigation |

**Render Pipeline**: Use **Universal Render Pipeline (URP)**.

---

## Folder Structure

```
Assets/
├── Scripts/
│   ├── Player/
│   │   ├── PlayerController.cs
│   │   ├── ScientistClass.cs
│   │   └── ClassSelector.cs
│   ├── AI/
│   │   ├── CreatureAI.cs
│   │   ├── LootTable.cs       (+ LootPickup, CompanionAbility, ResourceHighlight)
│   │   ├── ARIACompanion.cs
│   │   └── CompanionManager.cs
│   ├── Building/
│   │   └── BuildingSystem.cs  (+ PlacedStructure)
│   ├── Crafting/
│   │   └── CraftingSystem.cs
│   ├── Items/
│   │   ├── ItemData.cs
│   │   └── SurvivalInventory.cs (+ ItemDatabase)
│   ├── Multiplayer/
│   │   └── NetworkGameManager.cs
│   ├── Story/
│   │   ├── ShipManager.cs
│   │   └── StoryEventManager.cs
│   ├── UI/
│   │   ├── UIManager.cs
│   │   └── TamingUI.cs
│   ├── Vehicles/
│   │   └── VehicleController.cs
│   └── World/
│       ├── BiomeZone.cs
│       ├── WeatherSystem.cs
│       └── AmbientAudioManager.cs
```

---

## Scene Setup Checklist

### 1. NetworkManager GameObject
- Add `NetworkManager` component
- Assign `PlayerController` prefab to **Player Prefab** field
- Set transport to **UnityTransport**

### 2. Persistent GameObjects (DontDestroyOnLoad)
- `NetworkGameManager` — assign spawn points + player prefab
- `ItemDatabase` — assign all ItemData ScriptableObjects
- `UIManager` — Canvas with all HUD references wired
- `ARIACompanion` — assign AudioSource and hint clips
- `CreatureCompanionManager`
- `WeatherSystem`
- `AmbientAudioManager`
- `TamingUI`

### 3. Player Prefab
Components: `PlayerController`, `ClassSelector`, `SurvivalInventory`, `CraftingSystem`, `BuildingSystem`, `NetworkObject`
- Assign `allClasses` array on `ClassSelector` (create 4 ScientistClass SOs)
- Assign `virtualCamera` (Cinemachine) and `cameraFollowTarget`
- Set `respawnPoint`

### 4. Creature Prefabs
Components: `NavMeshAgent`, `CreatureAI`, `Animator`, `NetworkObject`
- Set `creatureType`, `isTameable`, `trustRequired`, `preferredFoodIds`
- Assign a `LootTable` ScriptableObject
- Animator parameters: `Speed` (float), `Attack` (trigger), `Die` (trigger), `Tamed` (trigger)

### 5. Biome Zones
- Add `BiomeZone` to trigger colliders around each region
- Configure hazard flags and audio clips per biome

### 6. Ship Wreck
- Add `ShipManager` to the wreck prop
- Assign 5 stage visual child GameObjects
- Assign `StoryEventManager`
- Wire Unity Events for each story beat on `StoryEventManager`

### 7. NavMesh
- Bake NavMesh for each scene (Window → AI → Navigation)

---

## ScriptableObjects to Create

In `Assets/_Game/ScriptableObjects/`:

| Type | Count | Notes |
|---|---|---|
| `ScientistClass` | 4 | Pilot, Biologist, Engineer, Combat |
| `ItemData` | 20+ | Tools, weapons, food, resources, utility |
| `CraftingRecipe` | 15+ | All craftable items |
| `LootTable` | 1 per creature type | |
| `CompanionAbility` | 4+ | GliderFin, ResourceHighlight, etc. |

---

## Multiplayer Quick Start

```csharp
// Host a game
NetworkGameManager.Instance.StartHost();

// Join as client (relay join code optional)
NetworkGameManager.Instance.StartClient("JOIN-CODE");

// Single player
NetworkGameManager.Instance.StartSinglePlayer();
```

---

## Creature Setup

1. Add `NavMeshAgent` + `CreatureAI` to creature prefab
2. Set `creatureType` (Hostile / Neutral / Tameable / Boss)
3. For tameable: check `isTameable`, set `trustRequired`, add `preferredFoodIds`
4. Assign `LootTable`
5. Add `Animator` with `Speed`, `Attack`, `Die`, `Tamed` parameters

---

## Ending Choices

Vote is triggered after ship is fully repaired (Stage 4):

| Vote | Ending |
|---|---|
| 0 | **Escape** — flee the planet |
| 1 | **Colonize** — claim the world |
| 2 | **Ally** — join the alien civilization |

---

## Biomes

| Biome | Hazard |
|---|---|
| Glow Jungle | Dangerous spores, flying predators |
| Crystal Desert | Sand worms, extreme heat |
| Frozen Moonlands | Blizzards, frost damage |
| Acid Swamps | Toxic water, acid damage |
| The Core | Radiation, final boss |

Good luck building STARFALL: LOST WORLD! 🚀
