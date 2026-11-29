using Vintagestory.API.Common;
using HarmonyLib;

namespace MoreCheese;

#nullable disable

public class MoreCheeseModSystem : ModSystem
{
    public static ModConfig.MoreCheeseConfig config;

    public override void Start(ICoreAPI api)
    {
        var harmony = new Harmony("morecheez");
        // check if ACA is loaded
        if (api.ModLoader.IsModEnabled("aculinaryartillery"))
        {
            // load all patches
            harmony.PatchCategory("morecheez-aca-compat");
        }
        else
        {
            harmony.PatchCategory("morecheez");
        }
            
        LoadConfig(api);
    }

    private void LoadConfig(ICoreAPI api) 
    {
        try {
            config = api.LoadModConfig<ModConfig.MoreCheeseConfig>("morecheez.json");
            if (config == null) {
                config = new ModConfig.MoreCheeseConfig();
            }

            api.StoreModConfig<ModConfig.MoreCheeseConfig>(config, "morecheez.json");
        } catch (System.Exception e) {
            Mod.Logger.Error("Could not load config! Loading default settings instead.");
            Mod.Logger.Error(e);
            config = new ModConfig.MoreCheeseConfig();
        }
    }

    public override void Dispose()
    {
            
    }
}