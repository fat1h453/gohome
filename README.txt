FERNLICHT / EXPLORER
Extract to a fresh folder. Open Fernlicht.html for offline play or Unity-Start.cmd for Windows.
First launch without a save and Restart Game open the editor, each time with a new random character. Existing saves resume automatically.
Use the arrows for rotation. Portrait toggles close-up. Winter previews the suit without granting it.
Appearance is saved locally per platform. The original models live in Lumen.bytes and the HTML payload, newer ones in the other .bytes files in Unity/Assets/Resources.
The Blender scene remains the original animation source.

FERNLICHT   /   SOLSTICE

Extract the entire folder first.

Open Fernlicht.html in Chrome or Edge with hardware acceleration for offline play.
Click inside the window to capture the mouse. Browser saves are local to the browser and file location.

On Windows, double-click Game-Build/Fernlicht.exe to play. The finished build is included, Unity is not needed.

If the Game-Build folder is missing, Unity-Start.cmd builds the desktop game on first launch using Unity 6000.3.10f1 and Windows Build Support. Close the project in Unity first. For a custom installation set UNITY_EDITOR to the full path of Unity.exe. Subsequent launches use Game-Build/Fernlicht.exe.

To edit, open Unity in Unity Hub and load Assets/Scenes/Lumen.unity. Geometry and collision bodies are loaded at runtime. The Blender source is in Blender/Fernlicht.blend.

Saving (Windows version)

Your progress is saved only at the floating terminal beside the crashed plane. Jump onto the green button on the broken robot arm in front of it, as often as you like. It bounces you back to the ground. The display shows the date and time of the last save in the format and time zone of your system.
There is no autosave, a message after the intro reminds you of it. Quit Game in the pause menu: the explorer puts the backpack on, lies down and falls asleep, then the game closes (any key skips this). The next launch loads the last save. Quitting or restarting without saving loses everything since the last save: quest, equipment, skills and respawn item. Restart Game begins a new game and deletes the save at once.
Volumes, keys, HUD layout and texts are settings and are kept without the terminal.

World generation

Each new expedition gets a fresh seed. Loading a save brings back the same map, place, time of day, health and animals, so the compass stays the same. The crash site stays in the central jungle. The four outer regions exchange positions. The desert ledges change orientation together so the grapple route remains connected.

During play press P and open World. New random seed rebuilds the terrain immediately. To replay a layout, enter a seed from 1 to 999999999 and select Apply seed. A rebuild returns you to the crash site and refreshes the wildlife. It retains your equipment, quest stage, health and skill progress. Restart Game starts a fresh expedition.

Debug and motion

Changes to tuning controls take effect at once but stay temporary. Press Save to keep them or Discard to undo them. Volumes save immediately. Cozy, Standard and Hard are built-in presets, Store my own and Load my own keep a personal one. Drag the title bar to move the window, the Opacity slider makes it see-through. V displays the amber projection. The liquid level inside the sphere represents health.

Blender

Fernlicht.blend contains the Solstice sprint, cross, laser pulse and six creature attack actions along with the other motion tracks. Blender 5.3.1 can rebuild the 79-channel data using bake_motion.py, also headless: blender --background Blender/Fernlicht.blend --python Blender/bake_motion.py
It saves the blend and updates RunCycle.csv and Fernlicht.html. Back up hand edits before baking. The original build_run_cycle.py is for reference only.

Versions

Unity 6000.3.10f1 with Windows Build Support. Blender 5.3.1. On Steam Deck, run the Windows build through Proton.
The code structure is described in ENTWICKLER.md (German).

Options

Esc or the Menu button pauses the game. Audio, Display, HUD and Controls each have their own page and a reset button.
HUD opens an editor in which every element can be moved, resized, faded or hidden.
Display has resolution, frame rate limit, text size, screen effects, lightning flashes and reduced camera motion. Controls can switch sprint and crouch from hold to toggle.

Biomes and wildlife

Jungle: lizards, monkeys, parrots, gorilla. Autumn: foxes, squirrels, bees, birds, brown bears in chrome shoes. Snow: wolves, huskies, a rescue dog, polar bears with burning chrome knuckle dusters. Water: crabs, fish, sharks. Desert: beetles, scorpions, snakes, fire dinos, jet wasps that fire tiny rockets.
A yellow exclamation mark means an animal has noticed you, a red one means it is about to strike. The screen edge glows on the side the danger comes from. Animals are stronger and more alert at night.

Four bosses come out at night (debug page Animals can change that to daytime or always): a flying owl with rubber feet and propellers (autumn), a giant snail on tank tracks (jungle), a yeti on a hovering skateboard (snow) and the king squid with its bubbles (water). The Inuit sleeps at night, his igloo stays shut until morning.
Animals are never killed. A defeated one runs away, turns into a drill and digs itself in. Later it digs back up somewhere in its biome. What an animal can drop is visible on it beforehand: look for the monkey carrying the rope.

Respawn item

Defeated enemies sometimes drop a yellow letter R with one eye and two propellers. The chance by day and at night is set on the debug page Respawn Item, or per animal on the page Animals. It follows you like a pet. Press R (R3 on a controller) to place it, the compass shows where it is.
If you die while carrying one, it helps you up on the spot and lets you breathe CO2. If you carry none but have placed one, that one carries you back to its place. Either way it says goodbye and flies away for good. You can only carry one, and placing a new one replaces the old one. The key can be changed under Options > Controls, all values are on the debug page Respawn Item.
Save at the terminal to keep it. A placed item stands in the same place after loading.

Editing texts

Debug (P) > Distance sets how far models, trees, grass, animals, shadows and fog reach.
Debug (P) > Texts lists every dialogue and display text of the game. Changes show at once, Save keeps them. An empty text hides its popup.
Debug (P) > Glow sets for each kind of object how near you must be before it glows. Weather, Character, Respawn Item and Terminal hold the values for rain and thunder, faces and clothes, the respawn item and the save terminal.

Testing without sound

Game-Build\Fernlicht.exe -mute starts the game silently.

Controller (Xbox layout, also Steam Deck)

Left stick move, right stick look, A jump, X interact, B sneak, Y statistics, right stick click respawn item, D-pad left or right switches between fists and snow glove. LB or left stick click sprint, LT aim, RT or RB attack. Menu button pause, View button debug menu.
In the character editor: drag the explorer with the mouse, or use the arrow keys or right stick, to turn it.
In menus: D-pad or left stick select, left and right change sliders, A confirm, X reset a debug value, LB and RB change page, B back.
On Steam Deck, add Game-Build/Fernlicht.exe as a non-Steam game, force a Proton version in its compatibility settings and choose a gamepad controller layout.
After you bring the fish, the Inuit invites you into the igloo and the story continues in the jungle. Jump boots: hold jump to charge a higher leap. Press E at the gorilla to let it follow you or stay.
Items are picked up by touching them. Mouse wheel, 1 and 2 switch between fists, snow glove and fishing rod, Options > Controls changes the keys.
Rope and stinger combine into the grapple in front of your eyes.
The defeated king squid kneels and offers you an ice banana, walk up to it to take it. Your gorilla eats it, grows two ice arms and can then beat the yeti, which drops a new antenna. Wear it and wait: something will come for you. Jump onto the dragon's back to fly home.
Attack the king or queen in the wooden castle and a long journey begins: a dragon duel, a water planet, a pirate ship and the planet of the gorillas. In the water, forward and backward are throttle, left and right the rudder, jump rises and sneak dives. The dome of the gorillas' UFO opens once you have its key and come close, jump in to fly.
After the journey the Inuit hangs in an ice cell in the castle. Outside, a troll guards a living turtle shield: make him charge into a tree. Hold the zoom button to raise the shield, then provoke the king. The inventor monkey in the jungle shows on his screen what he needs for the diamond.
The raven's reactor canister in the castle heals you very quickly while you stand near it.
With the winter suit, four flying elves with two fireplaces follow you through the snow and keep you warm.
Once the jungle animals are your friends, they rejoice every time you pass by.

Android

The APK is not included. Run Unity-Android-Build.cmd to build it, then copy Android-Game-Build/Fernlicht.apk to the phone and open it there. Android asks for permission to install apps from this source. It needs a 64-bit ARM phone with Android 7.1 or newer. Use the on-screen buttons: USE does what E does on the keyboard, SNEAK and RUN stay on until you tap them again.
Phones and tablets start with simple graphics and a lower resolution, and lower it further if the game runs slowly. Pause > Graphics changes both, along with the FPS limit. If it still stutters, choose the lowest resolution and a limit of 30 FPS.
