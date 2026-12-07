using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace UndoAndRestartCode;

internal sealed class RunStateSnapshot
{
    private readonly RunState _runState;
    private readonly List<CardModel> _allCards;
    private readonly int _nextRoomId;
    private readonly CombatRoomSnapshot? _combatRoom;

    private RunStateSnapshot(RunState runState, ObjectGraphSnapshot.SnapshotContext context)
    {
        _runState = runState;
        _allCards = ReflectionUtil.GetRequiredField<List<CardModel>>(runState, "_allCards").ToList();
        context.Capture(runState.ExtraFields);
        context.Capture(runState.Rng);
        context.Capture(runState.Odds);
        context.Capture(runState.SharedRelicGrabBag);
        _nextRoomId = runState.NextRoomId;
        _combatRoom = runState.CurrentRoom is CombatRoom room
            ? CombatRoomSnapshot.Capture(room, context)
            : null;
    }

    public static RunStateSnapshot Capture(RunState runState, ObjectGraphSnapshot.SnapshotContext context)
    {
        return new RunStateSnapshot(runState, context);
    }

    public void Restore(ObjectGraphSnapshot.SnapshotContext context)
    {
        ReflectionUtil.ReplaceList(
            ReflectionUtil.GetRequiredField<List<CardModel>>(_runState, "_allCards"),
            _allCards);
        ReflectionUtil.SetRequiredField(_runState, "<NextRoomId>k__BackingField", _nextRoomId);
        _combatRoom?.Restore(context);
    }

    private sealed class CombatRoomSnapshot
    {
        private readonly CombatRoom _room;
        private readonly bool _isPreFinished;
        private readonly float _goldProportion;
        private readonly Dictionary<Player, List<Reward>> _extraRewards;

        private CombatRoomSnapshot(CombatRoom room, ObjectGraphSnapshot.SnapshotContext context)
        {
            _room = room;
            _isPreFinished = room.IsPreFinished;
            _goldProportion = room.GoldProportion;
            _extraRewards = context.CloneValue(ReflectionUtil.GetRequiredField<Dictionary<Player, List<Reward>>>(room, "_extraRewards"))!;
        }

        public static CombatRoomSnapshot Capture(CombatRoom room, ObjectGraphSnapshot.SnapshotContext context)
        {
            return new CombatRoomSnapshot(room, context);
        }

        public void Restore(ObjectGraphSnapshot.SnapshotContext context)
        {
            ReflectionUtil.SetRequiredField(_room, "_isPreFinished", _isPreFinished);
            ReflectionUtil.SetRequiredField(_room, "<GoldProportion>k__BackingField", _goldProportion);

            Dictionary<Player, List<Reward>> destination =
                ReflectionUtil.GetRequiredField<Dictionary<Player, List<Reward>>>(_room, "_extraRewards");

            destination.Clear();
            foreach ((Player player, List<Reward> rewards) in _extraRewards)
            {
                destination[player] = context.CloneValue(rewards)!;
            }
        }
    }
}
