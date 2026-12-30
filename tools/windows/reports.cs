// The windows that explain: /emc dump (why this value), /emc loops, and the EMC doctor (/emc diagnose), in its own window and in the older list window.
// The doctor's pages are real ones the test server saved (pages/diagnose-*.txt).
using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using VintageE;
using WindowPreview;

static class ReportWindows
{
    static EmcReportPacket Make(string kind, string key, string title, params (string text, EmcLineStyle style, int indent)[] lines) => new EmcReportPacket
    {
        Kind = kind, Key = key, Title = title, File = "vintagee-dump.txt",
        Texts = lines.Select(l => l.text).ToArray(), Styles = lines.Select(l => (byte)l.style).ToArray(), Indents = lines.Select(l => (byte)l.indent).ToArray()
    };

    static string L(string key, params object[] args) => Lang.Get("vintagee:" + key, args);

    static EmcReportPacket Dump(Preview p)
    {
        Ve.World(p);
        const EmcLineStyle T = EmcLineStyle.Text, N = EmcLineStyle.Note, Tot = EmcLineStyle.Total, W = EmcLineStyle.Warn, H = EmcLineStyle.Heading;
        return Make(EmcReport.DumpKind, "i:game:ingot-tinbronze", L("dumpgui-title", "Tin bronze ingot"),
            (L("dumpgui-worth", "[[i:game:ingot-tinbronze]]", "140.8"), Tot, 0),
            (L("dumpgui-stacktotal", 12, "1,689.6"), Tot, 0),
            (L("dumpgui-code", "game:ingot-tinbronze"), N, 0),
            (L("dump-cached"), W, 0),
            (L("dumpgui-known"), N, 0),
            (L("dumpgui-sec-held"), H, 0),
            (L("dumpgui-base", "140.8"), T, 0),
            (L("dumpgui-nofactors"), N, 0),
            (L("dumpgui-result", "140.8"), Tot, 0),
            (L("dumpgui-resultstack", 12, "1,689.6"), Tot, 0),
            ("Where the value comes from", H, 0),
            ("Alloy: 9 [[i:game:ingot-copper]] (128 each) + 1 [[i:game:ingot-gold]] (256 each) make 10, so one is worth 140.8", T, 0),
            ("[[i:game:ingot-copper]] 128: smelted from 20 [[i:game:nugget-nativecopper]] (6.4 each)", T, 1),
            ("[[i:game:nugget-nativecopper]] 6.4: a base value from the value file vintagee-emc.json", N, 2),
            ("[[i:game:ingot-gold]] 256: a base value from the value file vintagee-emc.json", T, 1),
            ("Other ways to make it (2), none cheaper", H, 0),
            ("Smithing: 1 [[i:game:shield-woodmetal-gold]] gives 1,234,567.89, far more than the alloy; the cheapest way sets the value", T, 0),
            ("Barrel: 4 [[i:vintagee:covalencedust-high]] + 1 [[i:game:ingot-copper]] would make it worth 1,152.25", T, 0),
            (L("dump-notransmute"), W, 0));
    }

    [Window("report-why-this-value")]
    static void Why(Preview p) => p.Show(new GuiDialogEmcReport(p.Api, Dump(p), (k, s) => { }, () => { }, k => { }, (a, b) => { }));

    [Window("report-no-value")]
    static void NoValue(Preview p)
    {
        Ve.World(p);
        const EmcLineStyle T = EmcLineStyle.Text, N = EmcLineStyle.Note, Tot = EmcLineStyle.Total, W = EmcLineStyle.Warn;
        p.Show(new GuiDialogEmcReport(p.Api, Make(EmcReport.DumpKind, "i:game:figurehead-eidolon", L("dumpgui-title", "Eidolon figurehead"),
            (L("dumpgui-worthnone", "[[i:game:figurehead-eidolon]]"), Tot, 0),
            (L("dumpgui-code", "game:figurehead-eidolon"), N, 0),
            (L("dump-norecipe"), W, 0),
            (L("dump-ways", 2), T, 0),
            (L("dump-lacks", "[[i:game:ingot-stainlesssteel]]", "nothing makes it"), T, 1),
            (L("dump-loop", "[[i:game:metalbit-stainlesssteel]], [[i:game:ingot-stainlesssteel]]"), W, 1),
            (L("dumpgui-resultnone"), Tot, 0)) is var packet ? Without(packet) : null, (k, s) => { }, () => { }, k => { }));
    }

    static EmcReportPacket Without(EmcReportPacket packet) { packet.File = null; return packet; }

    [Window("report-loops")]
    static void Loops(Preview p)
    {
        Ve.World(p);
        const EmcLineStyle T = EmcLineStyle.Text, N = EmcLineStyle.Note, Tot = EmcLineStyle.Total, H = EmcLineStyle.Heading;
        p.Show(new GuiDialogEmcReport(p.Api, Make(EmcReport.LoopsKind, "", L("loopgui-title"),
            (L("loopgui-header", 2), Tot, 0),
            (L("loopgui-help"), N, 0),
            (L("loopgui-loop", 1, 2), H, 0),
            (L("loopgui-step", "[[i:game:ingot-stainlesssteel]]", "[[i:game:metalbit-stainlesssteel]]", "smelting") + ", " + L("loopgui-step", "[[i:game:metalbit-stainlesssteel]]", "[[i:game:ingot-stainlesssteel]]", "chiselling"), T, 0),
            (L("loopgui-loop", 2, 3), H, 0),
            (L("loopgui-step", "[[i:vinteng:temporalmatrix-matrix]]", "[[i:vinteng:vecncprogram-grid-blank]]", "the CNC machine") + ", " + L("loopgui-step", "[[i:vinteng:vecncprogram-grid-blank]]", "[[i:game:gear-temporal]]", "crafting") + ", " + L("loopgui-step", "[[i:game:gear-temporal]]", "[[i:vinteng:temporalmatrix-matrix]]", "the matrix"), T, 0),
            (L("loopgui-settledheader", 1), H, 0),
            (L("loopgui-settledhelp"), N, 0),
            (L("loopgui-settled", 1, 2), H, 0),
            (L("loopgui-step", "[[b:game:glass-vintage]]", "[[i:game:gem-diamond-rough]]", "crafting"), T, 0),
            ("[[b:game:glass-vintage]] 256, [[i:game:gem-diamond-rough]] 8,192", N, 1)), (k, s) => { }, () => { }, k => { }));
    }

    [Window("report-loops-none")]
    static void NoLoops(Preview p) => p.Show(new GuiDialogEmcReport(p.Api, Make(EmcReport.LoopsKind, "", L("loopgui-title"), (L("loop-none"), EmcLineStyle.Total, 0)), (k, s) => { }, () => { }, k => { }));

    // The doctor's pages in the list window (what a server without the newer window, or /emc diagnose from the console's player, shows).
    [Window("report-doctor-overview")]
    static void ReportOverview(Preview p) => p.Show(new GuiDialogEmcReport(p.Api, Ve.Page(p, "diagnose-overview.txt", EmcReport.DiagnoseKind, "overview|"), (k, s) => { }, () => { }, k => { }, (a, b) => { }));

    [Window("report-doctor-overview-all-open")]
    static void ReportOverviewOpen(Preview p)
    {
        var d = p.Show(new GuiDialogEmcReport(p.Api, Ve.Page(p, "diagnose-overview.txt", EmcReport.DiagnoseKind, "overview|"), (k, s) => { }, () => { }, k => { }, (a, b) => { }));
        Ve.Do(d, "OnExpandAll");
    }

    // ---- the EMC doctor's own window ----

    static GuiDialogEmcDoctor Doctor(Preview p, string page, string key) => p.Show(new GuiDialogEmcDoctor(p.Api, Ve.Page(p, page, EmcReport.DiagnoseKind, key), (a, b) => { }, (k, s) => { }, k => { }));

    static int Card(GuiDialogEmcDoctor d, string words)
    {
        var packet = Ve.Get<EmcReportPacket>(d, "current");
        return Array.FindIndex(packet.Texts, t => t.Contains(words));
    }

    [Window("doctor-overview")]
    static void DoctorOverview(Preview p) => Doctor(p, "diagnose-overview.txt", "overview|");

    [Window("doctor-overview-cards-open")]
    static void DoctorOpen(Preview p)
    {
        var d = Doctor(p, "diagnose-overview.txt", "overview|");
        Ve.Do(d, "Toggle", Card(d, "Items without a value"));
        Ve.Do(d, "Toggle", Card(d, "Blacklist: 4"));
    }

    [Window("doctor-overview-variants-open")]
    static void DoctorVariants(Preview p)
    {
        var d = Doctor(p, "diagnose-overview.txt", "overview|");
        Ve.Do(d, "ToggleFilter", "Ok");
        Ve.Do(d, "Toggle", Card(d, "Variants: 19"));
    }

    [Window("doctor-checks")]
    static void DoctorChecks(Preview p) => Doctor(p, "diagnose-checks.txt", "checks|");

    [Window("doctor-item")]
    static void DoctorItem(Preview p)
    {
        var d = Doctor(p, "diagnose-item-game_ingot-copper.txt", "item|game:ingot-copper");
        var packet = Ve.Get<EmcReportPacket>(d, "current");
        int first = Array.FindIndex(packet.Styles, s => s == (byte)EmcLineStyle.Check);
        if (first >= 0) Ve.Do(d, "Toggle", first);
    }

    [Window("doctor-trace")]
    static void DoctorTrace(Preview p) => Doctor(p, "diagnose-trace-game_ingot-tinbronze.txt", "trace|game:ingot-tinbronze");

    [Window("doctor-symptoms")]
    static void DoctorSymptoms(Preview p) => Doctor(p, "diagnose-symptom.txt", "symptom|");

    [Window("doctor-no-value")]
    static void DoctorNoValue(Preview p) => Doctor(p, "diagnose-novalue.txt", "novalue|");

    [Window("doctor-health")]
    static void DoctorHealth(Preview p) => Doctor(p, "diagnose-health.txt", "health|");

    [Window("doctor-methods")]
    static void DoctorMethods(Preview p) => Doctor(p, "diagnose-methods-overview.txt", "methods|");

    [Window("doctor-busy")]
    static void DoctorBusy(Preview p)
    {
        var d = Doctor(p, "diagnose-overview.txt", "overview|");
        Ve.Do(d, "SetBusy", Lang.Get("vintagee:doctor-scanning"));
    }

    [Window("doctor-no-answer")]
    static void DoctorNoAnswer(Preview p)
    {
        var d = Doctor(p, "diagnose-overview.txt", "overview|");
        d.NoAnswer(Lang.Get("vintagee:doctor-noanswer"));
    }
}
