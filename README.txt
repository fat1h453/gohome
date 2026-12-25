FERNLICHT / EXPLORER
Extract to a fresh folder. Open Fernlicht.html for offline play or Unity-Start.cmd for Windows.
First launch without a checkpoint and Restart Game open the editor. Existing saves resume automatically.
Use the arrows for rotation. Portrait toggles close-up. Winter previews the suit without granting it.
Appearance is saved locally per platform. The playable models live in Lumen.bytes and the HTML payload.
The Blender scene remains the original animation source.

FERNLICHT   /   SOLSTICE

Extract the entire folder first.

Open Fernlicht.html in Chrome or Edge with hardware acceleration for offline play.
Click inside the window to capture the mouse. Browser saves are local to the browser and file location.

On Windows, Unity-Start.cmd builds the desktop game on first launch using Unity 6000.3.9f1 and Windows Build Support. Close the project in Unity first. For a custom installation set UNITY_EDITOR to the full path of Unity.exe. Subsequent launches use Windows/Fernlicht.exe.

To edit, open Unity in Unity Hub and load Assets/Scenes/Lumen.unity. Geometry and collision bodies are loaded at runtime. The Blender source is in Blender/Fernlicht.blend.

World generation

Each launch and each new expedition gets a fresh seed. The crash site stays in the central jungle. The four outer regions exchange positions. The desert ledges change orientation together so the grapple route remains connected.

During play press P and open World. New random seed rebuilds the terrain immediately. To replay a layout, enter a seed from 1 to 999999999 and select Apply seed. A rebuild returns you to the crash site and refreshes the wildlife. It retains your equipment, quest stage, health and skill progress. Restart Game starts a fresh expedition.

Debug and motion

Changes to tuning controls save automatically on this device. Explicit presets are separate. P > Player > Sprint blend controls the transition speed in metres per second. P > Tests > Preview arrow triggers a pulse on the health sphere when you resume. Tab displays the amber projection. The liquid level inside the sphere represents health.

Blender

Fernlicht.blend contains the Solstice sprint, cross, laser pulse and six creature attack actions along with the other motion tracks. Blender 4.3 can rebuild the 79-channel data using bake_motion.py. It saves the blend and updates RunCycle.csv and Fernlicht.html. Back up hand edits before baking. The original build_run_cycle.py is for reference only.
