using System;
using System.Runtime.CompilerServices;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace TheseOldBones
{
    public sealed class StickFirestarting : CollectibleBehavior
    {
        static readonly AssetLocation StickCode = new("game", "stick");

        readonly ItemFirestarter firestarter;
        readonly ConditionalWeakTable<EntityAgent, Attempt> attempts = new();

        sealed record Attempt(BlockPos Position, ItemSlot ToolSlot);

        public StickFirestarting(Item stick, ItemFirestarter firestarter) : base(stick)
        {
            this.firestarter = firestarter;
        }

        public override void OnHeldInteractStart(ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel,
            EntitySelection entitySel, bool firstEvent, ref EnumHandHandling handHandling, ref EnumHandling handling)
        {
            if (attempts.TryGetValue(byEntity, out var previous))
            {
                if (!firstEvent)
                {
                    handHandling = EnumHandHandling.PreventDefault;
                    handling = EnumHandling.PreventSubsequent;
                    return;
                }
                Cancel(0, byEntity, blockSel, entitySel, EnumItemUseCancelReason.ReleasedMouse, previous);
            }

            if (!firstEvent || blockSel?.Position == null || !HasPair(byEntity, slot)) return;

            // Let vanilla apply its own ignition timing and wear to a temporary tool.
            var toolSlot = new DummySlot(new ItemStack(firestarter));
            var firestarterHandling = EnumHandHandling.NotHandled;
            firestarter.OnHeldInteractStart(toolSlot, byEntity, blockSel, entitySel, firstEvent, ref firestarterHandling);
            if (firestarterHandling == EnumHandHandling.NotHandled) return;

            handHandling = firestarterHandling;
            handling = EnumHandling.PreventSubsequent;
            attempts.Add(byEntity, new Attempt(blockSel.Position.Copy(), toolSlot));
        }

        public override bool OnHeldInteractStep(float secondsUsed, ItemSlot slot, EntityAgent byEntity,
            BlockSelection blockSel, EntitySelection entitySel, ref EnumHandling handling)
        {
            if (!attempts.TryGetValue(byEntity, out var attempt)) return false;

            handling = EnumHandling.PreventSubsequent;
            if (HasPair(byEntity, slot) && attempt.Position.Equals(blockSel?.Position))
                return firestarter.OnHeldInteractStep(secondsUsed, attempt.ToolSlot, byEntity, blockSel, entitySel);

            Cancel(secondsUsed, byEntity, blockSel, entitySel, EnumItemUseCancelReason.ReleasedMouse, attempt);
            return false;
        }

        public override void OnHeldInteractStop(float secondsUsed, ItemSlot slot, EntityAgent byEntity,
            BlockSelection blockSel, EntitySelection entitySel, ref EnumHandling handling)
        {
            if (!attempts.TryGetValue(byEntity, out var attempt)) return;

            handling = EnumHandling.PreventSubsequent;
            if (HasPair(byEntity, slot) && attempt.Position.Equals(blockSel?.Position))
                firestarter.OnHeldInteractStop(secondsUsed, attempt.ToolSlot, byEntity, blockSel, entitySel);

            Cancel(secondsUsed, byEntity, blockSel, entitySel, EnumItemUseCancelReason.ReleasedMouse, attempt);
        }

        public override bool OnHeldInteractCancel(float secondsUsed, ItemSlot slot, EntityAgent byEntity,
            BlockSelection blockSel, EntitySelection entitySel, EnumItemUseCancelReason cancelReason, ref EnumHandling handling)
        {
            if (!attempts.TryGetValue(byEntity, out var attempt)) return true;

            handling = EnumHandling.PreventSubsequent;
            Cancel(secondsUsed, byEntity, blockSel, entitySel, cancelReason, attempt);
            return true;
        }

        void Cancel(float secondsUsed, EntityAgent byEntity, BlockSelection blockSel,
            EntitySelection entitySel, EnumItemUseCancelReason reason, Attempt attempt)
        {
            attempts.Remove(byEntity);
            firestarter.OnHeldInteractCancel(secondsUsed, attempt.ToolSlot, byEntity, blockSel, entitySel, reason);
        }

        static bool HasPair(EntityAgent entity, ItemSlot rightSlot)
        {
            return entity is EntityPlayer player && ReferenceEquals(player.RightHandItemSlot, rightSlot)
                && StickCode.Equals(rightSlot.Itemstack?.Collectible.Code)
                && StickCode.Equals(player.LeftHandItemSlot?.Itemstack?.Collectible.Code);
        }
    }
}
