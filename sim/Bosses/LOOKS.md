# Which clip and effect belongs to which move

For the bosses for five. Clip names come from the files under `unreal/Content/Paragon*`. Nobody has watched them for this
yet, so the timing within a clip still has to be found. An unknown boss shows up as Grux until `Looks.cpp` knows it.
"Zone" is the ring on the ground, which the rules send as a zone with the same id.

## Grenna (`ashka`, model `wolf`; pups `pup`, model `wolf_pup`)

Hero: Shinbi's spirit wolf, `Shinbi/Shinbi_Wolf/Meshes/Shinbi_Wolf`, about three times as big. The pups are the same wolf, small.

| Move | Clip | Effect |
| --- | --- | --- |
| Idle, bite, run | `Wolf_ScreenMenu_C_Breath`, `Temp_Wolf_Attack`, `Temp_Wolf_Run` | `M_Wolf_Ribbon_Trail` behind her when she runs |
| `pounce` cast 1.2 s, then 2.8 s until she lands | crouch with the start of `Temp_Wolf_LeapAttack`, held; the rest on the `Leap` event, which gives the 0.7 s in the air | dust where she lands |
| Aura `mothers_fury`, up to 6 stacks | | she glows redder while a pup lives |
| `the_pack` cast 2 s | `Wolf_ScreenSelect_A` | pups arrive with `Temp_Wolf_Spawn` |
| Death, hers and theirs | there is no clip | `P_Mudang_WolfRemoval`, and the body fades out |

## Gorrum (`gorrum`, model `quarry_king`)

Hero: Rampage, `ParagonRampage`, mesh `Rampage`. Skins to try: Elemental, Tough.

| Move | Clip | Effect |
| --- | --- | --- |
| Idle, swing | `Idle_Biped`, `Attack_Melee_A` to `C`; from phase 2 on `Attack_Biped_Melee_A` to `C` | |
| `rock_throw` cast 1.8 s, then 3 s in the air | `Ability_RipNToss_Rip` for the cast, `Ability_RipNToss_Toss` when it ends | `SM_Rock_To_Hold` in his hands, then thrown at the ring |
| The rock that stays | | `SM_Rock_To_Hold`, 1.7 m radius, at the centre of the `rock_throw` zone for as long as the zone exists (its state after impact) |
| The quake breaks the rocks | | up to four rocks lie there at once, and all their zones end when `earthshaker` does: let them crumble |
| `earthshaker` cast 6 s | `Ability_GroundSmash_Loop`, then `Ability_GroundSmash_End` when it ends | dust over the whole floor. There is one zone for each rock, the safe strip behind it: show them as safe, not as danger. Radius 0 means there is no rock |
| `pummel` cast 2.6 s | `Ability_RMB_Smash` | |
| Phase 1, phase 2 | `Ability_Enrage_End` | |
| Death | `Death_A` | |

## Nettle (`nettle`, model `mire_queen`)

Hero: Zinx, `ParagonZinx`, outfit BattleQueen.

| Move | Clip | Effect |
| --- | --- | --- |
| Idle, swing | `Idle_Combat`, `Primary_Fire_Fast`, `Primary_Fire_Med` | |
| `bitter_brew` cast 5 s, can be kicked | `Cast`, looped | green mist around her that thickens. `Stun_Loop` for a second when kicked |
| `spore_seeds` cast 1.6 s | `Ability_DoT`, the overhead lob | vines from her to everybody except the tank (their `Knockback` events, 0.5 s), then a ring on each carrier for 5.5 s |
| Aura `spore_rot` | | small green cloud, thicker with each stack |
| `bog_leap` cast 1.2 s, then 2.8 s until she lands | `Ability_Stun`, the leaping throw; the jump itself on the `Leap` event | mud where she lands |
| Phase 1, phase 2 | `Ability_Ultimate` | |
| Death | `Death_Front` | |

## Aldith (`ordane`, model `temple_guard`)

Hero: Muriel, `ParagonMuriel`, outfit Black.

| Move | Clip | Effect |
| --- | --- | --- |
| Idle, swing | `Idle`, `Primary_Fire_A_Slow`, `Primary_Fire_B_Slow` | |
| `halo` cast 4 s | `Ultimate_Prepare`, `Ultimate_Flare` when it ends | a ring of light that runs over the floor |
| `judgement` cast 1.2 s, then 6 s until she lands | `Ultimate_Prepare`, then hide her above the arena; the way down on the `Leap` event, `Ultimate_Land` when the zone goes off | a column of light on the marked raider. The zone wants people inside |
| `holy_ground` cast 1.4 s, burns 6 s | `ConsecratedGround_Prepare`, `ConsecratedGround_Cast`, `ConsecratedGround_Loop` | glowing floor in the ring |
| Death | none found | body fades out in light |

## Lisbeth (`lisbeth`, model `drowned_voice`)

Hero: Phase, `ParagonPhase`, with a see-through ghost material over all of her.

| Move | Clip | Effect |
| --- | --- | --- |
| Idle, swing | `Primary_Attack_A_Medium` to `D_Medium` | |
| `grasp` cast 5.5 s on one raider, can be kicked | `RMB_Intro`, `RMB_Loop`, then `RMB_Pull` when it ends | a thread from her hand to the target of the cast, who slides towards her and cannot act. It snaps when she is kicked |
| `sweeping_light` cast 1.4 s | `Ability_R_Alt`, then `Ability_R_Alt_Loop` while the beam is there | the zone is a line that turns for 8 s after 3 s of warning. The warning needs an arrow for the way it turns; the rules know it (`Hazard.TurnRate`, above 0 is from x to y), the bridge does not send it yet |
| Aura `dazzled` | | white shimmer in front of the eyes |
| `last_note` cast 4 s | `R_Ability_Intro`, `R_Ability_Loop`, floating | rings of sound that grow over the floor |
| Death | `Death` | |

## Krag and Dorn (`brothers`; Dorn is the boss, model `dorn`; Krag comes at 75% as a second enemy, model `krag`)

Hero: Grux twice, `ParagonGrux`. Dorn in the red outfit, Krag as the warchief. Krag's health is always Dorn's, so one bar is
enough, and nobody can hurt or select him to any effect.

| Move | Clip | Effect |
| --- | --- | --- |
| Dorn: idle, swing | the ones Brannoch uses | |
| `four_strikes` cast 2.4 s, then four blows 0.35 s apart | `PrimaryAttack_FourStrikes`, so that its first blow lands when the cast ends | |
| `stampede` cast 1.4 s | Dorn: `Ultimate_Roar` | |
| Krag aims, 5.5 s the first time and 3.4 s after a miss | scrapes the ground: the start of `Stampede`, held | `P_Stampede_Cast`. The zone is a line that follows the marked raider, who has the aura `stampede_mark`. It ends at Dorn when he is in the way: that is when it should turn from red to green |
| Krag runs | `Stampede` on his `Leap` event, which gives the metres and seconds | `P_Stampede_Trail`, `P_Stampede_Step` |
| Aura `dazed` on both, 8 s | `Stun_Idle` | stars or dust over their heads, a heavy shake when they meet |
| Death | `Death_A` for Dorn, `Death_B` for Krag. Krag gets no death event of his own: he falls with the victory | |

## Osric (`osric`, model `soulkeeper`)

Hero: Sevarog, `ParagonSevarog`. Skins to try: MaskedReaper, Bloodred.

| Move | Clip | Effect |
| --- | --- | --- |
| Idle, swing | `Swing1_Slow` to `Swing3_Slow` | |
| `ghost_hand` cast 3.2 s | `Subjugation` | `P_GhostHand`, then `P_Sevarog_Subjugate_Blast` when it ends |
| `soul_harvest` cast 1.6 s, then 8 s in which the soul floats | `Soul_Siphon` for the cast, `Soul_Siphon_Targeting_Loop` while it floats | `P_SiphonCasting`. The zone is the soul itself: a small light that moves with the zone's centre, with a thread to its owner (aura `soulless`) |
| The soul is caught or eaten: event `Soaked`, amount 1 or 0 | | caught: the light flies back to its owner. Eaten: `P_SiphonImpact` on him |
| Aura `fed`, 1 to 4 stacks | `Stage_1` to `Stage_4` | `P_SoulStageEmbersBurst`, and he grows by 6% for each |
| `last_toll` cast 7 s, with the choice at its start | `Ultimate_Targeting_Loop`, then `Ultimate_Swing_120fps` when it ends | `P_UltActivate`, `P_Ult_GreenFlames` on the hammer |
| Death | `Death_front` | |

## Halvard (`halvard`, model `ice_king`; the ice around a raider is an enemy, model `ice_coffin`)

Hero: Revenant, `ParagonRevenant`, outfit FrostKing. A Revenant in the raid has the same body, so keep him larger and in this outfit.

| Move | Clip | Effect |
| --- | --- | --- |
| `four_shots` cast 1.6 s | `RMB_Reload_Slow` | the four get a name in order: auras `shot_1` to `shot_3`, and `last_shot` for the deadly one. That mark has to stand out from the others and count down, since the whole boss is about reading it |
| Each shot: event `Launch` with text `four_shots`, first after 4 s, then every 2.5 s | the clip for the revolver's normal shot, facing the target | a bright tracer that hits at once; the last one heavier |
| `cold_coffin` cast 1.8 s | `E_Ability` | a block of ice around the raider with the aura `frozen`, for as long as the enemy `ice_coffin` lives. It needs a model of its own (any ice mesh); it never moves or strikes. Shards when it breaks |
| `winter_court` cast 4 s | `R_Ability_Targeting_Loop`, then `R_Ability` | frost runs over the whole floor |
| Death | `Death_Backward` | |

## Edric (`edric`, model `drowned_champion`; his soldiers are enemies, model `drowned`)

Hero: Kwang, outfit `Kwang/Frostwalker`. Soldiers: the same body in `Kwang/Albino`, about 0.75 of a raider's size, no lightning. Place: the far shore of the frozen lake.

| Move | Clip | Effect |
| --- | --- | --- |
| Idle, swing | `PrimaryAttack_A_Slow` to `PrimaryAttack_D_Slow` | |
| `the_drowned` (calls six soldiers) | `Emote_RallyUp` | each soldier climbs out of a hole in the ice |
| `planted_blade` | `Ability_R_Intro`, then `Ability_R`: the sword goes into the ground at 0.45 s | the zone is a circle around the sword, 7 m wide from its centre on normal and 9 m from heroic on, so take its radius from the zone. It warns for 3 s, then burns for 14 s |
| While the zone exists | he fights on without the sword | the sword stands in the ice at the zone's centre until the zone is gone, then `Ability_Q_Catch` |
| Aura `blade_ward` on him | | a shell of blue light around him, with a thread to the sword. He takes almost no damage while it is up, so the moment it goes out has to be easy to see |
| `thunderclap`, from 35% | `Ability_RMB_NoSword` while the sword is in the ice, otherwise `Ability_RMB`: it strikes at 0.48 s | lightning on everybody at once |
| Death | `Death_Bwd` | |

## What changes from heroic on

| Boss | Change | To draw |
| --- | --- | --- |
| Brannoch | two boulders at once | nothing new |
| Grenna | three pups | nothing new |
| Gorrum | Earthshaker takes 4.6 s, not 6 s | the clip has to follow the cast time |
| Nettle | three seeds | nothing new |
| Aldith | Judgement needs all five | the number on the zone |
| Lisbeth | the beam turns faster | follows the zone |
| Krag and Dorn | Krag comes almost at once | nothing new |
| Osric | two souls float at once | a thread from each soul to its own owner |
| Edric | a wider circle | the zone's radius |
| Halvard | the last two shots are both `last_shot` | two marks may stand out at once |
