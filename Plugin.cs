using System;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes;

[BepInPlugin(Id, "MGGXSteamPatches", "2.2.1")]
public sealed class Plugin : BasePlugin
{
    const string Id = "local.mgg.steampatches";
    readonly Harmony harmony = new Harmony(Id);
    const BindingFlags Methods = BindingFlags.Instance | BindingFlags.Static |
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    // BepInEx generates these wrappers at first launch.
    static MethodInfo Target(string assembly, string name, string method, int count)
    {
        var a = Assembly.Load(assembly);
        var type = a.GetType(name) ?? a.GetType("Il2Cpp" + name, true);
        if (!typeof(Il2CppObjectBase).IsAssignableFrom(type))
            throw new InvalidOperationException(name);
        MethodInfo match = null;
        foreach (var m in type.GetMethods(Methods))
            if (m.Name == method && m.GetParameters().Length == count)
            {
                if (match != null) throw new AmbiguousMatchException(method);
                match = m;
            }
        return match ?? throw new MissingMethodException(name, method);
    }

    [ThreadStatic] static int depth;
    static void Enter() => depth++;
    static void Leave() => depth--;

    // Keep the real platform outside the three synchronous game calls.
    static class Platform<T> where T : struct, Enum
    {
        static readonly T Steam = Enum.Parse<T>("Steamworks");
        static readonly T Alternate = Enum.Parse<T>("Dmm");
        public static void After(ref T __result)
        {
            if (depth > 0 && __result.Equals(Steam)) __result = Alternate;
        }
    }

    static Action<object,string> setKeyword;
    static void RegularDraw(object __0)
    {
        // ExecutePass checks renderer.name.Contains(data.Keyword).
        // A nonmatching keyword keeps the regular DrawRenderer branch active.
        if (__0 != null) setKeyword(__0, "__MGGXSteamPatches_NoMatch_5f75cc__");
    }

    static HarmonyMethod Hook(string name) => new HarmonyMethod(typeof(Plugin).GetMethod(name, Methods));

    static Func<bool> isValid;

    // Let Steamworks handle the first initialization and all genuine failures.
    static bool ShouldInitialize() => !isValid();

    bool Enabled(string key, string description)
    {
        var enabled = Config.Bind("Features", key, true, description + " Restart the game after changing this.").Value;
        if (!enabled) Log.LogInfo(key + " disabled");
        return enabled;
    }

    void MigrateConfig()
    {
        var oldPath = Path.Combine(Paths.ConfigPath, "local.mgg.camera.cfg");
        if (!File.Exists(oldPath)) return;

        try
        {
            if (!File.Exists(Config.ConfigFilePath))
                File.Move(oldPath, Config.ConfigFilePath);

            // BasePlugin opens the config before Load, so read the migrated values before binding.
            Config.Reload();
            File.Delete(oldPath);
            Log.LogInfo("Legacy config migration complete");
        }
        catch (Exception ex)
        {
            Log.LogError("Could not migrate the legacy config: " + ex);
        }
    }

    public override void Load()
    {
        MigrateConfig();
        if (Enabled("SteamworksRefresh", "Fixes a Steam error that can prevent the game from reloading when you refresh."))
            InstallSteamworks();
        bool cockpit = Enabled("Cockpit", "Unlocks the cockpit camera in battles and the cockpit view in the character illustration viewer.");
        bool assets = Enabled("UncensoredAssets", "Loads the uncensored artwork instead of the Steam variants.");
        try
        {
            var path = Path.Combine(Paths.GameDataPath, "StreamingAssets", "ffs.neko");
            Log.LogInfo(AssetFile.Sync(path, assets));
        }
        catch (Exception ex)
        {
            Log.LogError(ex);
            assets = false;
        }
        if (cockpit || assets) InstallPlatformHooks(cockpit, assets);
        if (Enabled("Mosaic", "Removes the pixelated mosaic effect from character artwork."))
            InstallMosaic();
    }

    void InstallSteamworks()
    {
        try
        {
            const string assembly = "Facepunch.Steamworks.Win64";
            const string client = "Steamworks.SteamClient";
            var init = Target(assembly, client, "Init", 2);
            var valid = Target(assembly, client, "get_IsValid", 0);
            var args = init.GetParameters();
            if (!init.IsStatic || init.ReturnType != typeof(void) ||
                args[0].ParameterType != typeof(uint) || args[1].ParameterType != typeof(bool))
                throw new InvalidOperationException("Unexpected SteamClient.Init signature");
            isValid = valid.CreateDelegate<Func<bool>>();
            harmony.Patch(init, prefix: Hook(nameof(ShouldInitialize)));
            Log.LogInfo("Steamworks refresh hook installed");
        }
        catch (Exception ex) { Log.LogError(ex); }
    }

    void InstallPlatformHooks(bool cockpit, bool assets)
    {
        try
        {
            var getter = Target("Configuration","Assets.Configuration.ApplicationConfiguration","get_GamePlatform",0);
            var t = getter.ReturnType;
            if (!t.IsEnum || !Enum.IsDefined(t,"Steamworks") || !Enum.IsDefined(t,"Dmm"))
                throw new InvalidOperationException("Unexpected platform enum");
            var after = typeof(Platform<>).MakeGenericType(t).GetMethod("After");
            harmony.Patch(getter, postfix:new HarmonyMethod(after));
        }
        catch (Exception ex) { Log.LogError(ex); return; }

        if (cockpit)
        {
            PatchScope("Battle", "Assets.Battle.BattleController", "UpdateDataModel", 1);
            PatchScope("GameUi", "Assets.GameUi.CharacterDetail.CharacterIllustViewer.CharacterIllustViewerController", "Refresh", 1);
        }
        if (assets)
            PatchScope("GameUi", "Assets.GameUi.Services.EnvironmentService", "CreateAssetEnvironmentSettings", 2);
    }

    void PatchScope(string assembly, string type, string method, int count)
    {
        try
        {
            harmony.Patch(Target(assembly, type, method, count),
                prefix: Hook(nameof(Enter)), finalizer: Hook(nameof(Leave)));
            Log.LogInfo(method + " hook installed");
        }
        catch (Exception ex) { Log.LogError(ex); }
    }

    void InstallMosaic()
    {
        try
        {
            var execute = Target("Assembly-CSharp","Assets.CustomRendererFeatures.MosaicRenderPass","ExecutePass",2);
            var data = execute.GetParameters()[0].ParameterType;
            var setter = data.GetMethod("set_Keyword", Methods, null, new[]{typeof(string)}, null)
                ?? throw new MissingMethodException(data.FullName,"set_Keyword");
            setKeyword = (obj,value) => setter.Invoke(obj,new object[]{value});
            harmony.Patch(execute, prefix:Hook(nameof(RegularDraw)));
            Log.LogInfo("Mosaic regular draw hook installed");
        }
        catch (Exception ex) { Log.LogError(ex); }
    }
}
