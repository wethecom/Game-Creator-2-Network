# GC2 FishNet

Multiplayer networking for **Game Creator 2** using **FishNet 4.6+**

## What is this?

A networking layer that syncs Game Creator 2 components across the network. Add multiplayer to your GC2 game.

## Synced Components

- **Characters** - Movement and animations
- **Variables** - Local and global variables
- **Bags** - Inventory items
- **Quests** - Quest progress

## Triggers

- **Environmental Triggers** - No networking needed (doors, pickups, etc.)
- **Character Input** - Requires network helper to sync across clients

All player input that affects gameplay needs to go through a network helper to ensure it syncs properly.

## Requirements

- Unity 2022.3+
- [Game Creator 2](https://assetstore.unity.com/packages/tools/game-toolkits/game-creator-2-203069)
- [FishNet 4.6+](https://assetstore.unity.com/packages/tools/network/fishnet-networking-evolved-207815)

## Setup

1. Import Game Creator 2
2. Import FishNet
3. Import this package into `Assets/Plugins/` folder
4. Add the PVP scene to your build

> **Important:** Files must be in the `Plugins` folder for proper compilation order.

## License

MIT
