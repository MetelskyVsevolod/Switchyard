using System;
using System.Collections.Generic;

namespace Switchyard
{
    public enum RunPhase { Planning, Moving, Arrived }

    // Grid coordinates, with the same horizontal-tangent cubic links as the harbor map.
    public sealed class TrainRun
    {
        readonly Board board;
        readonly RoutePlan plan;
        readonly List<Point> path = new List<Point>();
        int segment;
        double elapsed;
        public RunPhase Phase { get; private set; }
        public Dispatch Preview => plan.Preview;
        public Outcome? Result => Phase == RunPhase.Arrived ? Preview.Result : (Outcome?)null;
        public double X { get; private set; }
        public double Y { get; private set; }
        public double Duration => path.Count == 0 ? 0 : path[path.Count - 1].Time;
        const double CellsPerSecond = 2;

        struct Point
        {
            public readonly double X, Y, Time;
            public Point(double x, double y, double time) { X = x; Y = y; Time = time; }
        }

        public TrainRun(Board board)
        {
            plan = new RoutePlan(board);
            this.board = board;
            ResetPosition();
        }

        void ResetPosition()
        {
            path.Clear();
            elapsed = segment = 0;
            X = board[board.Yard.Start].X;
            Y = board[board.Yard.Start].Y;
            Phase = RunPhase.Planning;
        }

        public bool TryToggle(int column, int row)
        {
            return Phase == RunPhase.Planning && plan.TryToggle(column, row);
        }

        public bool Depart()
        {
            if (Phase != RunPhase.Planning) return false;
            path.Add(new Point(X, Y, 0));
            for (int i = 1; i < Preview.Route.Count; i++)
                AddLink(board[Preview.Route[i - 1]], board[Preview.Route[i]]);
            Phase = RunPhase.Moving;
            Advance(0);
            return true;
        }

        // Accumulate distance so long links take longer and the train doesn't slow at switches.
        void AddLink(Board.Cell a, Board.Cell b)
        {
            for (int i = 1; i <= 32; i++)
            {
                double t = i / 32.0;
                double x = a.X + (b.X - a.X) * t * (1.5 - 1.5 * t + t * t);
                double y = a.Y + (b.Y - a.Y) * t * t * (3 - 2 * t);
                var last = path[path.Count - 1];
                double dx = x - last.X, dy = y - last.Y;
                double distance = Math.Sqrt(dx * dx + dy * dy);
                if (distance > 0) path.Add(new Point(x, y, last.Time + distance / CellsPerSecond));
            }
        }

        public void Advance(double seconds)
        {
            if (seconds < 0 || double.IsNaN(seconds) || double.IsInfinity(seconds))
                throw new ArgumentOutOfRangeException(nameof(seconds));
            if (Phase != RunPhase.Moving) return;
            elapsed += seconds;
            while (segment + 1 < path.Count && path[segment + 1].Time <= elapsed) segment++;
            var a = path[segment];
            if (segment + 1 == path.Count)
            {
                X = a.X;
                Y = a.Y;
                Phase = RunPhase.Arrived;
                return;
            }
            var b = path[segment + 1];
            double t = (elapsed - a.Time) / (b.Time - a.Time);
            X = a.X + t * (b.X - a.X);
            Y = a.Y + t * (b.Y - a.Y);
        }

        public bool Retry()
        {
            if (Phase != RunPhase.Arrived) return false;
            ResetPosition();
            return true;
        }
    }
}
