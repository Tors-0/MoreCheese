using Vintagestory.API.Common;
using HarmonyLib;

namespace MoreCheese;

#nullable disable

public class MoreCheeseModSystem : ModSystem
{
    public static ModConfig.MoreCheeseConfig config;

        public override void Start(ICoreAPI api)
        {
            new Harmony("morecheese").PatchAll();
            
            LoadConfig(api);
        }

        private void LoadConfig(ICoreAPI api) 
        {
            try {
                config = api.LoadModConfig<ModConfig.MoreCheeseConfig>("MoreCheeseConfig.json");
                if (config == null) {
                    config = new ModConfig.MoreCheeseConfig();
                }

                api.StoreModConfig<ModConfig.MoreCheeseConfig>(config, "MoreCheeseConfig.json");
            } catch (System.Exception e) {
                Mod.Logger.Error("Could not load config! Loading default settings instead.");
                Mod.Logger.Error(e);
                config = new ModConfig.MoreCheeseConfig();
            }
        }
}
