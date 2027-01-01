using System.Collections.Generic;
using BalloonParty.Balloon.Controller;
using BalloonParty.Balloon.Model;
using BalloonParty.Configuration.Items;
using BalloonParty.Game.Run;
using BalloonParty.Slots.Actor;
using BalloonParty.Slots.Grid;
using UnityEngine;
using VContainer;
using VContainer.Unity;
using Random = UnityEngine.Random;

namespace BalloonParty.Item
{
    /// <summary>
    ///     Spreads the items whose effects fill the screen (<see cref="ItemSettings.BigEffect" />) over the board's
    ///     cycles. <see cref="ItemAssigner" /> rolls them with their wave as it does any item, but hands them here
    ///     with the balloon it chose: they land on the off-cycle (<see cref="IBoardBeat.OffCycles" />), half a cycle
    ///     after the formations change shape, <see cref="IBigItemPacingSettings.PerCycle" /> at a time and the first
    ///     rolled first. However high the item odds climb, the board never gains them faster than that.
    /// </summary>
    internal sealed class BigItemPacer : ITickable, IRunResettable
    {
        private readonly SlotGrid _grid;
        private readonly IBoardBeat _beat;
        private readonly IItemConfiguration _itemConfig;
        private readonly List<WaitingItem> _waiting = new();
        private readonly List<IHasWriteableItemSlot> _hostBuffer = new();

        // The beat's off-cycle count as last read: items land only on a tick that finds it risen.
        private int _seenOffCycles;

        public int ResetOrder => RunResetOrder.Counters;

        [Inject]
        internal BigItemPacer(SlotGrid grid, IBoardBeat beat, IItemConfiguration itemConfig)
        {
            _grid = grid;
            _beat = beat;
            _itemConfig = itemConfig;
        }

        public void Tick()
        {
            // The count is kept even when it has fallen: a new run starts it over, and that is no off-cycle.
            var settings = _itemConfig.BigItemPacing;
            var offCycles = _beat.OffCycles(settings.CycleShare);
            var onOffCycle = offCycles > _seenOffCycles;
            _seenOffCycles = offCycles;
            if (!onOffCycle)
            {
                return;
            }

            for (var landed = 0; landed < settings.PerCycle && _waiting.Count > 0; landed++)
            {
                if (!TryFindHost(_waiting[0].Host, out var host))
                {
                    // No balloon on the board can take an item: it waits for the next off-cycle.
                    return;
                }

                host.Item.Value = _waiting[0].Type;
                _waiting.RemoveAt(0);
            }
        }

        public void ResetRun(int generation)
        {
            Clear();
        }

        internal bool Paces(ItemSettings item)
        {
            return item.BigEffect && _itemConfig.BigItemPacing.PerCycle > 0;
        }

        /// <summary>Takes an item to land on <paramref name="host" /> later. False when enough are waiting already.</summary>
        internal bool TryHold(ItemType type, IHasWriteableItemSlot host)
        {
            if (_waiting.Count >= _itemConfig.BigItemPacing.MaxWaiting)
            {
                return false;
            }

            _waiting.Add(new WaitingItem(type, host));
            return true;
        }

        internal int CountWaiting(ItemType type)
        {
            var count = 0;
            foreach (var item in _waiting)
            {
                if (item.Type == type)
                {
                    count++;
                }
            }

            return count;
        }

        internal void Clear()
        {
            _waiting.Clear();
        }

        // The balloon its wave chose, or, when that one has been popped or given an item meanwhile, another from
        // the whole board by the same weights.
        private bool TryFindHost(IHasWriteableItemSlot chosen, out IHasWriteableItemSlot host)
        {
            host = chosen;
            if (chosen.Item.Value == ItemType.None && chosen is ISlotActor actor
                && ReferenceEquals(_grid.At(actor.SlotIndex), chosen))
            {
                return true;
            }

            _hostBuffer.Clear();
            for (var col = 0; col < _grid.Columns; col++)
            {
                for (var row = 0; row < _grid.Rows; row++)
                {
                    if (_grid.At(new Vector2Int(col, row)) is IHasWriteableItemSlot slot
                        && slot.Item.Value == ItemType.None && !IsChosen(slot))
                    {
                        _hostBuffer.Add(slot);
                    }
                }
            }

            var index = ItemAssigner.PickWeightedIndex(_hostBuffer, Random.value);
            host = index >= 0 ? _hostBuffer[index] : null;
            _hostBuffer.Clear();
            return host != null;
        }

        private bool IsChosen(IHasWriteableItemSlot slot)
        {
            foreach (var item in _waiting)
            {
                if (ReferenceEquals(item.Host, slot))
                {
                    return true;
                }
            }

            return false;
        }

        private readonly struct WaitingItem
        {
            internal readonly ItemType Type;
            internal readonly IHasWriteableItemSlot Host;

            internal WaitingItem(ItemType type, IHasWriteableItemSlot host)
            {
                Type = type;
                Host = host;
            }
        }
    }
}
