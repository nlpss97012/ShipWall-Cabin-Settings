using System;
using System.Reflection;
using RimWorld;
using UnityEngine;
using Verse;

namespace ShipWallShieldSettings
{
    public class ShieldCabinSettings : ModSettings
    {
        public int maxCount = 2;
        public float shieldRadius = 24.9f;
        public int shieldHitPoints = 500;
        public float batteryMaxEnergy = 1000f;
        public float fuelTankCapacity = 250f;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref maxCount, "maxCount", 2);
            Scribe_Values.Look(ref shieldRadius, "shieldRadius", 24.9f);
            Scribe_Values.Look(ref shieldHitPoints, "shieldHitPoints", 500);
            Scribe_Values.Look(ref batteryMaxEnergy, "batteryMaxEnergy", 1000f);
            Scribe_Values.Look(ref fuelTankCapacity, "fuelTankCapacity", 250f);
        }

        public void ResetToDefaults()
        {
            maxCount = 2;
            shieldRadius = 24.9f;
            shieldHitPoints = 500;
            batteryMaxEnergy = 1000f;
            fuelTankCapacity = 250f;
        }
    }

    public class ShieldCabinMod : Mod
    {
        public static ShieldCabinSettings Settings;

        public ShieldCabinMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<ShieldCabinSettings>();
            LongEventHandler.ExecuteWhenFinished(ApplySettingsToDef);
        }

        public override string SettingsCategory()
        {
            return "SWSC_ModTitle".Translate();
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Listing_Standard listing = new Listing_Standard();
            listing.Begin(inRect);

            listing.Label("SWSC_MaxCount".Translate(Settings.maxCount));
            Settings.maxCount = Mathf.RoundToInt(listing.Slider(Settings.maxCount, 1f, 50f));
            listing.Gap(6f);

            listing.Label("SWSC_Radius".Translate(Settings.shieldRadius.ToString("F1")));
            Settings.shieldRadius = (float)Math.Round(listing.Slider(Settings.shieldRadius, 10f, 100f), 1);
            listing.Gap(6f);

            listing.Label("SWSC_HitPoints".Translate(Settings.shieldHitPoints));
            Settings.shieldHitPoints = Mathf.RoundToInt(listing.Slider(Settings.shieldHitPoints, 500f, 50000f));
            listing.Gap(6f);

            listing.Label("SWSC_BatteryMax".Translate(Mathf.RoundToInt(Settings.batteryMaxEnergy)));
            Settings.batteryMaxEnergy = Mathf.RoundToInt(listing.Slider(Settings.batteryMaxEnergy, 500f, 50000f) / 100f) * 100f;
            listing.Gap(6f);

            listing.Label("SWSC_FuelCapacity".Translate(Mathf.RoundToInt(Settings.fuelTankCapacity)));
            Settings.fuelTankCapacity = Mathf.RoundToInt(listing.Slider(Settings.fuelTankCapacity, 100f, 10000f) / 50f) * 50f;
            listing.Gap(16f);

            if (listing.ButtonText("SWSC_ApplyBtn".Translate()))
            {
                Settings.Write();
                ApplySettingsToDef();
                Messages.Message("SWSC_AppliedMsg".Translate(), MessageTypeDefOf.TaskCompletion, false);
            }

            listing.Gap(6f);

            if (listing.ButtonText("SWSC_ResetBtn".Translate()))
            {
                Settings.ResetToDefaults();
                Settings.Write();
                ApplySettingsToDef();
                Messages.Message("SWSC_ResetMsg".Translate(), MessageTypeDefOf.NeutralEvent, false);
            }

            listing.End();
            base.DoSettingsWindowContents(inRect);
        }

        public static void ApplySettingsToDef()
        {
            // 1. 飛船護盾倉
            ThingDef shieldCabin = DefDatabase<ThingDef>.GetNamedSilentFail("ShipWallShieldGeneratorCabin");
            if (shieldCabin != null)
            {
                shieldCabin.specialDisplayRadius = Settings.shieldRadius;

                var facilityComp = shieldCabin.GetCompProperties<CompProperties_GravshipFacility>();
                if (facilityComp != null)
                {
                    facilityComp.maxSimultaneous = Settings.maxCount;
                }

                var shieldComp = shieldCabin.GetCompProperties<CompProperties_ProjectileInterceptor>();
                if (shieldComp != null)
                {
                    shieldComp.radius = Settings.shieldRadius;
                    shieldComp.hitPoints = Settings.shieldHitPoints;
                }
            }

            // 2. 蓄電池倉
            ThingDef batteryCabin = DefDatabase<ThingDef>.GetNamedSilentFail("ShipWallBatteryCabin");
            if (batteryCabin != null)
            {
                var batteryComp = batteryCabin.GetCompProperties<CompProperties_Battery>();
                if (batteryComp != null)
                {
                    batteryComp.storedEnergyMax = Settings.batteryMaxEnergy;
                }
            }

            // 3. 飛船燃料倉（同時相容原版油箱與 VCE 管道油箱）
            ThingDef fuelTankCabin = DefDatabase<ThingDef>.GetNamedSilentFail("ShipWallFuelTankCabin");
            if (fuelTankCabin != null)
            {
                var refuelableComp = fuelTankCabin.GetCompProperties<CompProperties_Refuelable>();
                if (refuelableComp != null)
                {
                    refuelableComp.fuelCapacity = Settings.fuelTankCapacity;
                }

                if (fuelTankCabin.comps != null)
                {
                    foreach (var comp in fuelTankCabin.comps)
                    {
                        if (comp != null && comp.GetType().FullName == "PipeSystem.CompProperties_ResourceStorage")
                        {
                            FieldInfo capField = comp.GetType().GetField("storageCapacity", BindingFlags.Public | BindingFlags.Instance);
                            if (capField != null)
                            {
                                capField.SetValue(comp, Settings.fuelTankCapacity);
                            }
                        }
                    }
                }
            }
        }
    }
}

