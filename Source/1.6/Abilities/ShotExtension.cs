using System;
using Verse;

namespace MedicWarcasket;

// The adrenaline shot's rules beyond what VEF's AbilityDef carries, as a plain DefModExtension
// on MDWC_AdrenalineShot, invisible to VEF as the dressing's DressingExtension is. Values live in
// the def XML, rationale in its header; stopsHeartAttacks is a mod setting defaulting to it.
//
// stopsHeartAttacks is read by Ability_AdrenalineShot.StopsHeartAttack, the one test every
// heart attack rule goes through: the target check (a patient with a heart attack is valid
// hostile or not, and at any adrenaline level), the cast (the attack removed instead of the
// surge), the cursor's "Stops the heart attack" line, and the dressing's autocast exception for
// a bed patient (Ability_MechaniteDressing.ShotToFollow). With it off, a patient with a heart
// attack is any other patient and gets the surge, and a raider medic's patient test, which is
// ValidateTarget, follows.
//
// The fields below it are another mod's hediffs, set only by a compat root's patch
// (1.6/Mods/MoreInjuries/Patches/ShotEpinephrine.xml has the values and their rationale) and
// empty otherwise, so the shot knows no mod by name. Each hediff is named by defName and looked
// up without complaint on every use, never held as a def reference: a def the other mod has
// renamed or dropped then costs the shot that one effect and logs nothing, where a
// cross-reference would log an error at every boot.
//   - doseHediff: a second hediff a surge raises alongside MDWC_Adrenaline, by doseSeverity a
//     shot and never above doseSeverityCap (Dosed), while givesDose is on. A shot that stops a
//     heart gives no dose, as it gives no surge.
//   - arrestHediff: a second heart hediff the shot stops while stopsArrests is on, through
//     the same StopsHeartAttack test, so every heart attack rule above covers it.
// givesDose and stopsArrests are mod settings defaulting to the patched values.
public class ShotExtension : DefModExtension
{
    // Whether a shot given to a patient with a heart attack removes the attack instead of
    // adding the surge.
    public bool stopsHeartAttacks = true;

    public string doseHediff;
    public float doseSeverity;
    public float doseSeverityCap;
    public bool givesDose;

    public string arrestHediff;
    public bool stopsArrests;

    // The named hediffs as the running mod list has them, whatever the two flags say; the
    // settings name their rows after these.
    public HediffDef DoseHediff => Named(doseHediff);
    public HediffDef ArrestHediff => Named(arrestHediff);

    // The same two as the shot acts on them: null while the flag is off.
    public HediffDef Dose => givesDose ? DoseHediff : null;
    public HediffDef StoppedArrest => stopsArrests ? ArrestHediff : null;

    private static HediffDef Named(string defName) =>
        defName.NullOrEmpty() ? null : DefDatabase<HediffDef>.GetNamedSilentFail(defName);

    // The dosed hediff's severity after a shot: raised by the dose but never past the cap, and
    // left alone where it already stands at or above the cap, since a shot never lowers what
    // the patient's own body or another injection put there.
    public static float Dosed(float current, float dose, float cap) =>
        current >= cap ? current : Math.Min(current + Math.Max(dose, 0f), cap);
}
