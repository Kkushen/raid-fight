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
# A third word says what the thing is made of, for Relics.cpp: the largest part, then the small ones, then up to where the grip goes.
LINES = [line.split() for line in """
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
stat/stamina bordered-shield
stat/spirit drop
stat/haste sprint
kneel kneeling
bark tree-face
vanish smoke-bomb
heat_shield fire-shield
low_profile cowled
trait/awareness awareness
trait/greed two-coins
trait/composure meditation
trait/discipline checked-shield
trait/rotation clockwise-rotation
trait/footwork run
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
key/star round-star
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
order/26 magic-broom
sharp_eyes hunter-eyes
quick_feet running-shoe
nerves_of_rope rope-coil
fast_kick high-kick
second_wind lungs
always_ready ringing-alarm
fast_learner graduate-cap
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
hunter's_mark targeting
full_quiver quiver
arc_sweep spinning-blades
biting_cold ice-bolt
bone_spikes thorny-vine
boulder_toss meteor-impact
bone_chill snowflake-2
dark_mending heart-drop
discharge lightning-storm
falling_embers burning-embers
glacial_hymn sing
hymn_of_the_hall sing
ice_armour ice-shield
stoked fire-silhouette
the_harpoon harpoon-chain
blood_scent direwolf
hunted wolf-head
thorns thorny-vine
grave_pact death-note
grave_wind wind-slap
great_roar screaming
heat_wave fire-wave
raise_dead raise-zombie
repulse expand
rime_brand frozen-orb
soul_scorch fire-breath
shared_winter snowflake-1
cinder_slam fist
static_charge embrassed-energy
tempest_call lightning-storm
thunder_ring fire-ring
void_pool magic-swirl
war_chant shouting
whiteout snowing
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
storm_burn lightning-flame
blade_return spinning-sword
forked_spark lightning-branches
long_arc lightning-arc
ride_the_lightning lightning-dissipation
wide_storm lightning-dome
long_storm lightning-storm
slot/0/1 flanged-mace steel+gold
slot/0/2 stiletto steel+leather
slot/0/3 wizard-staff wood+ruby
slot/1/1 breastplate steel+gold
slot/1/2 leather-armor leather+bronze
slot/1/3 robe silk+gold
slot/2/1 leg-armor steel+gold
slot/2/2 trousers leather+bronze
slot/2/3 skirt silk+gold
splintered_crossbar spiked-mace wood+iron
hinge-iron_edge stiletto iron+leather@30
branch_from_the_broken_gate wizard-staff wood+bronze
gatekeeper's_breastplate breastplate iron+bronze
vest_of_patched_banners robe cloth+gold
boots_that_held_the_door metal-boot iron+bronze
climber's_breeches trousers leather+bronze
leggings_of_the_long_walk skirt cloth+gold
door_knocker_ring door-ring-handle bronze
band_of_the_first_watch ring steel+gold
last_nail_of_the_gate nails iron
brannoch's_lost_voice horn-internal bone+gold
gatebreaker warhammer iron+ember
morvane's_claw claws ember
smouldering_branch torch wood+ember
ashbound_breastplate breastplate ember+gold
sootstalker_jerkin leather-armor leather+ember
scorched_vestments robe cloth+ember
slagwalker_greaves leg-armor ember+iron
coalrunner_leathers leather-boot leather+ember
emberthread_leggings trousers cloth+ember
cinderwatch_signet fire-ring gold+ember
ring_of_falling_sparks big-diamond-ring gold+ember
still-warm_cinder burning-dot ember
ember_of_second_chances burning-embers ember
shatterline spiked-mace ice+steel
icicle_of_the_queen ice-spear ice
hymnal_of_ice spell-book leather+ice
glacier_cuirass abdominal-armor ice+steel
snowfox_jerkin fur-shirt hide+pearl
robes_of_shared_winter robe silk+ice
rimeforged_greaves leg-armor ice+steel
snowdrift_leggings skirt silk+ice
hoarfrost_band ring ice
ring_of_the_long_night moon pearl
tear_that_never_thawed drop ice
whisper_of_the_hymn musical-notes ice
bonecrusher bone-mace bone+iron
last_rites scythe iron+bone
femur_of_command skull-staff bone+soul
ossuary_plate ribcage bone
burial_finery robe pearl+bone
gravedigger's_boots metal-boot iron+bone
mourner's_skirts skirt silk+bone
bone-button_ring skull-ring bone
widow's_band diamond-ring steel+pearl
finger_bone,_still_pointing pointing bone
borrowed_heartbeat heart-organ ruby
arc_sweeper battle-axe steel+storm
what_the_sky_threw bolt-spell-cast storm
conductor's_baton lightning-helix storm+gold
hollow_sky_hauberk mail-shirt steel+storm
stormchaser_jerkin leather-armor leather+storm
robes_of_the_hollow_storm robe storm+gold
thunderhead_greaves leg-armor steel+storm
cloudbreak_leggings trousers silk+storm
halo_of_quiet_thunder frozen-ring storm
static_loop power-ring storm+gold
bottled_lightning bottled-bolt storm
eye_of_the_storm eyeball storm
anchor_splinter anchor iron+bronze
glass_fishing_knife bowie-knife ice+leather@30
lantern_of_the_last_boat old-lantern bronze+soul
barnacle_plate breastplate moss+pearl
gown_of_still_water robe silk+pearl
diver's_leaden_greaves metal-boot iron+moss
saltstiff_leathers trousers hide+pearl
tideline_leggings skirt silk+pearl
ring_of_the_front_row big-diamond-ring gold+ruby
pearl_she_cried pearl-necklace pearl
note_nobody_heard musical-notes soul
bottled_encore potion-ball soul+gold
bell_clapper mace-head bronze+iron
lantern_hook sharp-axe iron+soul
staff_of_the_last_hour skull-staff wood+soul
soulkeeper's_mantle spiked-shoulder-armor iron+soul
coat_with_someone_in_it hoodie leather+soul
robes_of_the_kindly_end robe soul+gold
pallbearer's_greaves leg-armor iron+soul
procession_leggings skirt silk+soul
ring_of_everyone_he_met skull-ring steel+soul
band_of_borrowed_breath swirl-ring soul
lantern,_still_occupied lantern-flame bronze+soul
receipt_for_one_soul scroll-quill bone+soul
verdict gavel wood+gold
candle_snuffer sacrificial-dagger gold+leather@25
censer_of_the_empty_hall incense gold+soul
temple_guard's_cuirass breastplate gold+steel
choir_robes_for_one robe pearl+gold
kneeler's_greaves greaves gold+steel
vigil_leggings skirt pearl+gold
halo,_slightly_bent angel-outfit gold
ring_of_the_closed_door ring gold
feather_that_never_fell feather pearl
prayer_nobody_answered prayer-beads gold+pearl
unfinished_statue's_arm fist stone
chipped_obsidian flint-spark stone+ruby
dowsing_branch tree-branch wood+moss
slate_breastplate breastplate stone+iron
quarryman's_jerkin leather-armor leather+stone
dust-white_robes robe pearl+stone
rubble_greaves metal-boot stone+iron
sure-foot_leathers leather-boot leather+stone
leggings_of_the_deep_vein trousers cloth+gold
ring_he_could_not_chew diamond-ring gold+stone
band_of_fool's_gold ring gold
pebble_that_said_no stone-pile stone
gorrum's_second_breakfast rock stone+gold
root_that_bit_back carnivorous-plant moss+bone
reed-thin_blade curvy-knife moss+leather@30
staff_of_slow_rot crescent-staff wood+moss
barkmail_hauberk layered-armor wood+moss
robes_of_wet_moss robe moss+gold
stilts_of_the_mire leg-armor wood+moss
fen-walker_leggings skirt moss+gold
ring_of_clinging_ivy curling-vines moss
toadstool_signet mushroom ruby+pearl
last_sip_of_the_brew bubbling-flask moss+bronze
seed_that_never_burst plant-seed wood+moss
alpha's_jawbone jawbone bone
milk_tooth saber-tooth bone
moonlit_antler deer-head bone+storm
coat_of_the_whole_pack fur-shirt hide+iron
shed_winter_fur animal-hide hide+pearl
howler's_mantle wing-cloak hide+storm
boots_that_leave_no_scent fur-boot hide+iron
leggings_of_the_quiet_den skirt hide+silk
ring_of_the_runt ring bone+storm
collar_nobody_wore spiked-collar leather+iron
paw_print_in_amber paw-print gold
first_howl wolf-howl storm
older_brother's_fist mailed-fist iron+bronze
younger_brother's_fist brass-knuckles bronze
horn_of_the_bad_news hunting-horn bone+gold
warchief's_red_plate breastplate ruby+gold
smoke-cured_robes robe cloth+bronze
hoof-dented_greaves metal-boot bronze+iron
leggings_for_standing_behind_someone skirt cloth+bronze
ring_they_fought_over big-diamond-ring gold+ruby
band_of_the_other_one ring bronze
tooth,_lent_by_dorn ivory-tusks bone+gold
letter_about_brannoch envelope bone+ruby
class/dawnguard spartan-helmet gold+steel
class/shadowblade daggers steel+leather
class/pyromancer small-fire ember+gold
class/nightfang dervish-swords steel+ruby
class/frostweaver ice-spear ice
class/sunwing feathered-wing pearl+gold
class/revenant grim-reaper soul+iron
class/tinker goblin-head moss+gold
class/warden visored-helm steel+gold
class/painbearer golem-head stone
class/tidecaller big-wave ice+pearl
class/lightbringer sun-priest gold
class/stormkeeper lightning-saber steel+storm
back/dawnguard sunbeams
back/wildkeeper tree-branch
back/shadowblade fog
back/pyromancer flame-spin
back/ranger targeting
back/nightfang moon
back/reaver claw-slashes
back/frostweaver snowflake-1
back/sunwing sun-radiations
back/hexweaver cobweb
back/revenant graveyard
back/tinker cog
back/warden checked-shield
back/painbearer linked-rings
back/tidecaller waves
back/lightbringer sunbeams
back/stormkeeper lightning-branches
class/wildkeeper three-leaves leaf+gold
class/hexweaver cursed-star bone
class/reaver battered-axe steel+leather
class/ranger high-shot bronze+steel
doorman's_leathers leather-armor leather+bronze
updraft_leathers winged-leg pearl
thin-ice_leathers leather-boot leather+ice
quiet-step_leathers tabi-boot leather
quiet_leathers armor-cuisses leather+soul
processional_leathers greaves leather+gold
leech-proof_leathers walking-boot leather+moss
long-chase_leathers fur-boot leather+bone
stampede_leathers armor-cuisses leather+bronze
drowned_sailor's_coat lab-coat leather+moss
graverobber's_coat lab-coat hide+bone
pilgrim's_coat hoodie leather+gold
mudlark's_coat hoodie leather+moss
hide_of_the_third_brother chest-armor leather+bronze
boss/brannoch warhammer steel+gold
boss/morvane fire-silhouette ember
boss/ysolde queen-crown ice
boss/gravemaw skull-crack bone
boss/voltharax lightning-storm storm
boss/dummy archery-target wood
boss/ashka wolf-head storm+pearl
boss/pup wolf-howl storm
boss/brothers minotaur bronze+iron
boss/krag bull-horns bronze
boss/dorn bull-horns iron
boss/gorrum rock-golem stone
boss/lisbeth mermaid pearl
boss/nettle carnivorous-plant leaf+ruby
boss/ordane templar-shield gold+steel
boss/osric spectre soul
boss/cinderling fire-silhouette ember
boss/boneling skeleton bone
boss/gravecaller cultist soul
boss/other minotaur iron
back/brannoch crossed-slashes
back/morvane flame-spin
back/ysolde snowflake-1
back/gravemaw graveyard
back/voltharax lightning-branches
back/ashka moon
back/pup moon
back/brothers crossed-slashes
back/gorrum cave-entrance
back/lisbeth waves
back/nettle cobweb
back/ordane sunbeams
back/osric fog
back/dummy crossed-slashes
back/cinderling flame-spin
back/boneling graveyard
back/gravecaller fog
key/coins two-coins gold
key/purse swap-bag leather+gold
shield_of_the_broken_gate broken-shield wood+iron
battering_beam siege-ram wood+iron
hinge-iron_blades crossed-swords iron+leather@30
gatewatch_bow bow-arrow wood+iron
greaves_that_held_the_door leg-armor iron+bronze
ashen_bulwark fire-shield iron+ember
morvane's_claws claws ember
cinderstring flaming-arrow ember+iron
frozen_aegis ice-shield ice+steel
icicles_of_the_queen ice-spear ice
winter's_reach frozen-arrow ice+steel
staff_of_the_frozen_hymn orb-wand wood+ice
coffin-lid_shield skull-shield bone+iron
sinew_bow bow-string bone+ruby
gravedigger's_greaves metal-boot iron+bone
stormwall lightning-shield steel+storm
thunderhead_bow lightning-bow storm+gold
conductor's_staff lightning-helix storm+gold
shipwreck_shield trident-shield wood+pearl
glass_fishing_knives kitchen-knives ice+leather@30
harpoon_bow harpoon-trident steel+wood
staff_of_the_last_boat old-lantern bronze+soul
temple_door_shield cross-shield gold+steel
candle_snuffers sacrificial-dagger gold+leather@25
bow_of_the_last_vigil winged-arrow gold+pearl
staff_of_the_empty_hall incense gold+soul
barkwall_shield tribal-shield wood+moss
reed-thin_blades curvy-knife moss+leather@30
willow_recurve thorned-arrow wood+moss
slab_that_held cracked-shield stone+iron
quarry_longbow pocket-bow wood+stone
shield_of_the_last_guard bell-shield iron+soul
lantern_hooks sharp-axe iron+soul
bow_of_the_long_goodbye spiral-arrow soul+bone
soulkeeper's_plate spiked-shoulder-armor iron+soul
shield_of_the_old_alpha viking-shield wood+iron
milk_teeth saber-tooth bone
howling_bow broadhead-arrow bone+storm
packleader's_hauberk fur-shirt hide+iron
wolfhide_greaves leg-armor iron+hide
band_cut_from_a_collar spiked-collar leather+iron
warchief's_wall spiked-shield iron+ruby
younger_brother's_knives thrown-daggers steel+leather
horn-tipped_bow high-shot bone+wood
staff_of_the_bad_news hunting-horn bone+gold
door_of_the_frozen_hall temple-door ice+iron
crown_splitter war-axe ice+steel
icicles_that_never_fell crystal-shine ice
bow_of_the_silent_hunt frozen-arrow ice+wood
sceptre_of_the_long_night winged-scepter ice+gold
breastplate_of_the_frozen_court breastplate ice+gold
coat_of_the_king's_hunter fur-shirt hide+ice
robes_of_first_snow robe pearl+ice
glacier_greaves leg-armor ice+iron
leathers_of_the_silent_hunt fur-boot hide+leather
leggings_of_black_ice skirt silk+iron
ring_with_your_name_on_it engagement-ring steel+ice
signet_of_the_last_guest frozen-ring ice
the_fifth_bullet silver-bullet steel
frozen_heartbeat heart-organ ice
four_shots striking-arrows
cold_coffin coffin
winter_court snowing
boss/halvard king ice+gold
boss/coffin coffin ice
back/halvard snowflake-1
shield_of_the_four_hundred edged-shield iron+ice
sword_they_let_him_keep broadsword steel+gold
ice-chipped_blades crossed-swords ice+leather
bow_of_the_far_shore high-shot wood+ice
standard_of_the_drowned tattered-banner ice+wood
cuirass_full_of_lake breastplate iron+ice
scout's_frozen_coat pirate-coat leather+ice
robes_of_the_field_chaplain robe ice+leather
marching_greaves greaves iron+leather
leathers_of_the_rear_guard leather-boot leather+iron
leggings_of_thin_ice skirt ice+leather
ring_of_the_lost_regiment diamond-ring iron+ice
band_of_the_last_order ring ice+gold
four_hundredth_coin two-coins gold
whistle_for_drowned_men whistle steel+gold
the_drowned drowning
thunderclap thunder-struck
bonelings raise-skeleton
cinderlings imp-laugh
collision shield-impact
smouldering burning-embers
spore_rot mushrooms-cluster
spell/bonecrusher skull-crack
spell/shatterline ice-spear
blade_ward bolt-shield
boss/edric black-knight-helm iron+ice
boss/drowned drowning ice
back/edric sword-in-stone
look/shield round-shield steel+gold
look/twohander battle-axe steel+wood
look/blades crossed-swords steel+leather@30
look/bow pocket-bow wood+steel
look/staff wizard-staff wood+ruby
offer/stew cauldron iron+ember
offer/potions health-potion ruby+wood
offer/salts powder-bag cloth+pearl
offer/ale beer-stein gold+pearl
stat/main/1 biceps
stat/main/2 wingfoot
stat/main/3 brain
habit/mood half-heart
key/stall swap-bag
key/lock padlock
key/rage shouting
key/hush silenced
key/leader laurel-crown
key/own crown
key/banner knight-banner
hall/0 wood-cabin
hall/1 viking-longhouse
hall/2 elven-castle
lead/attention binoculars
lead/late stopwatch
lead/off bullseye
lead/cool megaphone
stopwatch pocket-watch
quick_tongue talk
eyes_open all-seeing-eye
lookout watchtower
calm_voice meditation
seen_it_all owl
high_standards laurel-crown
clean_bandages bandage-roll
a_proper_breakfast hot-meal
indoor_voice silence
good_enough thumb-up
honest_books abacus
haggling shaking-hands
flea_market price-tag
group_rate weight-lifting-up
the_usual,_please beer-stein
a_good_name laurels-trophy
scouts spyglass
waiting_list pocket-watch
eyes_on_the_field spectacles
crash_course teacher
key/packed check-mark
key/swap cycle
key/xp laurels
quest/keep_the_roads_safe direction-signs wood+iron
quest/everybody_comes_home family-house wood+ruby
quest/before_the_bell_rings ringing-bell gold
quest/silence,_please silenced ruby+iron
quest/clean_boots boots leather+bronze
quest/a_song lyre gold+wood
quest/bring_back_news tied-scroll bone+ruby
old_oath vibrating-shield
honed_edge sharp-axe
kind_light shining-heart
thick_light rosa-shield
green_hands plant-watering
sweet_sap honeypot
light_steps winged-leg
fat_buds acorn
keen_blades crossed-swords
sharp_points bowie-knife
grim_comfort bleeding-heart
stalker hooded-figure
cold_finish skull-crack
inner_heat fire-gem
hot_hands fire-punch
torn_space magic-portal
more_fuel campfire
good_eyes eagle-head
better_arrows broadhead-arrow
light_feet run
keep_low sprint
noble_blood jewel-crown
thin_blades plain-dagger
red_veil cape
deep_bite neck-bite
strong_arms biceps
sharp_axes battered-axe
blood_drinker jeweled-chalice
louder_roar sonic-shout
cold_blood cold-heart
cold_edge ice-bolt
thin_ice melting-ice-cube
deep_frost frozen-orb
second_breath heart-beats
whirling_axe magic-axe
rooted_blade sword-altar
grace liberty-wing
heavy_mace flanged-mace
wings_for_all feathered-wing
high_flight curly-wing
old_spite evil-eyes
heavy_hex evil-book
cursed_doll voodoo-doll
hungry_dead half-dead
old_grudge mailed-fist
darker_souls ghost-ally
undying skull-shield
heavy_soul soul
dry_powder powder
bigger_bang bright-explosion
repair_kit auto-repair
oiled_barrel barrel-leak
old_scars scar-wound
hot_temper steam-blast
follow_me rally-the-troops
broad_back back-pain
used_to_pain arrowed
rooted tree-roots
comfort hand-ok
living_stone rock-golem
old_songs music-spell
strong_current wave-strike
marching_beat hunting-horn
longer_ward totem
faith templar-heart
easy_words conversation
thread_of_light sewing-string
steady_light candle-light
gathering_storm sun-cloud
sharp_steel sword-smithing
warm_rain raining
rolling_thunder thunder-struck
""".split('\n') if line.strip()]
SYMBOLS = {ours: theirs for ours, theirs, *_ in LINES}
STUFFS = {ours: of[0] for ours, _, *of in LINES if of}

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
        names = ' '.join(ours + (':' + STUFFS[ours] if ours in STUFFS else '') for ours, icon in SYMBOLS.items() if icon == theirs)
        shapes = [c for path in re.findall(r'\bd="([^"]+)"', icons[theirs]['body']) for c in contours(path)]
        rows.append(names + '|' + '|'.join(' '.join(f'{round(x)} {round(y)}' for x, y in c) for c in shapes))
    out = pathlib.Path(__file__).parent.parent / 'Interface' / 'symbols.txt'
    out.write_text('\n'.join(rows) + '\n', encoding='utf-8', newline='\n')
    print(f'{len(SYMBOLS)} names for {len(rows)} drawings, {out.stat().st_size // 1024} KB')


main()
