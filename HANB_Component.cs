using System;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using Il2CppInterop.Runtime.Attributes;
using Il2CppInterop.Runtime.InteropTypes;
using UnityEngine;
using static EFT.Player;

namespace HandsAreNotBusy;

internal sealed class HANB_Component : MonoBehaviour
{
    private LocalPlayer _player;

    public HANB_Component(IntPtr pointer) : base(pointer)
    {
    }

    private void Awake()
    {
        _player = Singleton<GameWorld>.Instance.MainPlayer?.TryCast<LocalPlayer>();

        if (_player == null)
        {
            HANB_Plugin.HANB_Logger.LogError("Unable to find LocalPlayer, destroying module.");
            Destroy(this);
            return;
        }

        if (!_player.IsYourPlayer)
        {
            HANB_Plugin.HANB_Logger.LogError("MainPlayer is not your player, destroying module");
            Destroy(this);
        }
    }

    private void Update()
    {
        if (!Singleton<GameWorld>.Instantiated)
        {
            return;
        }

        if (_player == null)
        {
            return;
        }

        if (HANB_Plugin.ResetKey.Value.IsDown())
        {
            FixHandsController(_player);
        }
    }

    [HideFromIl2Cpp]
    private static void FixHandsController(Player player)
    {
        var inventoryController = player.InventoryController;
        if (inventoryController != null)
        {
            var length = inventoryController.ActiveEvents.Count;
            if (length > 0)
            {
                var args = new ItemEventArgs[length];
                for (var i = 0; i < length; i++)
                {
                    args[i] = inventoryController.ActiveEvents[i];
                }
                foreach (var queuedEvent in args)
                {
                    inventoryController.RemoveActiveEvent(queuedEvent);
                }
                HANB_Plugin.HANB_Logger.LogInfo($"Cleared {length} stuck inventory operations.");
            }

            var handsController = player.HandsController;

            var currentFirearmController = handsController?.TryCast<FirearmController>();

            if (currentFirearmController is not null)
            {
                var movementContext = player.MovementContext;
                movementContext.OnStateChangedField = DetachHandlers(movementContext.OnStateChangedField, currentFirearmController);
                var physical = player.Physical;
                physical.OnSprintStateChangedEventField = DetachHandlers(physical.OnSprintStateChangedEventField, currentFirearmController);
                currentFirearmController.RemoveBallisticCalculator();
            }

            try
            {
                player.SpawnController(EmptyHandsController.CreateController<EmptyHandsController>(player));
            }
            catch (Exception ex)
            {
                HANB_Plugin.HANB_Logger.LogWarning("Stopped exception when spawning controller: " + ex);
            }

            if (player.LastEquippedWeaponOrKnifeItem != null)
            {
                ItemManipulator.Discard(player.LastEquippedWeaponOrKnifeItem, inventoryController, true);
            }

            player.ProcessStatus = EProcessStatus.None;

            player.TrySetLastEquippedWeapon();

            player.SetInventoryOpened(false);

            handsController?.Destroy();

            if (handsController != null)
            {
                Destroy(handsController);
            }

            var firearmController = player.HandsController?.TryCast<FirearmController>();
            if (firearmController != null && firearmController.Weapon != null)
            {
                player.ProceduralWeaponAnimation._firearmAnimationData = firearmController;
            }
        }
        else
        {
            HANB_Plugin.HANB_Logger.LogError("FixHandsController: could not find '_inventoryController' field!");
        }
    }

    [HideFromIl2Cpp]
    private static T DetachHandlers<T>(T handlers, Il2CppObjectBase target) where T : Il2CppSystem.Delegate
    {
        if (handlers == null)
        {
            return null;
        }

        Il2CppSystem.Delegate remaining = handlers;
        foreach (var handler in handlers.GetInvocationList())
        {
            if (handler.m_target != null && handler.m_target.Pointer == target.Pointer)
            {
                remaining = Il2CppSystem.Delegate.Remove(remaining, handler);
            }
        }

        return remaining?.Cast<T>();
    }
}
