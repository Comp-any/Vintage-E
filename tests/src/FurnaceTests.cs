using System;
using System.Collections.Generic;
using System.Linq;
using TestHarness;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace VintageE
{
    /// <summary>The matter furnaces: cooking on charcoal and on EMC, and the window's mode button (heating mode).</summary>
    public sealed class FurnaceTests : VeTest
    {
        readonly Item charcoal, meat;

        FurnaceTests(Ctx c) : base(c)
        {
            charcoal = sapi.World.GetItem(new AssetLocation("game:charcoal"));
            meat = sapi.World.GetItem(new AssetLocation("game:redmeat-raw"));
        }

        [LiveTest("FurnaceTests: a dark furnace cooks on charcoal", Seconds = 10)]
        static void DarkFurnaceCooksOnCharcoal(Ctx c, BlockPos at) => new FurnaceTests(c).CookOnCharcoal(at);
        [LiveTest("FurnaceTests: a red furnace cooks on EMC", Seconds = 10)]
        static void RedFurnaceCooksOnEmc(Ctx c, BlockPos at) => new FurnaceTests(c).CookOnEmc(at);
        [LiveTest("FurnaceTests: heating and normal mode on EMC", Seconds = 10)]
        static void FurnaceModesOnEmc(Ctx c, BlockPos at) => new FurnaceTests(c).ModesOnEmc(at);
        [LiveTest("FurnaceTests: heating mode lights cold fuel", Seconds = 10)]
        static void HeatingModeLightsColdFuel(Ctx c, BlockPos at) => new FurnaceTests(c).ColdFuel(at);

        void CookOnCharcoal(BlockPos at)
        {
            Action done = Hold("dark furnace on charcoal");
            Pad(at, 1, 3);
            BlockEntityFirepit fuelled = PlaceFurnace(at, "dark");
            Check(charcoal != null && meat != null, "found charcoal and raw red meat");
            if (fuelled != null && charcoal != null && meat != null)
            {
                // A full stack: the furnace ticks on real time, so a few seconds the server spends on other
                // checks come as one long tick that burns a whole piece; with 4 it could burn out before the meat cooked.
                fuelled.fuelSlot.Itemstack = new ItemStack(charcoal, 64);
                fuelled.inputSlot.Itemstack = new ItemStack(meat, 1);
                fuelled.canIgniteFuel = true;
                fuelled.MarkDirty(true);
            }
            Cooked("dark furnace on charcoal", fuelled, done);
        }

        void CookOnEmc(BlockPos at)
        {
            Action done = Hold("red furnace on EMC");
            Pad(at, 1, 3);
            BlockEntityFirepit onEmc = PlaceFurnace(at, "red");
            Check(meat != null, "found raw red meat");
            if (onEmc is BEMatterFurnace emcFurnace && meat != null)
            {
                emcFurnace.inputSlot.Itemstack = new ItemStack(meat, 1);
                decimal took = emcFurnace.AcceptEmc(500);
                Check(took == 500, "red furnace accepts 500 EMC");
                emcFurnace.MarkDirty(true);
            }
            Cooked("red furnace on EMC", onEmc, done);
        }

        void Cooked(string label, BlockEntityFirepit be, Action done) =>
            Until(40, () => IsCooked(be), label, done, () => { Report(label, be); done(); });

        static bool IsCooked(BlockEntityFirepit be) => be?.outputSlot?.Itemstack?.Collectible?.Code?.Path?.Contains("cooked") == true;

        void Report(string label, BlockEntityFirepit be)
        {
            if (be == null) { Check(false, label + ": no furnace"); return; }
            Block now = sapi.World.BlockAccessor.GetBlock(be.Pos);
            ItemStack output = be.outputSlot?.Itemstack;
            ItemStack input = be.inputSlot?.Itemstack;
            Line($"  {label}: block {now?.Code}, {be.furnaceTemperature:0} °C, max {be.maxTemperature}, burning {be.IsBurning}, fuel {be.fuelSlot?.Itemstack?.Collectible.Code} x{be.fuelSlot?.StackSize}, input {input?.Collectible.Code} x{input?.StackSize}, output {output?.Collectible.Code} x{output?.StackSize}");
            Check(output?.Collectible?.Code?.Path?.Contains("cooked") == true, label + " cooked the meat");
        }

        // The furnace window's mode button. Heating mode keeps a furnace at its top temperature with
        // nothing to heat (on EMC, or relighting cold fuel); normal mode leaves an empty furnace alone.
        void ModesOnEmc(BlockPos at)
        {
            Action done = Hold("heating and normal mode on EMC");
            Pad(at, 3, 3);
            var heatEmc = PlaceFurnace(at, "dark") as BEMatterFurnace;
            var idleEmc = PlaceFurnace(at.AddCopy(2, 0, 0), "dark") as BEMatterFurnace;
            if (heatEmc != null && idleEmc != null)
            {
                heatEmc.AcceptEmc(500);
                idleEmc.AcceptEmc(500);
                heatEmc.SetHeatingMode(true);
                var saved = new TreeAttribute();
                heatEmc.ToTreeAttributes(saved);
                Check(saved.GetBool("vintageeHeating") && !idleEmc.HeatingMode, "a furnace's mode is saved with it (heating " + saved.GetBool("vintageeHeating") + ")");
                var reloaded = new TreeAttribute();
                idleEmc.ToTreeAttributes(reloaded);
                Check(!reloaded.GetBool("vintageeHeating"), "a furnace is in normal mode until switched");
            }
            // What the furnace did over the wait, not only at its end: the hottest it got.
            double heatEmcMax = 0;
            long watchFurnaces = sapi.Event.RegisterGameTickListener(_ =>
            {
                if (heatEmc != null) heatEmcMax = Math.Max(heatEmcMax, heatEmc.furnaceTemperature);
            }, 500);
            After(30000, "heating mode on EMC", done, () =>
            {
                sapi.Event.UnregisterGameTickListener(watchFurnaces);
                Check(heatEmc != null && heatEmc.IsBurning && heatEmc.furnaceTemperature > 300,
                    $"a furnace in heating mode with nothing to heat keeps itself hot on EMC ({heatEmc?.furnaceTemperature:0} °C, up to {heatEmcMax:0}, burning {heatEmc?.IsBurning})");
                Check(idleEmc != null && !idleEmc.IsBurning && idleEmc.furnaceTemperature < 100,
                    $"a furnace in normal mode with nothing to heat stays cold ({idleEmc?.furnaceTemperature:0} °C, burning {idleEmc?.IsBurning})");
                done();
            });
        }

        void ColdFuel(BlockPos at)
        {
            Action done = Hold("heating mode with cold fuel");
            Pad(at, 1, 3);
            var heatFuel = PlaceFurnace(at, "dark") as BEMatterFurnace;
            if (heatFuel != null && charcoal != null)
            {
                heatFuel.fuelSlot.Itemstack = new ItemStack(charcoal, 64);
                heatFuel.canIgniteFuel = false; // cold: the firepit would wait for a firestarter
                heatFuel.SetHeatingMode(true);
                heatFuel.MarkDirty(true);
            }
            // What the furnace did over the wait, not only at its end: the hottest it got and whether it burned.
            double heatFuelMax = 0;
            bool heatFuelLit = false;
            long watchFurnaces = sapi.Event.RegisterGameTickListener(_ =>
            {
                if (heatFuel != null) { heatFuelMax = Math.Max(heatFuelMax, heatFuel.furnaceTemperature); heatFuelLit |= heatFuel.IsBurning; }
            }, 500);
            Until(30, () => heatFuelLit && heatFuelMax > 300, "heating mode with cold fuel", done, () =>
            {
                sapi.Event.UnregisterGameTickListener(watchFurnaces);
                Check(heatFuel != null && heatFuelLit && heatFuelMax > 300,
                    $"a cold furnace with fuel lights itself in heating mode (up to {heatFuelMax:0} °C, now {heatFuel?.furnaceTemperature:0} °C, burning {heatFuel?.IsBurning}, fuel left {heatFuel?.fuelSlot?.StackSize})");
                done();
            });
        }
    }
}
