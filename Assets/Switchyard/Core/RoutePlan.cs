using System;
using System.Collections.Generic;

namespace Switchyard
{
    // Each edit produces a new snapshot so a previous dispatch can be replayed.
    public sealed class RoutePlan
    {
        readonly Board board;
        readonly HashSet<string> diverted = new HashSet<string>();
        public Dispatch Preview { get; private set; }

        public RoutePlan(Board board)
        {
            if (board == null) throw new ArgumentNullException(nameof(board));
            this.board = board;
            Preview = new Dispatch(board.Yard, diverted);
        }

        public bool TryToggle(int column, int row)
        {
            var id = board.TrackAt(column, row);
            if (!board.Yard.IsSwitch(id)) return false;
            if (!diverted.Add(id)) diverted.Remove(id);
            Preview = new Dispatch(board.Yard, diverted);
            return true;
        }
    }
}
