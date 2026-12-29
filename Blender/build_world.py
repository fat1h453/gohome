"""Baut Gelaende, Umgebung und Weltitems der Karte neu: Unity/Assets/Resources/WorldModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python Blender/build_world.py
Optional hinter "--": anderer Zielpfad, danach Modellnamen, um nur diese zu bauen.

Die Datei wird nach allen aelteren Weltmodellen und vor den Fahrzeugen und Figuren geladen und ersetzt gleichnamige
Modelle. Ausgenommen und nicht enthalten: Figuren, Tiere, Roboter, Fahrzeuge und Ausruestung.
  world_forms.py    Formenbaukasten        world_nature.py   Pflanzen, Steine, Kleinteile
  world_sites.py    Bauten und Questorte   world_land.py     Bodenplatten der fuenf Biome
Fernmodelle ("~") entstehen aus denselben Funktionen mit grober Teilung.
"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.append(HERE)
import bpy
import hero_forms
import lumen
import world_forms
from world_land import tiles
from world_nature import NATURE, NATURE_FAR
from world_sites import SITES, SITES_FAR


args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
target = args[0] if args else os.path.join(HERE, "..", "Unity", "Assets", "Resources", "WorldModels.bytes")
only = set(args[1:])
bpy.ops.wm.read_factory_settings(use_empty=True)
models = [make() for make in NATURE + SITES]
if not only: models += tiles()
near = hero_forms.Q
hero_forms.Q, world_forms.FAR = .30, True
models += [make() for make in NATURE_FAR + SITES_FAR]
hero_forms.Q, world_forms.FAR = near, False
lumen.save(target, [m.build() for m in models if not only or m.name in only])
