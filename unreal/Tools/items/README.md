The pictures of items in `unreal/Interface/Items` are our own models, made in Blender. No outside art.

Brannoch uses original square illustrations in `unreal/Interface/Gear` with their own backgrounds. The filename follows the current drop name in `sim/Bosses/Brannoch.cs`, in lowercase with underscores for spaces. The old Blender designs and names remain available for reference. Running `blender -b -P gate.py` exports those to `renders/legacy-gate`.

```
blender -b -P make.py -- renders brannoch            # the items of a boss, about 12 s each on a graphics card
blender -b -P make.py -- renders "Milk Teeth" 40 720 # one item, quick and rough. With `blend` at the end the model is saved too
python cards.py renders ../../Interface/Items        # brings the finished pictures to the size of the game
```

| File | What is in it |
|---|---|
| `names.py` | Every item by the name it has in the rules. The picture is found by that name in small letters with `_` for spaces. Without one the game draws the item from `symbols.txt` |
| `bosses/<id>.py` | A theme (metals, trims, leather, cloth, light) and one function for each item |
| `single/` | Items that were modelled on their own, before there was a kit |
| `forge.py` | The kit: plates that follow a body, armour, coats, robes, legs, bows, grips, rings, marks, fur, ropes, chains, crystals, skulls |
| `frost.py` | Ice for those who live in it |
| `base.py` | Meshes, the worn materials, daylight and camera |

How they should look:

- Close to the figures of Paragon: swept shapes, thick worn trims, dirt in the corners, chipped edges, muted colours. Light only where the item has a reason for it.
- Each boss has its own metals and its own sign, and each item an idea that comes from its name.
- It has to be readable at 72 pixels: one clear outline, and the thing fills the picture.
