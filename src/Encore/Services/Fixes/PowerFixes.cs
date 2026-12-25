using System.Runtime.InteropServices;

namespace Encore.Services;

public static class PowerFixes
{
    private static readonly Guid Processor = new("54533251-82be-4824-96c1-47b60b740d00");
    private static readonly Guid Disk = new("0012ee47-9041-4b5d-9b77-535fba8b1442");
    private static readonly Guid General = new("fea3413e-7e05-4911-9a71-700331f1c294");
    private static readonly Guid Idle = new("2e601130-5351-4d9d-8e04-252966bad054");
    private static readonly Guid Display = new("7516b95f-f776-4464-8c53-06167f40cc99");
    private static readonly Guid Buttons = new("4f971e89-eebd-4455-a8de-9e59040e7347");

    public static IEnumerable<Fix> Create(Func<IReadOnlyList<Guid>> plans)
    {
        yield return Setting(plans, "turbo", "Processor turbo", "Lets the processor go above its normal speed. Some guides turn this off to save heat.", Processor, "be337238-0d82-4146-a960-4f3749d470c7", 2, now => now != 0) with { Gain = Gain.High };
        yield return Setting(plans, "limit", "No processor speed limit", "Lets the processor reach its full speed", Processor, "bc5038f7-23e0-4960-96da-33abaf5935ec", 100) with { Gain = Gain.High };
        var parking = Setting(plans, "parking", "All processor cores awake", "Stops Windows from putting cores to sleep, which can cause small stutters", Processor, "0cc5b647-c1df-4637-891a-dec35c318583", 100) with { Gain = Gain.Low };
        yield return parking with { Applies = () => parking.Applies() && Hardware.Current is { TwoChipX3D: false, MixedCores: false } };
        yield return Setting(plans, "cooling", "Fans before slowdown", "Speeds up the fans before slowing the processor down when it gets hot", Processor, "94d3a615-a899-4ac5-ae2b-e4d8f634367f", 1) with { Gain = Gain.Low };
        yield return Setting(plans, "lanes", "Graphics card link at full speed", "Stops Windows from saving power on the slot your graphics card uses", new("501a4d13-42af-4429-9fd1-a8218c268e20"), "ee12f906-d277-404b-b6da-e5fa1a576df5", 0) with { Gain = Gain.Low };
        yield return Setting(plans, "usb", "USB always awake", "Stops mice, keyboards and headsets from cutting out when Windows puts them to sleep", new("2a737441-1930-4402-8d77-b2bebba308a3"), "48e6b7a6-50f5-4782-a5d4-53bb8f07e226", 0) with { Gain = Gain.Low, Group = Groups.Input };
        var drives = Setting(plans, "drives", "Drives always awake", "Avoids the short freeze when a sleeping hard drive has to spin up", new("0012ee47-9041-4b5d-9b77-535fba8b1442"), "6738e2c4-e8a5-4a42-b16a-e040e769756e", 0) with { Gain = Gain.Low };
        yield return drives with { Applies = () => drives.Applies() && Hardware.AnyHardDrive };
        var wifi = Setting(plans, "wifi", "Wi-Fi at full power", "Saving power on Wi-Fi can cause ping spikes", new("19cbb8fa-5279-450e-9fac-8a3d5fedd0c1"), "12bbebe6-58d6-4636-95bb-3217ef867c1a", 0) with { Gain = Gain.Medium, Group = Groups.Ping };
        yield return wifi with { Applies = () => wifi.Applies() && PartCheck.OnWifi };
        yield return Setting(plans, "power-minimum", "Processor never slows down", "Keeps full speed even when idle. Uses more power and makes more heat.", Processor, "893dee8e-2bef-41e0-89c6-b55d0929964c", 100) with { Extra = true, Gain = Gain.Low };
        yield return Setting(plans, "power-preference", "Processor favors speed over power", "Tells modern processors to pick speed whenever they choose", Processor, "36687f9e-e3a5-4dbf-b1dc-15eb381c6863", 0) with { Extra = true, Gain = Gain.Medium };
        yield return Setting(plans, "power-speedup", "Speeds up sooner", "The processor raises its speed at lighter load", Processor, "06cadf0e-64ed-448a-8927-ce7bf90eb35d", 10, now => now <= 10) with { Extra = true, Gain = Gain.Low };
        yield return Setting(plans, "power-jump", "Jumps straight to top speed", "Skips the steps in between when a game suddenly needs more", Processor, "465e1f50-b610-473a-ab58-00d1077dc418", 2) with { Extra = true, Gain = Gain.Low };
        yield return Setting(plans, "power-hint", "Full speed for input", "Goes to full speed when Windows sees that something needs a quick answer", Processor, "619b7505-003b-4e82-b7a6-4dd29c300971", 100) with { Extra = true, Gain = Gain.Low };
        yield return Setting(plans, "power-usb3", "USB 3 link always on", "Stops USB 3 ports from saving power", new("2a737441-1930-4402-8d77-b2bebba308a3"), "d4e98f31-5ffe-4ce1-be31-1b38b384c009", 0) with { Extra = true, Gain = Gain.Low, Group = Groups.Input };
        yield return Setting(plans, "power-sata", "Drive link always on", "SATA drives answer at once instead of waking up first", new("0012ee47-9041-4b5d-9b77-535fba8b1442"), "0b2d69d7-a2a1-449c-9680-f91c70521c60", 0) with { Extra = true, Gain = Gain.Low };
        yield return Setting(plans, "power-nvme", "NVMe drive stays awake", "Your NVMe drive no longer drops into power saving after a short pause", new("0012ee47-9041-4b5d-9b77-535fba8b1442"), "d639518a-e56d-4345-8af2-b9f32fb26109", 0) with { Extra = true, Gain = Gain.Low };
        yield return Setting(plans, "power-nvme2", "NVMe drive skips deep sleep", "Turns off the second, deeper power saving step", new("0012ee47-9041-4b5d-9b77-535fba8b1442"), "d3d55efd-c1ff-424e-9dc3-441be7833010", 0) with { Extra = true, Gain = Gain.Low };
        yield return Setting(plans, "power-sleep", "PC never sleeps by itself", "Downloads and long matches are never cut off. Remember to turn your PC off.", new("238c9fa8-0aad-41ed-83f4-97be242c8f20"), "29f6c1db-86da-48c5-9fdb-f2b67b1f44da", 0) with { Extra = true, Gain = Gain.None };
        yield return Setting(plans, "power-hibernate", "PC never hibernates by itself", "Stops Windows from saving everything and switching off after hours of sleep", new("238c9fa8-0aad-41ed-83f4-97be242c8f20"), "9d7815a6-7ee4-497e-8888-515a05f02364", 0) with { Extra = true, Gain = Gain.None };
        yield return Setting(plans, "power-hybrid", "No hybrid sleep", "Going to sleep no longer writes your whole memory to the drive", new("238c9fa8-0aad-41ed-83f4-97be242c8f20"), "94ac6d29-73ce-41a6-809f-6363ba21b47e", 0) with { Extra = true, Gain = Gain.None };
        yield return Setting(plans, "power-wake", "Nothing wakes your PC", "Stops scheduled tasks from turning your PC on at night", new("238c9fa8-0aad-41ed-83f4-97be242c8f20"), "bd3b718a-0680-4d9d-8ab2-e1d2b4ac806d", 0) with { Extra = true, Gain = Gain.None };
        yield return Setting(plans, "power-screen", "Screen never turns off", "Useful for controller games and streams", new("7516b95f-f776-4464-8c53-06167f40cc99"), "3c0bc021-c8a8-4e07-a973-6b14cbcb2b7e", 0) with { Extra = true, Gain = Gain.None };
        yield return Setting(plans, "power-brightness", "No automatic brightness", "The screen no longer gets darker or brighter by itself", new("7516b95f-f776-4464-8c53-06167f40cc99"), "fbd9aa66-9553-4097-ba44-ed6e9d65eab8", 0) with { Extra = true, Gain = Gain.None };
        yield return Setting(plans, "power-slideshow", "No desktop slideshow", "Stops the wallpaper from changing in the background", new("0d7dbae2-4294-402a-ba8e-26777e8488cd"), "309dce9b-bef4-4119-9921-a851fb12f0f4", 1) with { Extra = true, Gain = Gain.None };
        yield return Setting(plans, "power-video", "Best video quality", "Videos no longer lose quality to save power", new("9596fb26-9850-41fd-ac3e-f7c3c00afd4b"), "10778347-1370-4ee0-8bbd-33bdacaade49", 1) with { Extra = true, Gain = Gain.None };
        yield return Setting(plans, "power-sharing", "PC stays awake while sharing media", "A stream to your TV no longer stops when the PC sleeps", new("9596fb26-9850-41fd-ac3e-f7c3c00afd4b"), "03680956-93bc-4294-bba6-4e0f09bb717f", 1) with { Extra = true, Gain = Gain.None };
        yield return Setting(plans, "power-check", "Speeds up at the first sign of work", "The processor doesn't wait for a second check before it goes faster", Processor, "984cf492-3bed-4488-a8f9-4286c97bf5aa", 1) with { Extra = true, Gain = Gain.Low };
        yield return Setting(plans, "power-stay", "Stays fast a little longer", "The processor waits before slowing down again, which helps in games with quick changes", Processor, "d8edeb9b-95cf-4f95-a73c-b061973693c8", 5, now => now >= 5) with { Extra = true, Gain = Gain.Low };
        yield return Setting(plans, "power-easy", "Only slows down when nearly idle", "The processor keeps its speed until there is almost nothing to do", Processor, "12a0ab44-fe28-4fa9-b3bd-4b64f44960a6", 5, now => now <= 5) with { Extra = true, Gain = Gain.Low };
        yield return Setting(plans, "power-boostfully", "Turbo without holding back", "Lets the processor use all of its turbo speed on this power plan", Processor, "45bcc044-d885-43e2-8605-ee0ec6e96b59", 100) with { Extra = true, Gain = Gain.Medium };
        yield return Setting(plans, "power-steps", "No old throttling steps", "Turns off an old way of slowing the processor down. Its own heat protection stays on.", Processor, "3b04d4fd-1cc7-4f23-ab1c-d1337819c4bb", 0) with { Extra = true, Gain = Gain.Low };
        yield return Setting(plans, "power-hintspeed", "Input always gets speed over power", "When something needs a quick answer, the processor favors speed", Processor, "4b70f900-cdd9-4e66-aa26-ae8417f98173", 0) with { Extra = true, Gain = Gain.Low };
        yield return Setting(plans, "power-hintcores", "All cores ready for input", "Wakes every core when something needs a quick answer", Processor, "616cdaa5-695e-4545-97ad-97dc2d1bdd88", 100) with { Extra = true, Gain = Gain.Low };
        yield return Setting(plans, "power-allcores", "No limit on the number of cores", "Makes sure this power plan may use every core", Processor, "ea062031-0e34-4ff1-9b6d-eb1059334028", 100) with { Extra = true, Gain = Gain.High };
        yield return Setting(plans, "power-megahertz", "No limit in megahertz", "Makes sure no tool left a top speed in this power plan", Processor, "75b0ae3f-bce0-45a7-8c89-c9611c25e100", 0) with { Extra = true, Gain = Gain.High };
        yield return Setting(plans, "power-ahci", "SATA drives skip light sleep", "Turns off the second way SATA drives save power", Disk, "dab60367-53fe-4fbc-825e-521d069d2456", 0) with { Extra = true, Gain = Gain.Low };
        yield return Setting(plans, "power-nvme-first", "NVMe drive answers at once", "Your NVMe drive doesn't pick slower power steps", Disk, "fc95af4d-40e7-4b6d-835a-56d131dbc80e", 0) with { Extra = true, Gain = Gain.Low };
        yield return Setting(plans, "power-nvme-second", "NVMe drive skips slow steps", "The same for the deeper power steps", Disk, "dbc9e238-6de9-49e3-92cd-8c2b4946b472", 0) with { Extra = true, Gain = Gain.Low };
        yield return Setting(plans, "power-device", "Devices stay ready", "Windows favors speed over saving power for parts that are idle", General, "4faab71a-92e5-4726-b531-224559672d19", 0) with { Extra = true, Gain = Gain.Low };
        yield return Setting(plans, "power-batching", "Drive work isn't held back", "Windows doesn't collect small drive jobs to save power", Idle, "c36f0eb4-2988-4a70-8eee-0884fc2c2433", 0) with { Extra = true, Gain = Gain.Low };
        yield return Setting(plans, "power-deepsleep", "No deep sleep while you're here", "Keeps your PC out of its deepest resting state. Uses a little more power.", Idle, "d502f7ee-1dc7-4efd-a55d-f04b6f5c0545", 0) with { Extra = true, Gain = Gain.Low };
        yield return Setting(plans, "power-script", "Fast timers in web apps", "Apps built like websites keep their timers precise", new("02f815b5-a5cf-4c84-bf20-649d1f75d3d8"), "4c793e7d-a264-42e1-87d3-7a0d2f523ccd", 1) with { Extra = true, Gain = Gain.Low };
        yield return Setting(plans, "power-dim", "Screen never dims", "The screen keeps its brightness until it turns off", Display, "17aaa29b-8b43-4b94-aafe-35f64daaf1ee", 0) with { Extra = true };
        yield return Setting(plans, "power-lockscreen", "Lock screen stays on for ten minutes", "Windows normally turns the screen off after one minute", Display, "8ec4b3a5-6868-48c2-be75-4f3044be88a7", 600, now => now is 0 or >= 600) with { Extra = true };
        yield return Setting(plans, "power-adaptive", "Screen time doesn't change by itself", "Windows stops learning when to turn your screen off", Display, "90959d22-d6a1-49b9-af93-bce885ad335b", 0) with { Extra = true };
        yield return Setting(plans, "power-hdr", "HDR for looks", "HDR picks quality over saving power", Display, "684c3e69-a4f7-4014-8754-d45179a56167", 1) with { Extra = true };
        yield return Setting(plans, "power-playback", "Smooth video playback", "Videos play at full quality on this power plan", new("9596fb26-9850-41fd-ac3e-f7c3c00afd4b"), "34c7b99f-9a6d-4b3c-8dc7-b6693b78cef4", 0) with { Extra = true };
        yield return Setting(plans, "power-unattended", "No quick sleep after waking up", "If something wakes your PC, it no longer falls asleep again after two minutes", new("238c9fa8-0aad-41ed-83f4-97be242c8f20"), "7bc4a2f9-d8fc-4469-b07b-33eb785aaca0", 0) with { Extra = true };
        yield return Setting(plans, "power-sleepkey", "Sleep key does nothing", "Pressing it by accident no longer ends your match", Buttons, "96996bc0-ad50-47ec-923b-6f41874dd9eb", 0) with { Extra = true, Gain = Gain.Low };
        yield return Setting(plans, "power-button", "Power button shuts down", "Instead of putting your PC to sleep", Buttons, "7648efa3-dd9c-4e3e-b566-50f929386280", 3) with { Extra = true };
        yield return Setting(plans, "power-lid", "Closing the lid does nothing", "For laptops on a big screen. Only while plugged in.", Buttons, "5ca83367-6e45-459f-a27b-476b1d01c936", 0) with { Extra = true, Applies = () => Hardware.HasBattery };
    }

    public static uint? Read(Guid plan, Guid group, Guid setting) =>
        PowerReadACValueIndex(IntPtr.Zero, ref plan, ref group, ref setting, out var value) == 0 ? value : null;

    private static Fix Setting(Func<IReadOnlyList<Guid>> plans, string key, string title, string detail, Guid group, string id, uint wanted, Func<uint, bool>? good = null)
    {
        var setting = new Guid(id);
        good ??= now => now == wanted;
        IEnumerable<(Guid Plan, uint Value)> Values() => plans().Select(plan => (plan, Read(plan, group, setting))).Where(entry => entry.Item2 is not null).Select(entry => (entry.plan, entry.Item2!.Value));
        return new Fix(key, title, detail,
            () => Values().All(entry => good(entry.Value)),
            () => string.Join(';', Values().Where(entry => !good(entry.Value)).Select(entry => $"{entry.Plan}={entry.Value}")),
            () => Task.FromResult(Values().Where(entry => !good(entry.Value)).ToList().All(entry => Write(entry.Plan, group, setting, wanted)) ? null : "Windows didn't allow the change."),
            old =>
            {
                var worked = true;
                foreach (var entry in old.Split(';', StringSplitOptions.RemoveEmptyEntries))
                {
                    var parts = entry.Split('=');
                    if (Guid.TryParse(parts[0], out var plan) && uint.TryParse(parts[1], out var before) && Read(plan, group, setting) == wanted)
                        worked &= Write(plan, group, setting, before);
                }
                return Task.FromResult(worked ? null : "Windows didn't allow the change.");
            })
        {
            Applies = () => Values().Any(),
            Group = Groups.Power
        };
    }

    private static bool Write(Guid plan, Guid group, Guid setting, uint value)
    {
        if (PowerWriteACValueIndex(IntPtr.Zero, ref plan, ref group, ref setting, value) != 0)
            return false;
        if (PowerPlan.Active == plan)
            _ = PowerSetActiveScheme(IntPtr.Zero, ref plan);
        return true;
    }

    [DllImport("powrprof.dll")]
    private static extern uint PowerReadACValueIndex(IntPtr root, ref Guid plan, ref Guid group, ref Guid setting, out uint value);

    [DllImport("powrprof.dll")]
    private static extern uint PowerWriteACValueIndex(IntPtr root, ref Guid plan, ref Guid group, ref Guid setting, uint value);

    [DllImport("powrprof.dll")]
    private static extern uint PowerSetActiveScheme(IntPtr root, ref Guid plan);
}
