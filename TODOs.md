# TODOs

- **More Injuries.** Run the checks under "More Injuries integration testing" below. At the next translation pass, retranslate `MDWC_ShotStopsHeartAttack` and `MDWC_HeartAttackStopped` and translate the `MDWC_ShotDose` and `MDWC_ShotArrest` keys
- **1.7 root.** Uncomment `borderMipMaps` in `1.6/Defs/Effects/Mote_DressingBeam.xml` when the 1.6 tree is frozen and copied up to 1.7
- **Intellectual work toggles.** Run the in-game checks in `Docs/Specs/Intellectual-Work.md` section 6 and decide whether to keep or roll back; if kept, retranslate `MDWC_WorkSummaryNone` and add a CHANGELOG line

## More Injuries integration testing

On 1.6 (the mod declares no 1.7 support), More Injuries active, dev mode on, one pilot in the full set and one patient.

- **Section:** the settings window ends in a section named after the mod with two boxes, epinephrine ticked and cardiac arrest unticked. With the mod off the section is gone
- **Dose:** shot on a clean patient gives our adrenaline and an adrenaline rush near 0.75
- **Cap:** dev-set the rush to 0.5, shot, it reads 0.95. Dev-set it to 1.5, shot, it stays 1.5
- **Dose off:** untick epinephrine, shot gives our adrenaline only
- **Arrest off:** dev-add cardiac arrest, the cursor shows no "Stops" line, the shot gives the boost and the arrest stays
- **Arrest on:** tick the box, the cursor reads "Stops the cardiac arrest", the shot removes it, gives no boost, and the message names it
- **Heart attack:** a vanilla heart attack still stops, named as "heart attack" in both places
- **Beam:** dev-add chemical damage to the liver, the dressing skips it and spends no kits
- **Log:** no errors naming Medic Warcasket or `MDWC_`
