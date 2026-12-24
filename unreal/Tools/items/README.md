The pictures of items in `unreal/Interface/Items` are our own models, built and lit by script. No outside art.

```
pip install bpy pillow numpy
python gear.py renders 40 640            # models everything that has no render yet, about 20 s each
python gear.py renders 40 640 "Milk Teeth;gorrum"   # only these items, or all of a boss
python card.py renders ../../Interface/Items        # puts them on their cards
```

A new item goes into `SETS` in `gear.py` under the name it has in the rules. The picture is found by that name in small letters with `_` for spaces.
Without one the game draws the item from `symbols.txt`.
