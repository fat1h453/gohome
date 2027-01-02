---
tags:
  - dokumentation
  - go-home
beschreibung: Einstieg
---

Where Is Home
Unity source and German implementation plans · 29 December 2026

All documents are in the folder mds, which is also an Obsidian vault.
Start with [[CLAUDE]]. The Unity source includes all four chapters.
Open Unity/ with Unity 6000.3.10f1 and load Assets/Scenes/Lumen.unity.
Press P during play. Use the side arrows to reach Story shortcuts.
The 18 shortcuts replace your current test state. Only the green button
next to the wreck writes game progress. Tuning has separate save controls.

The search field at the top of the P menu filters all pages while it has
text: controls, buttons and game texts. Press Ctrl+F or click it. On a
controller select it, A types and X clears. [[Debugmenu]] describes every
page, control, button and text in German.

A new game starts inside the belly of a capsule robot. After Start expedition
it closes its hatch, calls the plane with the button on its forearm, salutes
and lies down on the roof as an extra engine. Any button skips this. On the
character screen it turns the figure with a clicking gear wheel, punches the red
button on its head the moment you change something and follows the mouse with its head. Two parts survive the crash: its left arm is
the arm with the save button, its head is the save terminal. The outfit is
brand new on this screen and torn after the crash, the face is clean here and
scarred and dirty afterwards. Tuning pages: Character (face), Traveler Outfit
and Robot Stage to Robot Crash.

The new story has 503 additional tuning controls. During play, follow
the broken mast on the compass to the third desert ledge. Bring the turtle
shield to the lava slide. Jump onto the bulge in the snake and wait for
pickup under open sky. At the castle walk up to the queen on her throne.

An earlier plan with 20 requests is in the source: wreck fire,
animals around the wreck, dragon pickup and stable flight view, the gorilla
planet scenes, UFO, firefly terminal, diamond, turtle shield, dragonfly,
flight camera, cell flight and the car planet. 135 more tuning controls
belong to them, starting with the page Wreck and Flight.

In the friendly jungle, stand still for a few seconds and parrots land on you,
joined by fireflies at night. Walking and crouching keeps them there, anything
else sends them off. The resolution on the Graphics page is now a drop-down
list. Both are in Game-Build; the fix for the dark picture after a resolution
change is untested.

Newest, not yet run in Unity: the Inuit is a penguin in the usual clothes and
waddles, the beak moves while talking. The motorbike has real weight, grip, suspension and
ballistic jumps: RT or W throttle, LT or S brake, left stick or A and D lean.
Hold a sharp turn at speed to drift. Once unlocked, jump with A or Space.
After a loss, magnet robots return everyone to the grid for a new countdown.
After winning, jump the barrier back into town. The knight planet has gentle hills. The character screen
uses pictures, offers five beard types and lets you pick any colour from a colour
wheel; the robot mixes it from red, green and blue. The lever on the robot's
shoulder starts the expedition. A rooster crows at dawn in every biome. Tuning
pages: Bike Physics, Penguin, Rooster, Robot Lever, Color Mix, Editor Icons.

Three new residents live at the castle on the knight planet: a frog bard with
a lute in the courtyard, a badger blacksmith beside the throne hall and a snail
that carries a small castle across the meadow. The fishing rod breaks after the
boulder has been flung away. Fireflies carry the inventor's terminal, red and
green ones mark the missing and delivered parts.

The ice cell flight, the crane rescue and the dragon flight are staged like a
film: cuts, film bars, short slow motion, facial expressions, voices and new
music. On its way the cell passes nebulae, traffic, comets and dragons and
bounces off eleven different obstacles. Everything is adjustable on the debug
pages Cinema, Cell Physics and Living Space.

The current request is [[KI-PLAN]]. Each of its eleven items has its own
section in that file, which names its execution model (Sonnet for logic, Opus for
models) and its acceptance check on the Steam Deck. The Android build is left
out. The previous request is summarized at the end of the plan.

Items 01 to 03 and 09 are in the source but not yet checked in Unity: a floating
cook pot beside the igloo with two striking flints, a suction dial for the option
sliders with typed number entry (Y on a controller), and two fixes (dark screen
after changing the resolution, turtle shield against desert heat).

Items 06 to 08, 10 and 11 are in the source, the build and pass their editor
checks: the robot backflips onto the plane, the kangaroo hops on pogo sticks and
boxes trees once it has lost its rope, the debug pages are grouped, and a rusty
motorbike takes you over the scrapyard fence onto a highway to a glittering city.
Steam Deck checks are still open.

Before that: after landing on their heads the
character and the Inuit stand up and rub their heads. From then on you walk
freely through a fenced scrapyard full of car wrecks and steam. The Inuit
follows you and a sad western guitar plays. He also fights wolves at his
igloo whenever he is awake. The turtle shield is made of metal and flashes
green when it blocks. The castle has new coronation music. Tuning pages:
Yard Fence, Yard Scrap, Yard Steam, Yard Wake, Yard Play, plus new controls on
Inuit, Knights, Terminal, Turtle Shield and Living Cars.

Before that: a kangaroo in the jungle skips with the
rope you need for the grapple. It kicks anyone it notices. Sneak up from
behind and punch it once. The giant snail also attacks in reverse and runs
over animals. The pause menu is now a hologram that the backpack projects
into the map in the camera's viewing direction when opened. The character taps, swipes and pinches it with one hand. The
Graphics page has a monitor selection. Tuning pages: Kangaroo, Kangaroo Rope,
Snail Reverse, Menu Hologram, Menu Touch, Monitors.

Earlier came the redesign of the whole map: ground of
all biomes, plants, rocks, world items, buildings, castle, reef and gorilla
planet have new models (tuning page World Models). Layout, seeds and collision
are unchanged. Not all checks were repeated, see [[BUGFIXES]].

Earlier requests, also in the source:
Cell flight: war music while the fox king casts his spell, trumpets,
explosions and burning sounds during the cell flight (page Cell Sound), the
player sits upside down in the UFO seat (page UFO and Igloo) and lies
completely inside a closed net (page Net and Cross).
Characters and animals: the character punches the die without moving from the platform
for a random look (page Die Punch, X
on a controller, R on a keyboard), all animals have new models, feet no longer
stick to the ground when walking or crouching and steering keeps the Jump
Boost spin going (page Footwork).
Car planet: new models for all vehicles on the car planet, the crane
truck has eyes, parked vehicles never overlap. After the crash landing the
crane pulls the bent cell out of the crater, a damaged tow car shoots its hook
and rips the door off, the crane turns the cell upside down and both
passengers land on their heads (pages Crane Rescue, Tow Hook, Head Landing).
Sky: a slowly turning Earth stands on the horizon, with more stars, shooting
stars, ships, planes, UFOs, probes, capsules and contrails. After the crash the
traveler looks at the Earth and reaches for it (page Sky).

[[BESTAND]] maps the existing systems. [[ENTWICKLER]] covers integration,
tuning and persistence. [[BUGFIXES]] lists pending acceptance tests.
[[RUECKFRAGEN]] records assumptions. [[POTENZIELLE-PROBLEME]] covers risks.
[[VORSCHLAEGE]] contains optional staging ideas.

To play on Windows start Game-Build/Fernlicht.exe. On Steam Deck add it as a
non-Steam game and run it with Proton. The target is 1280 x 800 at 60 fps
with full controller support. A test on real hardware is still pending.

Tools/build_voyage.py generates VoyageModels.bytes and the sounds of the
journey. Blender/build_heroes.py generates HeroModels.bytes: the player,
the capsule robot and the save terminal. Blender/build_creatures.py and the
other build scripts share beast_forms.py for the animals.
Blender/build_vehicles.py generates VehicleModels.bytes for the car planet,
Blender/build_scrapyard.py ScrapyardModels.bytes for the scrapyard.
Blender/build_court_models.py CourtModels.bytes: frog bard, badger smith, castle snail.
Blender/build_glow_bug.py BugModels.bytes: firefly at the inventor's terminal.
Blender/build_world.py generates WorldModels.bytes for the map,
Blender/build_kangaroo.py KangarooModels.bytes and Blender/build_menu_touch.py
TouchModels.bytes (hand and monitor of the pause menu). Tools/pack_windows.py refreshes
Game-Build without the Unity editor by compiling the scripts and adding
the new resources to the existing player. Use Unity-Windows-Build.cmd for a regular Unity build.
The legacy Blender export scripts may reference the omitted browser game.

[[BUGFIXES]] lists the checks that were run and those still pending.
Run FernGear.CheckPlanAlone, FernGear.CheckCapsuleAlone,
FernGear.CheckCellAlone, FernGear.CheckGaitAlone,
FernGear.CheckRescueAlone and FernGear.CheckVoyageAlone in separate
batchmode editor sessions. See [[ENTWICKLER]] for the other checks.

## Update 08–09 · 1 January 2027

Open **Pause → Graphics → Advanced graphics** for eight settings saved on this device. See [[Debugmenu]] for defaults and [[BUGFIXES]] for checks still pending. [[BESTAND]] covers the rooftop party, the robot shielding the passenger and the landing of the save arm and terminal. [[ENTWICKLER]] maps the changes to the shaders, Blender generators and Unity scripts.
