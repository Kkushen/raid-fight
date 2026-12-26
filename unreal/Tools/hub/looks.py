# What the hub is made of. hub.py paints its previews in Blender with this, and import_hub.py makes the materials of the game from it.
# picture: a surface from polyhaven.com (get_furniture.py), size: metres one picture covers, keep: how much of its own colour stays,
# tint: the colour (hex), rough: from, to, metal, edge: colour of rubbed edges, wear: how much of them, bump: how deep the picture is.
def look(picture, size, tint, rough, metal=0.0, keep=0.0, edge=None, wear=0.0, bump=1.0, light=1.0):
    return dict(picture=picture, size=size, tint=tint, rough=rough, metal=metal, keep=keep, edge=edge or tint, wear=wear, bump=bump, light=light)

SOLID = dict(
    stone=look('smooth_concrete_floor', 3.0, '3a3e47', (.26, .54), edge='6d6e72', wear=.5, bump=.5),
    slab=look('granular_concrete', 2.2, '4a4b4f', (.55, .85), edge='85868a', wear=.6, bump=.8),
    rock=look('seaworn_stone_tiles', 2.0, '8b8783', (.55, .90), keep=.1, edge='85868a', wear=.2, bump=1.4),
    brick=look('dark_brick_wall', 1.6, '54463f', (.70, .95), keep=.4, bump=1.2),
    walnut=look('smoked_walnut_veneer', 1.2, '8a5f41', (.35, .60), keep=.55, edge='b98a62', wear=.5, bump=.6),
    beam=look('smoked_walnut_veneer', 1.2, '54402f', (.45, .70), keep=.4, edge='85674c', wear=.5, bump=.8),
    parquet=look('herringbone_parquet', 1.6, '6b4a35', (.44, .66), keep=.5, edge='8d684b', wear=.4, bump=.8),
    black=look('smooth_concrete_floor', 1.6, '34363c', (.30, .52), metal=.35, edge='9a9aa0', wear=.55, bump=.15),
    graph=look('smooth_concrete_floor', 1.3, '5b5e65', (.32, .54), metal=.45, edge='c3c4c8', wear=.7, bump=.2),
    steel=look('smooth_concrete_floor', .9, 'b4b6ba', (.24, .44), metal=.7, edge='eceef0', wear=.8, bump=.2),
    gold=look('smooth_concrete_floor', .7, 'cf9d54', (.24, .44), metal=.7, edge='f0d59c', wear=.9, bump=.2),
    leather=look('brown_leather', .9, '6e4630', (.38, .62), keep=.4, edge='a67852', wear=.5, bump=1.0),
    hide=look('brown_leather', .9, '35363b', (.36, .60), edge='6c6d73', wear=.5, bump=1.0),
    wool=look('poly_wool_herringbone', .5, '35373d', (.85, 1.0), bump=1.0),
    pale=look('poly_wool_herringbone', .5, '8d8478', (.85, 1.0), bump=1.0),
)
# light: colour and strength
LIGHT = dict(soft=('f1e9dc', 1.1), warm=('ffc98a', 9.0), seam=('ffb45e', 5.0), cool=('8fd4ff', 4.0), red=('e0482a', 1.0), blue=('3f86e0', .9), green=('4fbf6c', .8), violet=('9560e0', .9))
# pictures drawn by screens.py
SCREEN = dict(quests=('screen_quests.png', 1.6), roster=('screen_roster.png', 1.6), cards=('screen_cards.png', 1.5), ledger=('screen_ledger.png', 1.4))
