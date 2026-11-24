using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.Sound;
using VEF.Abilities;
using Command_Ability = VEF.Abilities.Command_Ability;

namespace MedicWarcasket;

// The Medic shoulders' active: the pilot walks to a patient (or is one), holds them for the
// jab, then gives a shot out of the shoulders' injector (vanilla's per-charge
// CompApparelReloadable, one reload item a shot, read off holder, which is why the two comps
// share the shoulders def). A shot is spent on one of two things: a patient with a heart
// attack, while the def's ShotExtension has the shot stop it (StopsHeartAttack), has every one
// removed and nothing else, announced top-left as a positive event naming them when the pilot
// is the player's or the patient is one vanilla would notify about
// (PawnUtility.ShouldSendNotificationAbout, so a raider medic's cure of a raider stays out of
// the player's feed); any other patient gets the MDWC_Adrenaline hediff at full severity, a
// fresh one or an existing one refreshed (set, not added: vanilla would merge the severities).
// A compat root may name one more hediff of each kind on the ShotExtension (its header): a
// second heart hediff the shot stops as it stops a heart attack, and a second hediff a surge
// doses (GiveDose). The message and the cursor line name whichever heart hediff is stopped by
// its own label.
// Apply is the one path, used by the cast toil, by the dressing's autocast toil and by a raider
// medic's cast (CompMedicAI) alike, so the charge, the cooldown and the sound are the same
// either way. Design in
// Docs/Specs/Adrenaline-Shot.md.
//
// A patient a non-player pilot's shot stands up (the hediff's pain factor lifts them in the
// add itself, through Pawn_HealthTracker.CheckForStateChange) rejoins the pilot's lord when
// they are of its faction and lordless (MedicAI.TryRejoin): a revived raider takes the raid's
// current duty instead of walking off the map through the colony's fire as a lordless hostile
// does, and goes for the weapon they dropped on going down, or the nearest they can use, before
// taking it up (MedicAI.TryRearm, after the re-add, whose duty refresh would cut short any job
// started before it). The player's own pilots never add anyone to a lord or send them after a
// weapon.
//
// Validation, in order: a pawn whose heart attack the shot stops is always valid, hostile or
// not, since a cure-only shot stands nobody up; otherwise no pawn hostile to the pilot, downed
// or not, since a shot that lifts a downed raider's pain can stand them back up (stricter than
// the dressing's rule, on purpose); otherwise no patient already at the top level, so a double
// click cannot waste a shot, while a patient further down may be refreshed.
//
// Autocast is offered (CanAutoCast) only while the pilot wears the armor whose dressing fires
// it (Ability_MechaniteDressing.ShotToFollow); VEF itself never fires an apparel ability. It
// is on by the def's autocastPlayerDefault, and the pilot's right-click is kept as a flip of
// that default (autoCastFlipped, scribed here) rather than in VEF's autoCast field, which
// every Init resets and so could never carry a default of on across the re-bind VEF runs on
// each wearer change and first gizmo draw; the def's default, patched or not, reads through to
// every pilot who has not flipped it. DoAction ignores a right-click without the armor, where
// VEF's would clear its flag.
//
// Gizmo: one cached Command_AdrenalineShot (VEF builds a new command, tooltip and all, on every
// request), with the enable state refreshed every call and the description from a cache keyed
// on the settings generation and the autocast state, the two things in it that change. The
// description is the def's, then a "Reloads with" paragraph naming the injector's AmmoDef
// (the reload item is a mod setting, so the def's text cannot name it), then the autocast line.
// Drawing is a flag the command raises around VEF's draw so AutoCast reads false there and
// VEF's top-right check, where the count sits, is not drawn; the command draws it top-left.
public class Ability_AdrenalineShot : Ability_MedicTargeted
{
    private Command_AdrenalineShot gizmo;
    private string description;
    private int descriptionGeneration = -1;
    private bool descriptionAutoCast;
    private bool autoCastFlipped;
    private readonly List<Hediff> stoppedScratch = new();

    // Raised by the command while VEF draws the button (see the header).
    public bool Drawing { get; set; }

    public CompApparelReloadable Injector => holder?.TryGetComp<CompApparelReloadable>();

    public string ShotsLabel => Injector is { } injector ? injector.LabelRemaining : null;

    public static Ability_AdrenalineShot WornBy(Pawn pilot) =>
        JobDriver_MedicCast.FindAbility(pilot, MDWC_DefOf.MDWC_AdrenalineShot) as Ability_AdrenalineShot;

    private ShotExtension Extension => def.GetModExtension<ShotExtension>();

    // The patient's hediffs this shot removes instead of adding the surge: vanilla's heart
    // attack while the def's ShotExtension has the shot stop it, and the heart hediff a compat
    // root names there while its own flag is on (both mod settings).
    private void FillStopped(Pawn patient, List<Hediff> outHediffs)
    {
        outHediffs.Clear();
        ShotExtension extension = Extension;
        List<Hediff> hediffs = patient.health?.hediffSet.hediffs;
        if (extension == null || hediffs == null)
            return;
        HediffDef arrest = extension.StoppedArrest;
        for (int i = 0; i < hediffs.Count; i++)
        {
            HediffDef hediff = hediffs[i].def;
            if ((extension.stopsHeartAttacks && hediff == MDWC_DefOf.HeartAttack) || (arrest != null && hediff == arrest))
                outHediffs.Add(hediffs[i]);
        }
    }

    // Whether this shot would stop the patient's heart attack, or the other heart hediff it
    // stops. Every heart attack rule asks this.
    public bool StopsHeartAttack(Pawn patient)
    {
        FillStopped(patient, stoppedScratch);
        return stoppedScratch.Count > 0;
    }

    private static Hediff Adrenaline(Pawn patient) =>
        patient.health?.hediffSet.GetFirstHediffOfDef(MDWC_DefOf.MDWC_Adrenaline);

    private static bool AtTopLevel(Pawn patient) =>
        Adrenaline(patient) is { } hediff && hediff.CurStageIndex == hediff.def.stages.Count - 1;

    private Pawn Patient => pawn?.GetComp<CompAbilities>()?.currentlyCastingTargets?.FirstOrDefault().Thing as Pawn;

    public override bool CanAutoCast =>
        pawn != null && JobDriver_MedicCast.FindAbility(pawn, MDWC_DefOf.MDWC_MechaniteDressing) != null;

    public override bool AutoCast => !Drawing && pawn != null && CanAutoCast
        && (pawn.IsColonistPlayerControlled ? def.autocastPlayerDefault != autoCastFlipped : pawn.Spawned);

    // A right-click flips the toggle while the armor offers it and does nothing otherwise; a
    // left-click targets as VEF's does.
    public override void DoAction()
    {
        if (Event.current.button != 1)
        {
            base.DoAction();
            return;
        }
        if (!CanAutoCast)
            return;
        SoundDefOf.Tick_Tiny.PlayOneShotOnCamera();
        autoCastFlipped = !autoCastFlipped;
    }

    public override void Init()
    {
        base.Init();
        gizmo = null;
        description = null;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref autoCastFlipped, "autoCastFlipped");
    }

    public override bool IsEnabledForPawn(out string reason)
    {
        if (!base.IsEnabledForPawn(out reason))
            return false;
        CompApparelReloadable injector = Injector;
        if (injector == null)
            return false;
        if (injector.RemainingCharges > 0)
            return true;
        reason = "MDWC_NoShotsLoaded".Translate();
        return false;
    }

    public override bool ValidateTarget(LocalTargetInfo target, bool showMessages = true)
    {
        if (!base.ValidateTarget(target, showMessages))
            return false;
        if (target.Thing is not Pawn patient || !patient.Spawned || patient.Dead)
            return false;
        if (StopsHeartAttack(patient))
            return true;
        if (patient != pawn && patient.HostileTo(pawn))
        {
            if (showMessages)
                Messages.Message("MDWC_ShotHostile".Translate(patient.LabelShortCap), patient, MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        if (AtTopLevel(patient))
        {
            if (showMessages)
                Messages.Message("MDWC_ShotAlreadyRushing".Translate(patient.LabelShortCap), patient, MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        return true;
    }

    public override bool CheckBeforeWarmup(Pawn patient)
    {
        if (!ValidateTarget(patient, ReportsToPlayer))
            return false;
        if (Injector is { RemainingCharges: > 0 })
            return true;
        if (ReportsToPlayer)
            Messages.Message("MDWC_NoShotsLoaded".Translate(), pawn, MessageTypeDefOf.RejectInput, historical: false);
        return false;
    }

    // The jab's warmup holds a conscious patient; one carried out of reach ends the job with
    // nothing spent and no cooldown.
    public override void WarmupToil(Toil toil)
    {
        base.WarmupToil(toil);
        toil.AddPreTickAction(() =>
        {
            Pawn patient = Patient;
            if (patient == null)
                return;
            if (!InReach(patient))
            {
                pawn.jobs.EndCurrentJob(JobCondition.Incompletable);
                return;
            }
            RefreshStun(patient);
        });
    }

    // No base.Cast: its first line would start the cooldown and its remaining steps (goodwill,
    // extensions, flecks, castSound) are unused; Apply does the one thing the shot needs.
    public override void Cast(params GlobalTargetInfo[] targets)
    {
        if (targets.Length > 0 && targets[0].Thing is Pawn patient)
            Apply(patient);
    }

    // The shot itself, for the cast toil and the dressing's autocast alike: a charge, then
    // the heart or the surge, the re-add of a raider it stood up, the sound, and the cooldown
    // where VEF's Cast would have set it.
    public void Apply(Pawn patient)
    {
        CompApparelReloadable injector = Injector;
        if (injector == null || injector.RemainingCharges <= 0 || patient == null || patient.Dead)
            return;
        injector.UsedOnce();
        if (StopsHeartAttack(patient))
        {
            List<Hediff> attacks = stoppedScratch.ToList();
            string stopped = attacks[0].def.label;
            foreach (Hediff attack in attacks)
                patient.health.RemoveHediff(attack);
            if (ReportsToPlayer || PawnUtility.ShouldSendNotificationAbout(patient))
                Messages.Message("MDWC_HeartAttackStopped".Translate(patient.LabelShortCap, stopped), patient, MessageTypeDefOf.PositiveEvent);
        }
        else
        {
            if (Adrenaline(patient) is { } existing)
                existing.Severity = MDWC_DefOf.MDWC_Adrenaline.initialSeverity;
            else
                patient.health.AddHediff(MDWC_DefOf.MDWC_Adrenaline);
            GiveDose(patient);
        }
        if (pawn != null && pawn.Faction != Faction.OfPlayer)
        {
            MedicAI.TryRejoin(pawn, patient);
            MedicAI.TryRearm(pawn, patient);
        }
        if (patient.Spawned)
            MDWC_DefOf.Ingest_Inject.PlayOneShot(new TargetInfo(patient.Position, patient.Map));
        cooldown = Find.TickManager.TicksGame + GetCooldownForPawn();
    }

    // The surge's second hediff, where a compat root names one on the ShotExtension and its
    // flag is on: raised by the extension's dose up to its cap (ShotExtension.Dosed), a fresh
    // one added first where the patient has none. Set on the first instance, the one its own
    // mod reads, and never added to, as with our own hediff.
    private void GiveDose(Pawn patient)
    {
        ShotExtension extension = Extension;
        HediffDef dose = extension?.Dose;
        if (dose == null)
            return;
        Hediff existing = patient.health.hediffSet.GetFirstHediffOfDef(dose);
        float current = existing?.Severity ?? 0f;
        float dosed = ShotExtension.Dosed(current, extension.doseSeverity, extension.doseSeverityCap);
        if (dosed <= current)
            return;
        existing ??= patient.health.AddHediff(dose);
        existing.Severity = dosed;
    }

    // The label beside the cursor: the shots loaded and, over a patient with a heart attack,
    // what the shot will do about it.
    public override string ExtraLabelMouseAttachment(LocalTargetInfo target)
    {
        CompApparelReloadable injector = Injector;
        if (injector == null)
            return null;
        string first = "MDWC_ShotsLabel".Translate(injector.RemainingCharges, injector.MaxCharges);
        if (target.Thing is Pawn patient && StopsHeartAttack(patient) && ValidateTarget(patient, showMessages: false))
        {
            FillStopped(patient, stoppedScratch);
            return first + "\n" + "MDWC_ShotStopsHeartAttack".Translate(stoppedScratch[0].def.label);
        }
        return first;
    }

    public override string GetDescriptionForPawn()
    {
        bool auto = AutoCast;
        int generation = MedicWarcasketSettings.Generation;
        if (description != null && descriptionGeneration == generation && descriptionAutoCast == auto)
            return description;
        descriptionGeneration = generation;
        descriptionAutoCast = auto;
        description = base.GetDescriptionForPawn();
        if (Injector?.AmmoDef is { } item)
            description += "\n\n" + "MDWC_ReloadsWith".Translate(item.label);
        if (CanAutoCast)
            description += "\n" + "MDWC_ShotAutocastDesc".Translate();
        return description;
    }

    public override Gizmo GetGizmo()
    {
        ReconcileSettings();
        if (gizmo == null)
        {
            gizmo = (Command_AdrenalineShot)(Command_Ability)base.GetGizmo();
            return gizmo;
        }
        gizmo.Disabled = !IsEnabledForPawn(out string reason);
        gizmo.disabledReason = reason.Colorize(ColorLibrary.RedReadable);
        gizmo.defaultDesc = GetDescriptionForPawn();
        return gizmo;
    }
}
