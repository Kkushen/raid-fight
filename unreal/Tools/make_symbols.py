# Writes unreal/Interface/symbols.txt, the drawings for classes, spells, gear and calls that PaintedHud.cpp draws.
# They come from game-icons.net (CC BY 3.0, see CREDITS.md). To add one: name it below, then
#   pip install fonttools
#   npm pack @iconify-json/game-icons   (and unpack it)
#   python make_symbols.py package/icons.json
import json
import math
import pathlib
import re
import sys

from fontTools.pens.recordingPen import RecordingPen
from fontTools.svgLib.path import parse_path

# our name: theirs. Spells, talents and items go by their name in the game, in small letters with _ between words.
SYMBOLS = dict(line.split() for line in """
class/dawnguard spartan-helmet
class/wildkeeper three-leaves
class/shadowblade daggers
class/pyromancer small-fire
class/ranger high-shot
role/0 checked-shield
role/1 health-normal
role/2 crossed-swords
role/3 pocket-bow
school/0 sword-clash
school/1 flame
school/2 snowflake-1
school/3 sun
school/4 oak-leaf
school/5 magic-swirl
school/6 lightning-storm
school/7 crystal-ball
slot/0 broadsword
slot/1 breastplate
slot/2 armored-pants
slot/3 big-diamond-ring
slot/4 gem-pendant
stat/power upgrade
stat/crit targeted
stat/toughness strong
stat/spirit drop
kneel kneeling
bark tree-face
vanish smoke-bomb
heat_shield fire-shield
low_profile cowled
boss/brannoch warhammer
boss/morvane fire-silhouette
boss/ysolde ice-spear
boss/gravemaw skull-crack
boss/voltharax lightning-storm
boss/dummy archery-target
trait/awareness awareness
trait/greed two-coins
trait/composure meditation
trait/discipline checked-shield
key/chest open-treasure-chest
key/roster three-friends
key/board scroll-unfurled
key/table treasure-map
key/book three-friends
key/settings cog
key/dead death-skull
key/one_target archery-target
key/five_targets minions
key/talent beveled-star
call/0 dodging
call/1 shield
call/2 interdiction
call/3 minions
call/4 convergence-target
order/5 screaming
order/6 interdiction
order/7 checked-shield
order/8 targeting
order/9 enrage
order/10 expand
order/11 contract
order/12 clockwise-rotation
order/13 pull
order/14 return-arrow
order/15 fast-arrow
order/16 convergence-target
order/17 run
order/18 backstab
order/19 anchor
order/20 house
order/21 fire-silhouette
order/22 shield-reflect
order/23 healing
order/24 meditation
order/25 sing
hold_the_dawn sunrise
bulwark bolt-shield
shield_of_dawn winged-shield
hallowed_ground holy-symbol
thrown_light halberd-shuriken
sunstrike sword-brandish
charge_of_light angel-wings
full_bloom spiral-bloom
lifebloom lotus-flower
wild_growth tree-branch
regrowth sprout
rejuvenation healing
swiftmend heart-plus
thorn_dart thorned-arrow
seeds plant-seed
shadow_dance two-shadows
shadow_step shadow-follower
eviscerate bleeding-wound
twin_stab daggers
poison poison-bottle
fan_of_knives thrown-daggers
combustion fire-silhouette
draw_breath lungs
flame_wave fire-wave
pyroblast burning-meteor
fireball fireball
scorch fire-ray
ignite burning-embers
leap_back jump-across
rapid_fire striking-arrows
serpent_sting snake-bite
volley arrow-cluster
aimed_shot archery-target
quick_shot supersonic-arrow
interrupt interdiction
taunt enrage
burning_blade fire-dash
radiant_answer shield-reflect
charge_of_light angel-wings
braced strong
long_dawn sunbeams
warm_light sun-radiations
germination seedling
great_canopy linden-leaf
thornbloom thorny-vine
deep_roots plant-roots
deep_poison poison
quick_hands stiletto
smoke_trail smoke-bomb
marked_for_death death-note
long_dance hooded-assassin
fourth_ember burning-dot
hot_steps footprint
deep_breath wind-slap
meteor meteor-impact
long_burn wildfires
ricochet bouncing-spring
steady_hands on-target
killer's_eye semi-closed-eye
field_dressing bandage-roll
hunter's_mark targeting
full_quiver quiver
arc_sweep spinning-blades
biting_cold ice-bolt
bone_spikes thorny-vine
bonecrusher skull-crack
boulder_toss meteor-impact
bone_chill snowflake-2
dark_mending heart-drop
discharge lightning-storm
falling_embers burning-embers
glacial_hymn sing
grave_pact death-note
grave_wind wind-slap
great_roar screaming
heat_wave fire-wave
raise_dead raise-zombie
repulse expand
rime_brand frozen-orb
soul_scorch fire-breath
shared_winter snowflake-1
shatterline broken-shield
cinder_slam fist
static_charge embrassed-energy
tempest_call lightning-storm
thunder_ring fire-ring
void_pool magic-swirl
war_chant shouting
whiteout uncertainty
splintered_crossbar halberd-shuriken
hinge-iron_edge stiletto
branch_from_the_broken_gate wizard-staff
gatekeeper's_breastplate breastplate
doorman's_leathers chest-armor
vest_of_patched_banners robe
boots_that_held_the_door steeltoe-boots
climber's_breeches trousers
leggings_of_the_long_walk skirt
door_knocker_ring door-ring-handle
band_of_the_first_watch ring
last_nail_of_the_gate nails
brannoch's_lost_voice shouting
gatebreaker warhammer
morvane's_claw claws
smouldering_branch torch
ashbound_breastplate breastplate
sootstalker_jerkin leather-armor
scorched_vestments robe
slagwalker_greaves armored-pants
coalrunner_leathers leather-boot
emberthread_leggings trousers
cinderwatch_signet fire-ring
ring_of_falling_sparks big-diamond-ring
still-warm_cinder burning-dot
ember_of_second_chances burning-embers
icicle_of_the_queen ice-spear
hymnal_of_ice spell-book
glacier_cuirass abdominal-armor
snowfox_jerkin fur-shirt
robes_of_shared_winter robe
rimeforged_greaves leg-armor
thin-ice_leathers trousers
snowdrift_leggings skirt
hoarfrost_band ring
ring_of_the_long_night moon
tear_that_never_thawed drop
whisper_of_the_hymn sing
last_rites scythe
femur_of_command bone-mace
ossuary_plate ribcage
graverobber's_coat leather-vest
burial_finery robe
gravedigger's_boots steeltoe-boots
quiet-step_leathers trousers
mourner's_skirts skirt
bone-button_ring skull-ring
widow's_band diamond-ring
finger_bone,_still_pointing pointing
borrowed_heartbeat heart-organ
arc_sweeper battle-axe
what_the_sky_threw bolt-spell-cast
conductor's_baton lightning-helix
hollow_sky_hauberk mail-shirt
stormchaser_jerkin leather-armor
robes_of_the_hollow_storm robe
thunderhead_greaves armored-pants
updraft_leathers winged-leg
cloudbreak_leggings trousers
halo_of_quiet_thunder frozen-ring
static_loop power-ring
bottled_lightning magic-potion
eye_of_the_storm eyeball
class/nightfang dervish-swords
class/reaver battered-axe
class/frostweaver ice-bolt
class/sunwing feathered-wing
class/hexweaver cursed-star
class/revenant grim-reaper
class/tinker goblin-head
class/warden visored-helm
class/painbearer golem-head
class/tidecaller big-wave
class/lightbringer sun-priest
class/stormkeeper lightning-saber
boss/ashka wolf-head
boss/brothers minotaur
boss/gorrum rock-golem
boss/lisbeth mermaid
boss/nettle carnivorous-plant
boss/ordane templar-shield
boss/osric spectre
slam hammer-drop
pounce wolf-trap
the_pack wolf-howl
stampede charging-bull
four_strikes crossed-claws
earthshaker earth-crack
rock_throw falling-boulder
pummel punch-blast
sweeping_light lighthouse
grasp grasping-claws
last_note g-clef
spore_seeds spotted-mushroom
bitter_brew bubbling-flask
bog_leap frog
judgement gavel
halo aura
holy_ground holy-symbol
soul_harvest scythe
ghost_hand evil-hand
last_toll ringing-bell
the_last_toll ringing-bell
mist_form fog
mist_step dust-cloud
veil cloak
blood_whirl spinning-blades
crimson_feast fangs
slice quick-slash
open_wound bleeding-wound
quick_cuts saber-slash
deep_cuts large-wound
red_mist bloody-sword
blood_shield bordered-shield
first_night moon
endless_feast chalice-drops
thick_skin leather-armor
blood_roar screaming
axe_throw thrown-spear
wild_cleave axe-swing
hack crossed-axes
frenzy enrage
relentless fast-arrow
savage bestial-fangs
thick_hide animal-hide
long_hunt footprint
long_roar shouting
scent_of_prey paw-print
ice_shell ice-shield
deep_winter snowflake-2
ice_slide ice-skate
frozen_image frozen-body
ring_of_frost frozen-ring
shatter crystal-shine
frost_cut ice-spear
brisk_cold wind-slap
splinters shard-sword
long_reach spear-hook
cold_skin abdominal-armor
long_winter snowflake-1
brittle cracked-glass
hover floating-crystal
holy_fire fire-zone
glide angel-outfit
dive crow-dive
flare sun-radiations
bright_swing sword-brandish
blessed_landing foot-trip
wide_swing sword-slice
swift_wings fluffy-wing
soft_landing feather
long_fire candle-flame
first_light sunrise
bone_mask skull-mask
harvest scythe
rot death-juice
swarm wasp-sting
siphon life-tap
hex_bolt chemical-bolt
slow_death hourglass
contagious virus
broken_hive beehive
needle sewing-needle
frailty broken-bone
long_harvest wheat
ghost_step footprint
shadow_form ghost
soul_mark death-zone
last_soul spectre
soul_bolt haunting
gather_souls soul-vessel
quick_return return-arrow
split_soul two-shadows
dark_gift heart-drop
restless floating-ghost
long_shadow shadow-follower
open_grave hasty-grave
hatch_shut armored-boomerang
furnace_breath furnace
oil_dash oil-drum
turret laser-turret
toxic_spit acid-blob
grenade grenade
strong_mix round-bottom-flask
shrapnel bundle-grenade
leaky_flask square-bottle
scrap_plating layered-armor
deep_lungs lungs
leftovers gears
behind_the_shield attached-shield
unstoppable rhinoceros-horn
counter_guard shield-reflect
shield_quake shield-bash
reckless_spin whirlwind
carve broad-dagger
guard_blow sword-hilt
wide_carve sword-slice
heavy_answer sword-clash
war_leap jump-across
steady_shield checked-shield
thick_plate breastplate
battle_cry shouting
brace shield
stone_wall stone-wall
shake_off body-balance
ground_slam groundbreaker
fist_blow fist
bond linked-rings
safe_circle magic-shield
wide_shoulders shoulder-armor
strong_bond crossed-chains
giant_stride boot-stomp
great_circle encirclement
no_regrets broken-heart
big_belly fat
high_tide high-tide
tide_ward droplets
riptide whirlpool-shuriken
healing_wave wave-crest
chain_heal chain-lightning
splash droplet-splash
undertow waves
quick_drums drum
long_current at-sea
coral_shell spiral-shell
spring_tide big-wave
deep_water water-drop
zenith sun
guardian_light angel-wings
dawn_prayer prayer
quick_mend heart-plus
radiant_mend sunbeams
light_lash whip
beacon lighthouse
overflowing_light holy-grail
flash_of_dawn explosion-rays
chorus sing
twin_guardians guards
long_zenith sundial
storm_cloak cloak
storm_shield lightning-shield
planted_blade sword-in-stone
storm_cut lightning-slashes
blade_return spinning-sword
forked_spark lightning-branches
long_arc lightning-arc
ride_the_lightning lightning-dissipation
wide_storm lightning-dome
long_storm lightning-storm
""".split('\n') if line.strip())

STEPS = 6  # straight pieces for a curve


def contours(path):
    pen = RecordingPen()
    parse_path(path, pen)
    lines, now = [], (0, 0)
    for what, points in pen.value:
        if what == 'moveTo': lines.append([points[0]])
        elif what == 'lineTo': lines[-1].append(points[0])
        elif what in ('curveTo', 'qCurveTo'):
            all_points = [now, *points]
            size = max(math.dist(now, p) for p in points)
            steps = max(2, min(STEPS, round(size / 9)))
            for i in range(1, steps + 1):
                left, t = all_points, i / steps
                while len(left) > 1: left = [(a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t) for a, b in zip(left, left[1:])]
                lines[-1].append(left[0])
        if points: now = points[-1]
    return [line for line in lines if len(line) > 2]


def main():
    icons = json.loads(pathlib.Path(sys.argv[1]).read_text(encoding='utf-8'))['icons']
    missing = [f'{ours}: {theirs}' for ours, theirs in SYMBOLS.items() if theirs not in icons]
    if missing: sys.exit('not in the set: ' + ', '.join(missing))
    rows = []
    for theirs in sorted(set(SYMBOLS.values())):
        names = ' '.join(ours for ours, icon in SYMBOLS.items() if icon == theirs)
        shapes = [c for path in re.findall(r'\bd="([^"]+)"', icons[theirs]['body']) for c in contours(path)]
        rows.append(names + '|' + '|'.join(' '.join(f'{round(x)} {round(y)}' for x, y in c) for c in shapes))
    out = pathlib.Path(__file__).parent.parent / 'Interface' / 'symbols.txt'
    out.write_text('\n'.join(rows) + '\n', encoding='utf-8', newline='\n')
    print(f'{len(SYMBOLS)} names for {len(rows)} drawings, {out.stat().st_size // 1024} KB')


main()
