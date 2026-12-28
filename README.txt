GO HOME / FERNLICHT
Unity source and German implementation plans · 28 December 2026

Start with CLAUDE.md. The Unity source includes the four chapters below.
Open Unity/ with Unity 6000.3.10f1 and load Assets/Scenes/Lumen.unity.
Press P during play. Use the side arrows to reach Story shortcuts.
The 16 shortcuts replace your current test state. Only the green button
next to the wreck writes game progress. Tuning has separate save controls.

The new story has 503 additional tuning controls. During play, follow
the broken mast on the compass to the third desert ledge. Bring the turtle
shield to the lava slide. Jump onto the bulge in the snake and wait for
pickup under open sky. At the castle walk up to the queen on her throne.

KI-PLAN.md     Inventor at the wreck, terminal placement and the troll
KI-PLAN2.md    Storm, broken antenna and failed rescue during the duel
KI-PLAN3.md    Turtle ride, radio station, two-headed snake and dragonfly
KI-PLAN4.md    Diamond ceremony, cell launch and arrival on the car planet

BESTAND.md maps the existing systems. ENTWICKLER.md covers integration,
tuning and persistence. BUGFIXES.md lists pending acceptance tests.
RUECKFRAGEN.md records assumptions. POTENZIELLE-PROBLEME.md covers risks.
VORSCHLAEGE.md contains optional staging ideas.

Tools/build_voyage.py generates the included VoyageModels.bytes and
voyagerCry.wav. No asset rebuild is required. Platform builds are excluded.
The legacy Blender export scripts may reference the omitted browser game.

Static resource and parameter checks completed. Unity compilation and
play testing are pending. Run FernGear.CheckVoyageAlone in a separate
batchmode editor session. See ENTWICKLER.md for the other checks.
