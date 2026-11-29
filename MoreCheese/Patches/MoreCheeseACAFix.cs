using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.GameContent;
using Vintagestory.API.Client;
using Vintagestory.API.Config;

#nullable disable

namespace MoreCheese.Patches
{
    [HarmonyPatchCategory("morecheez-aca-compat")]
    internal static class MoreCheeseACAPatches
    {   
        // Prefix patch runs before the execution of patched method of the class.
        // Returning true calls the original method after patch execution, returning false - doesn't.

        // This patch basically mirrors the original method
        //  - https://github.com/anegostudios/vssurvivalmod/blob/36d9550e19c32197e8f0d8a9780a5d0b1320dc7c/Block/BlockLinen.cs#L21-L75
        // just replacing hardcoded cottage cheese volume check with loaded value from config.
        [HarmonyPrefix()]
        [HarmonyPatch("BlockExpandedLinen", "OnHeldInteractStart")]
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
        }                // which will fail the exact same validation and call base method

        // for correct amount of salt in HUD
        [HarmonyPostfix]
        [HarmonyPatch("BlockExpandedCheeseCurdsBundle", "GetPlacedBlockInteractionHelp")]
        public static void PatchGetPlacedBlockInteractionHelpWithDifferentSaltAmount(IWorldAccessor world, ref WorldInteraction[] __result)
        {
            int saltAmount = MoreCheeseModSystem.config.SaltPerCheeseWheel;
            ItemStack[] newSaltStack = new ItemStack[]
            {
                new ItemStack(world.GetItem(new AssetLocation("salt")), saltAmount)
            };

            foreach (var wi in __result) // __result is the array of interactions created by OnLoaded() of bundle block 
            {
                if (wi.ActionLangCode == "blockhelp-curdbundle-addsalt")
                {
                    wi.GetMatchingStacks = (w, blockSel, entitySel) =>
                    {
                        BECheeseCurdsBundle beccb = world.BlockAccessor.GetBlockEntity(blockSel.Position) as BECheeseCurdsBundle;
                        return beccb?.State == EnumCurdsBundleState.Opened ? newSaltStack : null;
                    };
                    break;
                }
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch("BlockExpandedCheeseCurdsBundle", "OnBlockInteractStart")]
        public static bool PatchOnBlockInteractStartWithDifferentSaltAmount(BlockCheeseCurdsBundle __instance, IPlayer byPlayer, BlockSelection blockSel, ref bool __result)
        {
            ICoreAPI api = Traverse.Create(__instance).Field<ICoreAPI>("api").Value;
            if (api.Side != EnumAppSide.Server) {
                return true;
            }

            BECheeseCurdsBundle beccb = api.World.BlockAccessor.GetBlockEntity(blockSel.Position) as BECheeseCurdsBundle;
            ItemSlot hotbarSlot = byPlayer.InventoryManager.ActiveHotbarSlot;

            if (beccb?.State == EnumCurdsBundleState.Opened)
            {
                int saltAmount = MoreCheeseModSystem.config.SaltPerCheeseWheel;

                if (hotbarSlot.Itemstack?.Collectible.Code.Path == "salt" && hotbarSlot.StackSize >= saltAmount)
                {
                    beccb.State = EnumCurdsBundleState.OpenedSalted;
                    hotbarSlot.TakeOut(saltAmount);
                    hotbarSlot.MarkDirty();
                }

                __result = true; // what caller receives from patched method if original was skipped with false
                return false;
            }

            return true;
        }
    }
}