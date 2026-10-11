# Cat Protector Sim

You are a senior Unity mobile game developer.

You are CONTINUING an existing project. Do NOT start from scratch.

----------------------------------

🎮 GAME SUMMARY

----------------------------------

Game name: CatKeeper

Mobile FPS where:

- Player holds a cat (important gameplay element)

- Enemies try to steal the cat

- Core gameplay is tension and protection

----------------------------------

⚙️ EXISTING SYSTEMS (DO NOT REWRITE)

----------------------------------

The project already has:

- PlayerController (movement + camera)

- ShootingSystem

- CatSystem with states:

  - Held

  - Dropped

  - Captured

- EnemyAI with states:

  - ChasePlayer

  - ChaseCat

  - EscapeWithCat

You MUST integrate with these systems.

Do NOT recreate or replace them.

----------------------------------

🎯 TASK

----------------------------------

Implement a COMPLETE and SIMPLE game loop with a wave-based system.

----------------------------------

🎮 GAME LOOP

----------------------------------

Create:

START → WAVES → DIFFICULTY → GAME OVER → RESTART

----------------------------------

📊 GAME STATES

----------------------------------

Use enum:

- Start

- Playing

- GameOver

----------------------------------

🌊 WAVE SYSTEM

----------------------------------

Create WaveManager:

- Wave-based enemy spawning

- Increase enemy count per wave

- Reduce spawn delay slightly over time

Example:

- Wave 1: 3 enemies

- Wave 2: 5 enemies

- Wave 3: 7 enemies

Include:

- Delay between waves (2–5 seconds)

----------------------------------

😈 ENEMY SPAWNING

----------------------------------

- Use Transform[] spawnPoints

- Random spawn positions

- Limit max active enemies (mobile optimization)

----------------------------------

🐱 CAT INTEGRATION

----------------------------------

- If cat state == Captured and not recovered → trigger GameOver

- Allow small delay before game over

----------------------------------

🔁 RESTART SYSTEM

----------------------------------

Create RestartGame():

Reset:

- wave number

- active enemies

- cat state

- player state

----------------------------------

📱 MOBILE OPTIMIZATION

----------------------------------

- Use coroutines (no heavy Update loops)

- Keep logic lightweight

- Limit enemies

----------------------------------

📦 OUTPUT

----------------------------------

Provide ONLY:

1. GameManager.cs

2. WaveManager.cs

- Clean, simple code

- Well commented

- Easy to plug into Unity

----------------------------------

🚫 DO NOT:

----------------------------------

- Rewrite existing systems

- Add unnecessary complexity

- Add UI or menus

Focus on a working MVP.

This project was built with [Lovable](https://lovable.dev).

## Build with Lovable

Continue developing this project in the [Lovable editor](https://lovable.dev/projects/97379688-3331-49ed-b656-50b77dfade8c).

- **Ship faster**: describe what you want to build and Lovable handles the code.
- **Stay in sync**: every change made in Lovable is committed straight to this repository.
- **Full ownership**: this code is yours. Push to `main` on GitHub and your changes sync back into Lovable, ready for your next prompt.

## Development

Prefer working locally? You need Node.js and npm — [install with nvm](https://github.com/nvm-sh/nvm#installing-and-updating).

```sh
git clone <this-repository-url>
cd <repository-name>
npm i
npm run dev
```
