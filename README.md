# VRC Escalator Exam

Visual-first VRChat escalator test system built with UdonSharp.

This project separates the moving escalator illusion from the physical floor:

- visible steps loop along a server-time-based path;
- player collision stays on static floor geometry;
- local player carry is applied with `SetVelocity` inside a trigger volume;
- no `TeleportTo`, station, or `VRCObjectSync` is required for the escalator motion.

The goal is a natural-looking escalator that avoids the usual moving-collider problems in VRChat worlds.

## Contents

```text
Assets/EscalatorTestSystem/
  Scripts/
    EscalatorVisualController.cs
    EscalatorPassengerCarrier.cs
    EscalatorDebugPanel.cs
  Editor/
    EscalatorTestSceneSetup.cs
Documentation/
  SETUP_KR.md
  TEST_CHECKLIST_KR.md
  IMPLEMENTATION_NOTES_KR.md
```

## Requirements

- Unity project for VRChat worlds
- VRChat SDK3 Worlds
- UdonSharp

## Quick Start

1. Copy `Assets/EscalatorTestSystem` into a Unity VRChat world project.
2. Open the default world scene.
3. Run `Tools > Escalator Test > Setup Basic Escalator`.
4. If the tool creates UdonSharp program assets and asks for another pass, let Unity import/compile and run the menu item again.
5. Enter play mode or ClientSim and test the carry volume.

## Notes

The visual steps are intentionally collider-free. Static floor colliders handle player grounding, while `EscalatorPassengerCarrier` adds and removes only the escalator's velocity contribution. This keeps the ride stable and makes late joiners see the same step phase because visuals are computed from server time.

See the Korean documents in `Documentation/` for setup details, implementation notes, and test checklist.
