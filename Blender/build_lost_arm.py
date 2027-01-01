"""Export the overloaded hand with an independent pivot for the save gesture."""
import os
import sys
home = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, home)
sys.dont_write_bytecode = True
import hero_forms
import intro_forms
import lumen

hero_forms.Q = .56
palm, thumb = intro_forms.hand_burnt(split=True)
target = os.path.join(home, "..", "Unity", "Assets", "Resources", "LostArmModels.bytes")
lumen.save(target, [palm.build(), thumb.build()])
