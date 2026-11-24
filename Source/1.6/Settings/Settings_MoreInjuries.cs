using System.IO;
using UnityEngine;
using Verse;

namespace MedicWarcasket;

// More Injuries section: the two boxes that mod's compat root (1.6/Mods/MoreInjuries, whose
// patch header has the design) puts on the adrenaline shot. On the MDWC_AdrenalineShot
// AbilityDef's ShotExtension the epinephrine box overrides givesDose and the cardiac arrest box
// stopsArrests. Each box names the other mod's hediff by its own label, as the heart attack box
// names vanilla's, the arrest in vanilla's ThreatColor.
//
// The section is drawn only while that mod is active, and a box only while the hediff it acts
// on exists: the root's patch names both by defName, so with the mod off, or a def renamed
// upstream, the extension resolves nothing and there is nothing to offer. A saved choice is
// kept either way and written onto the extension regardless, where it does nothing until the
// hediff is back.
//
// The header is the other mod's own name off its metadata, so it reads as the mod list does and
// needs no string of ours, with the mod's icon where it ships one. ModMetaData.Icon answers a
// mod without one with vanilla's generic mod icon (verified on 1.7), which says nothing here,
// so that case is told apart by the two places the game itself looks, modIconPath and
// About/ModIcon.png, and drawn as text alone. The icon is read off the metadata at draw time;
// the game caches it there. The section has no summary line: its two boxes are all it holds.
public partial class MedicWarcasketSettings
{
    private const string MoreInjuriesId = "Th3Fr3d.ExtendedInjuries";

    // Whether a surge also raises the other mod's adrenaline (the ShotExtension's givesDose).
    public readonly ToggleSetting shotDose = new("ShotDose");

    // Whether a shot stops the other mod's cardiac arrest (the ShotExtension's stopsArrests).
    public readonly ToggleSetting shotArrest = new("ShotArrest");

    // The active mod, or null, whether it ships an icon of its own, and the two hediffs as the
    // extension resolves them; all re-read on every LoadDefaultsFromDefs.
    private ModMetaData moreInjuries;
    private bool moreInjuriesHasIcon;
    private HediffDef doseHediff;
    private HediffDef arrestHediff;

    private void ExposeMoreInjuriesSettings()
    {
        shotDose.ExposeData();
        shotArrest.ExposeData();
    }

    private void LoadMoreInjuriesDefaults(Defs defs)
    {
        shotDose.DefaultValue = defs.shotExtension.givesDose;
        shotArrest.DefaultValue = defs.shotExtension.stopsArrests;
        shotDose.Term = () => doseHediff?.label;
        shotArrest.Term = () => arrestHediff?.label.Colorize(ColoredText.ThreatColor);
        doseHediff = defs.shotExtension.DoseHediff;
        arrestHediff = defs.shotExtension.ArrestHediff;
        moreInjuries = ModLister.GetActiveModWithIdentifier(MoreInjuriesId, ignorePostfix: true);
        moreInjuriesHasIcon = moreInjuries != null
            && (!moreInjuries.ModIconPath.NullOrEmpty() || File.Exists(moreInjuries.ModIconImagePath));
    }

    private void ApplyMoreInjuriesToDefs(Defs defs)
    {
        defs.shotExtension.givesDose = shotDose.Value;
        defs.shotExtension.stopsArrests = shotArrest.Value;
    }

    private void ResetMoreInjuriesSettings()
    {
        shotDose.Reset();
        shotArrest.Reset();
    }

    private void DrawMoreInjuriesSection(Listing_Standard listing)
    {
        if (moreInjuries == null || (doseHediff == null && arrestHediff == null))
            return;
        Texture icon = moreInjuriesHasIcon ? moreInjuries.Icon : null;
        SectionHeaderLabeled(listing, moreInjuries.Name, icon, null);
        if (doseHediff != null)
            shotDose.DoRow(listing);
        if (arrestHediff != null)
            shotArrest.DoRow(listing);
    }
}
