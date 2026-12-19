# CCT382: Nightfall at the Carriage

Defend your carriage from monsters through three nights. Between nights, return to town to buy upgrades from the sheriff, then ride, shoot and survive. Can you hold the carriage through the boss on Night 3?

## Controls

* WASD for basic movement
* [SPACE] to jump (confirm in Input Actions)
* [SHIFT] to sprint
* V to dodge roll
* Right Click - Hold to aim (zooms the camera)
* Left Click - Fire while aiming
* R to reload
* H to summon or dismount the horse (unlimited ammo while riding)
* E to talk to the sheriff or board the carriage
* Esc to pause

## Mechanics

### Aim
Hold right click to aim. The camera zooms in and the cowboy raises his revolver. You can only fire while aiming.

<img src="Gifs/PlayerAim.gif" width="500" alt="Player aiming">

### Shoot
Left click while aiming to fire. Six rounds per magazine, so reload with R, or let it auto-reload when empty. Bullets are real projectiles, and shot, reload and hit sounds vary in clip, pitch and volume. Each shot has a muzzle flash and a light. Targets flash and dissolve when destroyed.

<img src="Gifs/PlayerShoot.gif" width="500" alt="Player shooting">

### Dodge Roll
Press Q to roll in the direction you are moving. You cannot be hurt during the first moments of the roll, so use it to escape monsters that get too close.

<img src="Gifs/PlayerRoll.gif" width="500" alt="Player rolling">

### Horse
Press H to summon a horse. It makes you much faster and gives you unlimited ammo with no reloading, but only for a limited time, followed by a cooldown. The Horse Ability Duration upgrade makes it last longer.

Walking:

<img src="Gifs/HorseWalk.gif" width="500" alt="Horse walking">

Hold Shift to gallop:

<img src="Gifs/HorseRun.gif" width="500" alt="Horse galloping">

### Nights and Upgrades
You start with $100 and earn $100 per night. The sheriff sells three one-time upgrades for $100 each: Gun Damage, Carriage Durability and Horse Ability Duration. Walk to the carriage and press E to start the next night.

### Enemies
Monsters start hunting you when they spot you or when you shoot them. A yellow **?** means a monster is alert, and a red **!** means it has found you. Break line of sight behind cover and they investigate your last known position, then go back to patrolling. Some monsters ignore you completely and attack the carriage instead, and the Night 3 boss is one of them. Night 1 has 10 monsters, Night 2 has 15, and Night 3 has 20 plus the boss. Protect the carriage, because if its health bar reaches zero, you lose the night.

## Architecture
Unity 6 is the game's engine

### How things are structured
* Data driven: tunable revolver numbers live in a ScriptableObject (`RevolverData`) in the Data folder. Upgrades are multipliers, so the asset is never changed at runtime.
* Event channels: systems talk through ScriptableObject event assets (Data/). The revolver raises an event, and sounds, muzzle flash and the HUD listen for it.

### Player
`CharacterAnimationInput` is the controller, built on a CharacterController. It handles walking, sprinting, crouching, jumping and the dodge roll. `Revolver` handles aiming, shooting, reloading and the zoom. `HorseMount` and `HorseRider` handle the horse. `PlayerHealth` tracks health and its bar.

### Enemies
`EnemyAI` is the shared logic for every monster: a state machine (patrol, alert, investigate, chase, attack) with a circular detection radius and a line-of-sight raycast. Each monster has a goal, either Player or Base. Base monsters ignore you and attack the carriage. They move on a baked NavMesh.

### Game flow
`GameSession` stores money, the current night and the owned upgrades across scenes. `NightManager` spawns the monsters from configurable spawn points. When every monster has spawned and died, it pays the reward and returns to town. After Night 3 it shows the victory screen. If the carriage or the player is destroyed, it goes to the game over screen. `SceneFader` fades between scenes.

## How to run
Download the ManuelCaputo_FinalPortfolio.zip file and extract it, then run the executable file to run the game.
