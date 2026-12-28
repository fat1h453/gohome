GO HOME / FERNLICHT
Unity source and German implementation plans · 28 December 2026

Start with CLAUDE.md. The Unity source includes all four chapters.
Open Unity/ with Unity 6000.3.10f1 and load Assets/Scenes/Lumen.unity.
Press P during play. Use the side arrows to reach Story shortcuts.
The 16 shortcuts replace your current test state. Only the green button
next to the wreck writes game progress. Tuning has separate save controls.

The search field at the top of the P menu filters all pages while it has
text: controls, buttons and game texts. Press Ctrl+F or click it. On a
controller select it, A types and X clears. Debugmenu.md describes every
page, control, button and text in German.

A new game starts inside the belly of a capsule robot. After Start expedition
it closes its hatch, calls the plane with the button on its forearm and rides
along. Any button skips this. Only its left arm survives the crash: that is
the arm with the save button. Tuning page: Capsule Robot.

The new story has 503 additional tuning controls. During play, follow
the broken mast on the compass to the third desert ledge. Bring the turtle
shield to the lava slide. Jump onto the bulge in the snake and wait for
pickup under open sky. At the castle walk up to the queen on her throne.

KI-PLAN.md lists the 20 requests that are now in the source: wreck fire,
animals around the wreck, dragon pickup and stable flight view, the gorilla
planet scenes, UFO, butterfly terminal, diamond, turtle shield, dragonfly,
flight camera, cell flight and the car planet. 135 more tuning controls
belong to them, starting with the page Wreck and Flight.

BESTAND.md maps the existing systems. ENTWICKLER.md covers integration,
tuning and persistence. BUGFIXES.md lists pending acceptance tests.
RUECKFRAGEN.md records assumptions. POTENZIELLE-PROBLEME.md covers risks.
VORSCHLAEGE.md contains optional staging ideas.

To play on Windows start Game-Build/Fernlicht.exe. On Steam Deck add it as a
non-Steam game and run it with Proton. The target is 1280 x 800 at 60 fps
with full controller support. A test on real hardware is still pending.

Tools/build_voyage.py generates VoyageModels.bytes and the sounds of the
journey. Tools/pack_windows.py refreshes Game-Build without the Unity
editor by compiling the scripts and adding the new resources to the
existing player. Use Unity-Windows-Build.cmd for a regular Unity build.
The legacy Blender export scripts may reference the omitted browser game.

BUGFIXES.md lists the checks that were run and those still pending.
Run FernGear.CheckPlanAlone, FernGear.CheckCapsuleAlone and
FernGear.CheckVoyageAlone in separate
batchmode editor sessions. See ENTWICKLER.md for the other checks.
