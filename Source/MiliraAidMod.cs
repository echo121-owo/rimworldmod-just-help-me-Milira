using System;
using System.Globalization;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace JustHelpMeMilira;

public sealed class MiliraAidSettings : ModSettings
{
    public float AidMultiplier = 1.5f;
    public int MaxMilira = 5;

    public void Normalize()
    {
        AidMultiplier = float.IsFinite(AidMultiplier) ? Math.Clamp(AidMultiplier, 1f, 3f) : 1.5f;
        MaxMilira = Math.Clamp(MaxMilira, 0, 5);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref AidMultiplier, "aidMultiplier", 1.5f);
        Scribe_Values.Look(ref MaxMilira, "maxMilira", 5);
        Normalize();
    }
}

public sealed class MiliraAidMod : Mod
{
    internal static MiliraAidSettings Settings = new MiliraAidSettings();

    public MiliraAidMod(ModContentPack content) : base(content)
    {
        Settings = GetSettings<MiliraAidSettings>();
        Settings.Normalize();
        new Harmony("echo121.justhelpme.milira").PatchAll(typeof(MiliraAidMod).Assembly);
    }

    public override string SettingsCategory() => "JHMM.Title".Translate();

    public override void DoSettingsWindowContents(Rect inRect)
    {
        Settings.Normalize();
        var listing = new Listing_Standard();
        listing.Begin(inRect);
        listing.Label("JHMM.Multiplier".Translate(Settings.AidMultiplier.ToString("0.0", CultureInfo.InvariantCulture)));
        Settings.AidMultiplier = (float)Math.Round(listing.Slider(Settings.AidMultiplier, 1f, 3f) * 10f) / 10f;
        listing.Gap();
        listing.Label("JHMM.MaxMilira".Translate(Settings.MaxMilira));
        Settings.MaxMilira = (int)Math.Round(listing.Slider(Settings.MaxMilira, 0f, 5f));
        listing.Gap();
        listing.Label("JHMM.Explanation".Translate());
        listing.Gap();
        if (listing.ButtonText("JHMM.Reset".Translate()))
        {
            Settings.AidMultiplier = 1.5f;
            Settings.MaxMilira = 5;
        }
        listing.End();
    }
}
