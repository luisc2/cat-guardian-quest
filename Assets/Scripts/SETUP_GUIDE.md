# CatKeeper — Unity Scene Setup Guide

## Project Requirements
- Unity 2022.3 LTS or newer
- Universal Render Pipeline (URP) recommended
- Android Build Support installed

---

## 1. Scene Hierarchy

```
📁 Scene: CatKeeper_Arena
├── 🎮 GameManager              (GameManager.cs)
├── 🌍 Environment
│   ├── Ground                  (Plane, scale 30x1x30)
│   ├── Walls (x4)              (Cubes, BoxCollider)
│   └── DirectionalLight
│
├── 👤 Player                   (Tag: "Player")
│   ├── PlayerController.cs
│   ├── ShootingSystem.cs
│   ├── CharacterController     (R:0.4, H:1.8)
│   └── 📷 MainCamera
│       └── (catHoldAnchor — empty Transform, offset bottom-left)
│
├── 🐱 WorldCat [PREFAB]
│   ├── MeshRenderer            (cute cube or imported cat mesh)
│   ├── CatPickup.cs
│   └── SphereCollider (trigger)
│
├── 👺 Enemy [PREFAB]
│   ├── EnemyAI.cs
│   ├── EnemyLifecycle.cs
│   ├── CharacterController
│   └── MeshRenderer            (capsule, dark material)
│
├── 🎰 EnemySpawner             (EnemySpawner.cs)
│
└── 🖥️ Canvas (Screen Space Overlay)
    ├── MobileInputManager.cs
    ├── JoystickBackground      (Image, circle, left side)
    │   └── JoystickKnob        (Image, smaller circle)
    ├── ShootButton             (Button, right side)
    ├── DropCatButton           (Button, right side)
    ├── CatHeldUI               (Image — cat icon shown when held)
    ├── AlertPanel              (Image, red tint, full screen, α=0)
    │   └── CatAlertUI.cs
    └── GameOverPanel           (hidden by default)
        └── RetryButton
```

---

## 2. Component Setup

### Player
1. Add `CharacterController` (radius 0.4, height 1.8)
2. Add `PlayerController.cs` — assign `cameraTransform` = MainCamera
3. Add `ShootingSystem.cs`
   - `enemyLayer` = Layer "Enemy"
   - `cameraTransform` = MainCamera
   - `catSystem` = GameManager object's CatSystem
4. Tag the Player object as **"Player"**

### Cat System
- Add `CatSystem.cs` to the Player (or a dedicated object)
- `catWorldPrefab` = WorldCat prefab
- `catHoldAnchor` = empty child of MainCamera (position: 0.3, -0.3, 0.5)
- `catHeldUI` = the cat icon Image in Canvas

### Enemy Prefab
1. Capsule mesh + dark material
2. Add `CharacterController` (radius 0.3, height 1.8)
3. Add `EnemyAI.cs` — no manual refs needed (auto-finds at Awake)
4. Add `EnemyLifecycle.cs`
5. Assign to Layer **"Enemy"**

### WorldCat Prefab
1. Small cube (scale 0.3) + cute material
2. Add `CatPickup.cs`
3. Ensure `SphereCollider` is set to **trigger**

### Canvas / Mobile Input
1. Add `MobileInputManager.cs` to Canvas
2. Wire `playerController`, `shootingSystem`, `catSystem`
3. Wire `joystickBackground` and `joystickKnob` RectTransforms
4. **ShootButton OnClick** → `MobileInputManager.OnShootButtonPressed()`
5. **DropCatButton OnClick** → `MobileInputManager.OnDropCatButtonPressed()`

### EnemySpawner
- Assign `enemyPrefab`
- Set `spawnRadius` = 14 (just inside walls)
- Set `maxActiveEnemies` = 5 (increase later)

---

## 3. Layer Setup
Go to **Edit > Project Settings > Tags and Layers**:
- Layer 8: `Enemy`
- Set `enemyLayer` mask in ShootingSystem to `Enemy`

---

## 4. Physics Settings
**Edit > Project Settings > Physics**:
- Disable Enemy-Enemy collision in Layer Collision Matrix (reduces CPU)
- Keep Player-Enemy collision ON

---

## 5. Build Settings (Android)
- **Player Settings > Other Settings**:
  - Scripting Backend: IL2CPP
  - Target Architecture: ARM64
  - Graphics API: OpenGLES3
- **Quality Settings**: Use "Low" or custom with shadows OFF for MVP

---

## 6. Quick Playtest Checklist
- [ ] Player moves with WASD (editor) / joystick (mobile)
- [ ] Right-click drag rotates camera (editor)
- [ ] Space = shoot, F = drop cat (editor)
- [ ] Enemy spawns and walks toward player
- [ ] Drop cat → enemy redirects to cat
- [ ] Shoot enemy carrying cat → cat drops, walk over to reclaim
- [ ] Enemy escaping past radius → Game Over panel appears

---

## 7. Expansion Points
These are clean hooks for future features:

| Feature | Where to hook |
|---|---|
| Sound | `audioSource` fields in ShootingSystem + CatSystem events |
| Animations | EnemyAI state changes |
| Wave system | EnemySpawner.SpawnLoop |
| Cat health | Add `catHealth` int to CatSystem |
| Score | Subscribe to `OnCatStateChanged` in a ScoreManager |
| Weapon types | Extend ShootingSystem with a weapon slot |
| Nav mesh | Replace MoveToward() in EnemyAI with NavMeshAgent |
