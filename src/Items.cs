using System;
using System.Text;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Util;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace TheseOldBones
{
    public class ItemFossil : Item
    {
        public static string QualityFor(double intactFraction)
        {
            if (intactFraction >= 0.95) return "pristine";
            if (intactFraction >= 0.7) return "fine";
            return "chipped";
        }

        public override string GetHeldItemName(ItemStack itemStack)
        {
            string q = itemStack.Attributes.GetString("quality");
            string name = base.GetHeldItemName(itemStack);
            if (q == null) return name;
            return Lang.Get("theseoldbones:quality-" + q) + " " + name;
        }

        public override void GetHeldItemInfo(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, bool withDebugInfo)
        {
            base.GetHeldItemInfo(inSlot, dsc, world, withDebugInfo);
            dsc.AppendLine(Lang.Get("theseoldbones:fossil-desc-" + Variant["type"]));
            if (CanProspect) dsc.AppendLine(Lang.Get("theseoldbones:prospect-help"));
        }

        bool CanProspect => Attributes?["prospects"].AsBool(false) == true;

        static bool IsPaper(ItemStack s) => s?.Collectible?.Code != null && s.Collectible.FirstCodePart() == "paper";

        /// <summary>Hold a small fossil in one hand and paper in the other: right-click to sense the nearest buried skeleton.</summary>
        public override void OnHeldInteractStart(ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, bool firstEvent, ref EnumHandHandling handling)
        {
            var ep = byEntity as EntityPlayer;
            var other = ep?.LeftHandItemSlot == slot ? ep?.Player?.InventoryManager?.ActiveHotbarSlot : ep?.LeftHandItemSlot;
            if (!firstEvent || !CanProspect || ep == null || !IsPaper(other?.Itemstack))
            {
                base.OnHeldInteractStart(slot, byEntity, blockSel, entitySel, firstEvent, ref handling);
                return;
            }
            handling = EnumHandHandling.PreventDefault;
            if (byEntity.World.Side != EnumAppSide.Server) return;
            var sp = ep.Player as IServerPlayer;
            var p = ep.Pos.AsBlockPos;
            FossilSite best = null; double bd = double.MaxValue;
            lock (FossilWorldGen.Sites)
            {
                foreach (var site in FossilWorldGen.Sites)
                {
                    double d = Math.Sqrt((double)(site.X - p.X) * (site.X - p.X) + (double)(site.Z - p.Z) * (site.Z - p.Z));
                    if (d < bd) { bd = d; best = site; }
                }
            }
            other.TakeOut(1); other.MarkDirty();
            byEntity.World.PlaySoundAt(new AssetLocation("game:sounds/effect/writing"), byEntity, ep.Player, true, 8);
            string lang = sp?.LanguageCode ?? "en";
            if (best == null || bd > TheseOldBonesMod.Config.ProspectRange)
            {
                sp?.SendMessage(GlobalConstants.GeneralChatGroup, Lang.GetL(lang, "theseoldbones:prospect-none", TheseOldBonesMod.Config.ProspectRange), EnumChatType.Notification);
                return;
            }
            double ang = Math.Atan2(best.Z - p.Z, best.X - p.X) * GameMath.RAD2DEG; // 0 = east, 90 = south
            string[] dirs = { "east", "southeast", "south", "southwest", "west", "northwest", "north", "northeast" };
            string dir = Lang.GetL(lang, "theseoldbones:dir-" + dirs[(int)Math.Round(GameMath.Mod(ang, 360) / 45) % 8]);
            int dist = (int)(Math.Round(bd / 25) * 25);
            int depth = p.Y - best.Y;
            string near = dist <= 12 ? Lang.GetL(lang, "theseoldbones:prospect-here", depth) : Lang.GetL(lang, "theseoldbones:prospect-far", dir, Math.Max(25, dist));
            sp?.SendMessage(GlobalConstants.GeneralChatGroup, near + " " + Lang.GetL(lang, "theseoldbones:prospect-depth", best.Y), EnumChatType.Notification);
        }

        public override WorldInteraction[] GetHeldInteractionHelp(ItemSlot inSlot)
        {
            var baseHelp = base.GetHeldInteractionHelp(inSlot) ?? new WorldInteraction[0];
            if (!CanProspect) return baseHelp;
            return new[] { new WorldInteraction { ActionLangCode = "theseoldbones:heldhelp-prospect", MouseButton = EnumMouseButton.Right } }.Append(baseHelp);
        }
    }

    /// <summary>Read (right-click) to learn how to clay-form a new kind of pottery.</summary>
    public class ItemPotterySchematic : Item
    {
        public override void OnHeldInteractStart(ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, bool firstEvent, ref EnumHandHandling handling)
        {
            if (!firstEvent || !(byEntity is EntityPlayer ep)) return;
            // Let the player still place clay etc. when aiming at a block while sneaking
            if (blockSel != null && byEntity.Controls.ShiftKey) return;
            handling = EnumHandHandling.PreventDefault;

            string type = Variant["type"];
            string key = TheseOldBonesMod.KnowsKey(type);
            if (byEntity.World.Side != EnumAppSide.Server) return;
            var sp = ep.Player as IServerPlayer;
            if (ep.WatchedAttributes.GetBool(key))
            {
                sp?.SendMessage(GlobalConstants.GeneralChatGroup, Lang.GetL(sp.LanguageCode, "theseoldbones:msg-alreadyknown", Lang.GetL(sp.LanguageCode, "theseoldbones:pottery-" + type)), EnumChatType.Notification);
                return;
            }
            ep.WatchedAttributes.SetBool(key, true);
            ep.WatchedAttributes.MarkPathDirty(key);
            sp?.SendMessage(GlobalConstants.GeneralChatGroup, Lang.GetL(sp.LanguageCode, "theseoldbones:msg-learned", Lang.GetL(sp.LanguageCode, "theseoldbones:pottery-" + type)), EnumChatType.Notification);
            byEntity.World.PlaySoundAt(new AssetLocation("game:sounds/effect/writing"), byEntity, ep.Player, true, 8);
            slot.TakeOut(1);
            slot.MarkDirty();
        }

        public override void GetHeldItemInfo(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, bool withDebugInfo)
        {
            base.GetHeldItemInfo(inSlot, dsc, world, withDebugInfo);
            dsc.AppendLine(Lang.Get("theseoldbones:schematic-help"));
        }

        public override WorldInteraction[] GetHeldInteractionHelp(ItemSlot inSlot)
        {
            return new[] { new WorldInteraction { ActionLangCode = "theseoldbones:heldhelp-read", MouseButton = EnumMouseButton.Right } }.Append(base.GetHeldInteractionHelp(inSlot) ?? new WorldInteraction[0]);
        }
    }

    public class ItemAncientSeed : ItemPlantableSeed
    {
        public override void GetHeldItemInfo(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, bool withDebugInfo)
        {
            base.GetHeldItemInfo(inSlot, dsc, world, withDebugInfo);
            Block crop = world.GetBlock(CodeWithPath("crop-" + Variant["type"] + "-1"));
            if (crop?.Attributes == null) return;
            float min = crop.Attributes["thriveMin"].AsFloat(10), max = crop.Attributes["thriveMax"].AsFloat(25);
            dsc.AppendLine(Lang.Get("theseoldbones:seed-thrives", Math.Round(min), Math.Round(max)));
        }
    }

    /// <summary>Ancient crops grow faster inside their favourite temperature band and slower outside it.</summary>
    [HarmonyPatch(typeof(BlockEntityFarmland), nameof(BlockEntityFarmland.GetHoursForNextStage))]
    public static class FarmlandGrowthPatch
    {
        public static void Postfix(BlockEntityFarmland __instance, ref double __result)
        {
            try
            {
                if (__result >= 99999999 || __instance.Api == null) return;
                Block crop = __instance.Api.World.BlockAccessor.GetBlock(__instance.Pos.UpCopy());
                if (crop?.Code == null || crop.Code.Domain != TheseOldBonesMod.Domain || crop.Attributes == null) return;
                float min = crop.Attributes["thriveMin"].AsFloat(10), max = crop.Attributes["thriveMax"].AsFloat(25);
                var conds = __instance.Api.World.BlockAccessor.GetClimateAt(__instance.Pos, EnumGetClimateMode.NowValues);
                if (conds == null) return;
                float speed = conds.Temperature >= min && conds.Temperature <= max ? TheseOldBonesMod.Config.ThriveGrowthSpeed : TheseOldBonesMod.Config.OutsideGrowthSpeed;
                if (speed > 0.01f) __result /= speed;
            }
            catch (Exception) { }
        }
    }
}
