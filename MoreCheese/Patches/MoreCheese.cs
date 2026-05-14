using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.GameContent;
using Vintagestory.API.Client;
using Vintagestory.API.Config;

#nullable disable

namespace MoreCheese.Patches
{
    [HarmonyPatchCategory("morecheese")]
    internal static class MoreCheesePatches
    {   
        // Prefix patch runs before the execution of patched method of the class.
        // Returning true calls the original method after patch execution, returning false - doesn't.

        // This patch basically mirrors the original method
        //  - https://github.com/anegostudios/vssurvivalmod/blob/master/Block/BlockLinen.cs#L21-L75
        // just replacing hardcoded cottage cheese volume check with loaded value from config.
        [HarmonyPrefix()]
        [HarmonyPatch(typeof(BlockLinen), "OnHeldInteractStart")]
        public static bool RunWithDifferentCurdLitreValue(BlockLinen __instance, ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, ref EnumHandHandling handHandling)
        {
            ICoreAPI api = Traverse.Create(__instance).Field<ICoreAPI>("api").Value;
            int curdLitresPerCheeseWheel = MoreCheeseModSystem.config.CurdLitresPerCheeseWheel;

            if (blockSel != null)
            {
                BlockEntityBarrel beba = api.World.BlockAccessor.GetBlockEntity(blockSel.Position) as BlockEntityBarrel;
                
                var liqslot = beba?.Inventory[1];

                if (beba != null && !liqslot.Empty)
                {
                    if (liqslot.Itemstack.Item?.Code?.Path == "cottagecheeseportion")
                    {
                        var props = BlockLiquidContainerBase.GetContainableProps(liqslot.Itemstack);
                        float itemsPerLitre = props?.ItemsPerLitre ?? 1;
                        float curLitres = liqslot.Itemstack.StackSize / itemsPerLitre;

                        if (curLitres < curdLitresPerCheeseWheel)
                        {
                            (api as ICoreClientAPI)?.TriggerIngameError(__instance, "notenough", Lang.Get("Need at least {0} litres to create a roll of cheese", curdLitresPerCheeseWheel));
                            handHandling = EnumHandHandling.PreventDefault;
                            return false;
                        }

                        if (api.World.Side == EnumAppSide.Server)
                        {
                            ItemStack ccStack = beba.Inventory[1].TakeOut((int)(curdLitresPerCheeseWheel * itemsPerLitre));
                            
                            BlockCheeseCurdsBundle block = api.World.GetBlock(new AssetLocation("game:curdbundle")) as BlockCheeseCurdsBundle;
                            ItemStack bundleStack = new ItemStack(block);
                            block.SetContents(bundleStack, ccStack);

                            slot.TakeOut(1);
                            slot.MarkDirty();
                            
                            beba.MarkDirty(true);

                            if (!byEntity.TryGiveItemStack(bundleStack))
                            {
                                api.World.SpawnItemEntity(bundleStack, byEntity.Pos.XYZ.AddCopy(0, 0.5, 0));
                            }
                            api.World.Logger.Audit("{0} Took 1x{1} from Barrel at {2}.", 
                                byEntity.GetName(), 
                                bundleStack.Collectible.Code, 
                                blockSel.Position
                            );
                        }

                        handHandling = EnumHandHandling.PreventDefault;
                        return false;
                    }
                }
            }

            return true; // any non-barrel-with-cottage-cheese interactions will call the original method
                         // which will fail the exact same validation and call base method
        }
    }
}