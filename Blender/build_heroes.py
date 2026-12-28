"""Baut Spielfigur, Kapselroboter und Speicherterminal und schreibt Unity/Assets/Resources/HeroModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python Blender/build_heroes.py

Die Datei wird als letzte geladen (Fernlicht.cs) und ersetzt gleichnamige Modelle aus Lumen, PlayerModels, SagaModels,
StructureModels und VoyageModels. Formen: hero_forms.py, Figur: hero_player.py, Roboter und Terminal: hero_robot.py.
"""
import os
import sys

HERE=os.path.dirname(os.path.abspath(__file__))
sys.path.append(HERE)
sys.dont_write_bytecode=True
import hero_player  # noqa: E402
import hero_robot  # noqa: E402
import lumen  # noqa: E402

models=hero_player.build()+hero_robot.build()
lumen.save(os.path.join(HERE,"..","Unity","Assets","Resources","HeroModels.bytes"),[m.build() for m in models])
