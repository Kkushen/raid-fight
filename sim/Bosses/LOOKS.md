# Which clip and effect belongs to which move

For the bosses for five. Clip names come from the files under `unreal/Content/Paragon*`. Nobody has watched them for this
yet, so the timing within a clip still has to be found. An unknown boss shows up as Grux until `Looks.cpp` knows it.
"Zone" is the ring on the ground, which the rules send as a zone with the same id.

## Ashka (`ashka`, model `wolf`; pups `pup`, model `wolf_pup`)

Hero: Shinbi's spirit wolf, `Shinbi/Shinbi_Wolf/Meshes/Shinbi_Wolf`, about three times as big. The pups are the same wolf, small.

| Move | Clip | Effect |
| --- | --- | --- |
| Idle, bite, run | `Wolf_ScreenMenu_C_Breath`, `Temp_Wolf_Attack`, `Temp_Wolf_Run` | `M_Wolf_Ribbon_Trail` behind her when she runs |
| `pounce` cast 1.2 s, then 2.8 s until she lands | crouch with the start of `Temp_Wolf_LeapAttack`, held; the rest on the `Leap` event, which gives the 0.7 s in the air | dust where she lands |
| `the_pack` cast 2 s | `Wolf_ScreenSelect_A` | pups arrive with `Temp_Wolf_Spawn` |
| Death, hers and theirs | there is no clip | `P_Mudang_WolfRemoval`, and the body fades out |
