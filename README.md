# A Sky Duet

A 2D infinite flyer game built with Unity, featuring procedural generation, resource management mechanics, and a progression system.

## About the Game

**A Sky Duet** is a mobile arcade game where players pilot a plane through an endless, perilous sky. The goal is to survive as long as possible while dodging enemies, navigating through thunderstorms, and managing your engine's temperature.

## Key Mechanics

*   **Flight Control**: Physics-based flight mechanics where players control altitude and thrust.
*   **Overheat System**: Continuous flying increases engine heat. Players must manage their thrust to prevent the engine from overheating and stalling.
*   **Dynamic Obstacles**:
    *   **Enemy Bots**: AI-controlled drones that track and intercept the player.
    *   **Environmental Hazards**: Thunder clouds and mountain ranges that require precise maneuvering.
*   **Shop & Progression**: Earn currency during runs to unlock new planes with different stats (speed, cooling efficiency, handling).
*   **Achievements**: A built-in achievement system to track milestones and specific challenges.
*   **Haptics**: Immersive feedback for collisions and engine overheat warnings (iOS/Android).

## Tech Stack

*   **Engine**: Unity 6 (2D)
*   **Language**: C#
*   **Architecture**: Dependency Injection via **Zenject** regarding SOLID principles.
*   **Input**: Key bindings and touch controls via custom Input Service.
*   **Performance**:
    *   Object Pooling for efficient spawning of clouds, enemies, and projectiles.
    *   Optimized parallax scrolling for background layers.
*   **Tools & Libraries**:
    *   **Zenject**: For Dependency Injection and scene context management.
    *   **Beebyte Obfuscator**: For code security.
    *   **Adaptive Performance**: For mobile device optimization.

## Getting Started

1.  Clone the repository.
2.  Open the project in Unity (refer to `ProjectSettings/ProjectVersion.txt` for the exact version).
3.  Open the main scene in `Assets/Scenes`.
4.  Press Play to start the simulation.

## License

This project is proprietary.
