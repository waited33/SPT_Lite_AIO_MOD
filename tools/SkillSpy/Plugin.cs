using System;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using EFT;
using EFT.Communications;
using EFT.Hideout;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes;

namespace SkillSpy;

[BepInPlugin("local.skillspy", "SkillSpy", "1.1.0")]
public class SkillSpyPlugin : BasePlugin
{
    public static readonly string LogPath = @"E:\SPT-AK\Client.1.3.5.1.489821\SkillSpy.log";

    public static void W(string s)
    {
        try { File.AppendAllText(LogPath, DateTime.Now.ToString("HH:mm:ss.fff") + " " + s + "\n"); } catch { }
    }

    public static long P(Il2CppObjectBase o)
    {
        try { return o == null ? 0 : o.Pointer.ToInt64() & 0xFFFFFFFFL; } catch { return -1; }
    }

    public static long P(object o)
    {
        try
        {
            if (o == null) return 0;
            if (o is Il2CppObjectBase b) return b.Pointer.ToInt64() & 0xFFFFFFFFL;
            return -2;
        }
        catch { return -3; }
    }

    public static string Stack(int skip, int take)
    {
        try
        {
            var lines = Environment.StackTrace.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).Skip(skip).Take(take);
            return string.Join(" | ", lines);
        }
        catch (Exception e) { return "stack err " + e.Message; }
    }

    public override void Load()
    {
        try { if (File.Exists(LogPath)) File.Delete(LogPath); } catch { }
        W("=== SkillSpy 1.1 loaded ===");
        var h = new Harmony("local.skillspy");
        var patches = new[]
        {
            typeof(NotifPatch), typeof(UpdateFromAnotherPatch), typeof(SetCurrentPatch),
            typeof(UpdateFromInfoPatch), typeof(UpdateFromServerPatch), typeof(ApplySkillsChangesPatch),
            typeof(ApplyChangesPatch), typeof(OnTriggerPatch), typeof(StartClientModePatch),
            typeof(TerminatePatch), typeof(LevelChangedPatch),
            typeof(CtorDescPatch), typeof(CtorDefaultPatch), typeof(SubAddPatch), typeof(SubRemovePatch),
            typeof(LocalPlayerCreatePatch),
            typeof(MainMenuHandlerPatch), typeof(HideoutHandlerPatch),
            typeof(LocalPlayerHandlerPatch), typeof(ClientPlayerHandlerPatch),
        };
        foreach (var t in patches)
        {
            try { h.CreateClassProcessor(t).Patch(); W("patched " + t.Name); }
            catch (Exception e) { W("PATCH FAIL " + t.Name + ": " + e.Message); }
        }
    }
}

[HarmonyPatch(typeof(SkillManager), MethodType.Constructor, new Type[] { typeof(SkillsDescriptor) })]
public static class CtorDescPatch
{
    public static void Postfix(SkillManager __instance, SkillsDescriptor descriptor)
    {
        try
        {
            var common = descriptor?.Common;
            string mag = "";
            if (common != null)
                for (int i = 0; i < common.Length; i++)
                {
                    var c = common[i];
                    if (c != null && c.Id == ESkillId.MagDrills) mag = $" MagDrills.progress={c.Progress:F3}";
                }
            SkillSpyPlugin.W($"CTOR(desc) mgr={SkillSpyPlugin.P(__instance)} common.len={(common == null ? -1 : common.Length)}{mag} magNow={__instance?.MagDrills?.Current:F3}");
            SkillSpyPlugin.W("  stack: " + SkillSpyPlugin.Stack(2, 8));
        }
        catch (Exception e) { SkillSpyPlugin.W("CTOR(desc) err " + e); }
    }
}

[HarmonyPatch(typeof(SkillManager), MethodType.Constructor, new Type[0])]
public static class CtorDefaultPatch
{
    public static void Postfix(SkillManager __instance)
    {
        try
        {
            SkillSpyPlugin.W($"CTOR() mgr={SkillSpyPlugin.P(__instance)} magNow={__instance?.MagDrills?.Current:F3}");
            SkillSpyPlugin.W("  stack: " + SkillSpyPlugin.Stack(2, 8));
        }
        catch (Exception e) { SkillSpyPlugin.W("CTOR() err " + e); }
    }
}

public static class SubLog
{
    public static void Log(string tag, SkillManager mgr, object value)
    {
        string target = "?";
        try
        {
            if (value != null)
            {
                var t = value.GetType();
                target = t.FullName;
                try { var tgt = t.GetProperty("Target")?.GetValue(value); target += " target=" + (tgt?.GetType().FullName ?? "null"); } catch { }
                try { var m = t.GetProperty("Method")?.GetValue(value); target += " method=" + (m?.ToString() ?? "null"); } catch { }
            }
        }
        catch { }
        SkillSpyPlugin.W($"{tag} mgr={SkillSpyPlugin.P(mgr)} value={target}");
        SkillSpyPlugin.W("  stack: " + SkillSpyPlugin.Stack(2, 8));
    }
}

[HarmonyPatch(typeof(SkillManager), nameof(SkillManager.add_OnSkillLevelChanged))]
public static class SubAddPatch
{
    public static void Prefix(SkillManager __instance, object[] __args) => SubLog.Log("SUB-ADD", __instance, __args != null && __args.Length > 0 ? __args[0] : null);
}

[HarmonyPatch(typeof(SkillManager), nameof(SkillManager.remove_OnSkillLevelChanged))]
public static class SubRemovePatch
{
    public static void Prefix(SkillManager __instance, object[] __args) => SubLog.Log("SUB-REM", __instance, __args != null && __args.Length > 0 ? __args[0] : null);
}

[HarmonyPatch(typeof(LocalPlayer), nameof(LocalPlayer.Create))]
public static class LocalPlayerCreatePatch
{
    public static void Prefix(object[] __args)
    {
        try
        {
            int n = __args == null ? -1 : __args.Length;
            string info = "";
            for (int i = 0; i < n; i++)
            {
                if (__args[i] is Profile prof)
                {
                    string mag = "?";
                    try { mag = prof.Skills.MagDrills.Current.ToString("F3"); } catch { }
                    info += $" arg[{i}]=Profile ptr={SkillSpyPlugin.P(prof)} skillsMgr={SkillSpyPlugin.P(prof.Skills)} MagDrills={mag}";
                }
                else if (__args[i] is SkillManager sm)
                {
                    info += $" arg[{i}]=SkillManager mgr={SkillSpyPlugin.P(sm)}";
                }
            }
            SkillSpyPlugin.W($"LOCALPLAYER.CREATE nargs={n}{info}");
        }
        catch (Exception e) { SkillSpyPlugin.W("LOCALPLAYER.CREATE err " + e); }
    }
}

public static class HandlerLog
{
    public static void Log(string tag, object self, BaseSkill skill)
    {
        try
        {
            long mgr = 0;
            try { if (skill is Skill sk && sk.SkillManager != null) mgr = SkillSpyPlugin.P(sk.SkillManager); } catch { }
            string selfType = "?";
            try { if (self != null && self is Il2CppObjectBase b) selfType = Il2CppInterop.Runtime.IL2CPP.Il2CppObjectBaseToPtr(b).ToString("X"); } catch { }
            SkillSpyPlugin.W($"{tag} self={selfType} skill.id={(skill == null ? "null" : skill.Id.ToString())} cur={(skill == null ? -1f : skill.Current):F3} lvl={(skill == null ? -1 : skill.Level)} mgr={mgr}");
        }
        catch (Exception e) { SkillSpyPlugin.W(tag + " err " + e); }
    }
}

[HarmonyPatch(typeof(MainMenuShowOperation), nameof(MainMenuShowOperation.SkillLevelUpHandler))]
public static class MainMenuHandlerPatch
{
    public static void Prefix(MainMenuShowOperation __instance, BaseSkill skill) => HandlerLog.Log("HANDLER MainMenu", __instance, skill);
}

[HarmonyPatch(typeof(HideoutSkillManager), nameof(HideoutSkillManager.OnSkillLevelChangedHandler))]
public static class HideoutHandlerPatch
{
    public static void Prefix(HideoutSkillManager __instance, BaseSkill baseSkill) => HandlerLog.Log("HANDLER Hideout", __instance, baseSkill);
}

[HarmonyPatch(typeof(Player), nameof(Player.OnSkillLevelChanged))]
public static class PlayerHandlerPatch
{
    public static void Prefix(Player __instance, BaseSkill skill) => HandlerLog.Log("HANDLER Player", __instance, skill);
}

[HarmonyPatch(typeof(LocalPlayer), nameof(LocalPlayer.OnSkillLevelChanged))]
public static class LocalPlayerHandlerPatch
{
    public static void Prefix(LocalPlayer __instance, BaseSkill skill) => HandlerLog.Log("HANDLER LocalPlayer", __instance, skill);
}

[HarmonyPatch(typeof(ClientPlayer), nameof(ClientPlayer.OnSkillLevelChanged))]
public static class ClientPlayerHandlerPatch
{
    public static void Prefix(ClientPlayer __instance, BaseSkill skill) => HandlerLog.Log("HANDLER ClientPlayer", __instance, skill);
}

[HarmonyPatch(typeof(SkillLevelUpNotification), MethodType.Constructor, new Type[] { typeof(BaseSkill) })]
public static class NotifPatch
{
    public static void Prefix(BaseSkill skill)
    {
        try
        {
            SkillManager mgr = null;
            try { if (skill is Skill sk) mgr = sk.SkillManager; } catch { }
            bool hasPerks = false;
            try { hasPerks = mgr != null && mgr.Perks != null; } catch { }
            SkillSpyPlugin.W($"NOTIF ctor id={skill.Id} cur={skill.Current:F3} level={skill.Level} mgr={SkillSpyPlugin.P(mgr)} perks={hasPerks}");
        }
        catch (Exception e) { SkillSpyPlugin.W("NOTIF err " + e); }
    }

    public static void Postfix(SkillLevelUpNotification __instance)
    {
        try { SkillSpyPlugin.W("NOTIF desc=" + (__instance.Description ?? "null")); } catch { }
    }
}

[HarmonyPatch(typeof(BaseSkill), nameof(BaseSkill.UpdateFromAnother))]
public static class UpdateFromAnotherPatch
{
    public static void Prefix(BaseSkill __instance, BaseSkill baseSkill)
    {
        try
        {
            if (baseSkill == null) { SkillSpyPlugin.W($"UFA id={__instance.Id} other=null"); return; }
            int ol = (int)(__instance.Current / 100f);
            int nl = (int)(baseSkill.Current / 100f);
            if (__instance.Id == ESkillId.MagDrills || ol != nl)
                SkillSpyPlugin.W($"UFA this.id={__instance.Id} this.cur={__instance.Current:F3} other.id={baseSkill.Id} other.cur={baseSkill.Current:F3} lvl {ol}->{nl}");
        }
        catch (Exception e) { SkillSpyPlugin.W("UFA err " + e); }
    }
}

[HarmonyPatch(typeof(BaseSkill), nameof(BaseSkill.SetCurrent))]
public static class SetCurrentPatch
{
    public static void Prefix(BaseSkill __instance, float value, bool silent)
    {
        try
        {
            int ol = (int)(__instance.Current / 100f);
            int nl = (int)(value / 100f);
            if (ol != nl || __instance.Id == ESkillId.MagDrills)
            {
                long mgr = 0;
                try { if (__instance is Skill sk && sk.SkillManager != null) mgr = SkillSpyPlugin.P(sk.SkillManager); } catch { }
                SkillSpyPlugin.W($"SETCUR id={__instance.Id} mgr={mgr} cur={__instance.Current:F3} -> {value:F3} silent={silent} lvl {ol}->{nl}");
            }
        }
        catch (Exception e) { SkillSpyPlugin.W("SETCUR err " + e); }
    }
}

[HarmonyPatch(typeof(Skill), nameof(Skill.UpdateFromInfo))]
public static class UpdateFromInfoPatch
{
    public static void Prefix(Skill __instance, SkillsDescriptor.SkillInfoDescriptor skillInfo)
    {
        try
        {
            if (skillInfo == null) { SkillSpyPlugin.W($"UFI id={__instance.Id} info=null"); return; }
            if (skillInfo.Id == ESkillId.MagDrills)
                SkillSpyPlugin.W($"UFI mgr={SkillSpyPlugin.P(__instance.SkillManager)} info.id={skillInfo.Id} info.progress={skillInfo.Progress:F3} pes={skillInfo.PointsEarnedDuringSession:F3} la={skillInfo.LastAccess}");
        }
        catch (Exception e) { SkillSpyPlugin.W("UFI err " + e); }
    }
}

[HarmonyPatch(typeof(Skill), nameof(Skill.UpdateFromServer))]
public static class UpdateFromServerPatch
{
    public static void Prefix(Skill __instance, ChangeSkillExperiencePacket skillPacket, bool silent)
    {
        try
        {
            if (skillPacket == null) { SkillSpyPlugin.W($"UFS id={__instance.Id} packet=null"); return; }
            SkillSpyPlugin.W($"UFS id={__instance.Id} mgr={SkillSpyPlugin.P(__instance.SkillManager)} cur={__instance.Current:F3} pkt.skillId={skillPacket.SkillId} value={skillPacket.Value:F3} eff={skillPacket.Effectiveness:F3} pe={skillPacket.PointsEarned:F3} silent={silent}");
        }
        catch (Exception e) { SkillSpyPlugin.W("UFS err " + e); }
    }
}

[HarmonyPatch(typeof(ProfileUpdatesHandler), "ApplySkillsChanges")]
public static class ApplySkillsChangesPatch
{
    public static void Prefix(ProfileUpdatesHandler __instance, SkillsDescriptor newSkills)
    {
        try
        {
            if (newSkills == null) { SkillSpyPlugin.W("ASC newSkills=null"); return; }
            var common = newSkills.Common;
            int n = common == null ? -1 : common.Length;
            string mag = "";
            if (common != null)
                for (int i = 0; i < common.Length; i++)
                {
                    var c = common[i];
                    if (c != null && c.Id == ESkillId.MagDrills) mag = $"MagDrills progress={c.Progress:F3} pes={c.PointsEarnedDuringSession:F3}";
                }
            SkillSpyPlugin.W($"ASC common.len={n} {mag}");
        }
        catch (Exception e) { SkillSpyPlugin.W("ASC err " + e); }
    }
}

[HarmonyPatch(typeof(SkillManager), nameof(SkillManager.ApplyChanges))]
public static class ApplyChangesPatch
{
    public static void Prefix(SkillManager __instance, SkillManager skillManager)
    {
        try
        {
            SkillSpyPlugin.W($"APPLYCHANGES old.mgr={SkillSpyPlugin.P(__instance)} old.mag={__instance?.MagDrills?.Current:F3} new.mgr={SkillSpyPlugin.P(skillManager)} new.mag={skillManager?.MagDrills?.Current:F3}");
        }
        catch (Exception e) { SkillSpyPlugin.W("APPLYCHANGES err " + e); }
    }
}

[HarmonyPatch(typeof(Skill), nameof(Skill.OnTrigger))]
public static class OnTriggerPatch
{
    public static void Prefix(Skill __instance, EFT.SkillManager.SkillAction skillAction, float val, out float __state)
    {
        __state = __instance.Current;
        try
        {
            if (__instance.Id == ESkillId.MagDrills)
                SkillSpyPlugin.W($"TRIGGER id={__instance.Id} mgr={SkillSpyPlugin.P(__instance.SkillManager)} val={val:F4} before={__instance.Current:F3} eff={__instance.Effectiveness:F3} pe={__instance.PointsEarned:F3}");
        }
        catch (Exception e) { SkillSpyPlugin.W("TRIGGER err " + e); }
    }

    public static void Postfix(Skill __instance, float val, float __state)
    {
        try
        {
            if ((int)(__state / 100f) != (int)(__instance.Current / 100f))
                SkillSpyPlugin.W($"TRIGGER-post id={__instance.Id} mgr={SkillSpyPlugin.P(__instance.SkillManager)} val={val:F4} {__state:F3} -> {__instance.Current:F3} lvl={__instance.Level}");
        }
        catch (Exception e) { SkillSpyPlugin.W("TRIGGER-post err " + e); }
    }
}

[HarmonyPatch(typeof(SkillManager), nameof(SkillManager.StartClientMode))]
public static class StartClientModePatch
{
    public static void Prefix(SkillManager __instance) =>
        SkillSpyPlugin.W($"STARTCLIENTMODE mgr={SkillSpyPlugin.P(__instance)} mag={__instance?.MagDrills?.Current:F3}");
}

[HarmonyPatch(typeof(SkillManager), nameof(SkillManager.Terminate))]
public static class TerminatePatch
{
    public static void Prefix(SkillManager __instance) =>
        SkillSpyPlugin.W($"TERMINATE mgr={SkillSpyPlugin.P(__instance)} mag={__instance?.MagDrills?.Current:F3}");
}

[HarmonyPatch(typeof(BaseSkill), nameof(BaseSkill.LevelChanged))]
public static class LevelChangedPatch
{
    public static void Prefix(BaseSkill __instance)
    {
        try
        {
            long mgr = 0;
            try { if (__instance is Skill sk && sk.SkillManager != null) mgr = SkillSpyPlugin.P(sk.SkillManager); } catch { }
            SkillSpyPlugin.W($"LEVELCHANGED id={__instance.Id} mgr={mgr} cur={__instance.Current:F3} level={__instance.Level}");
        }
        catch (Exception e) { SkillSpyPlugin.W("LC err " + e); }
    }
}
