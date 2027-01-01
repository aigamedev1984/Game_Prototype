using System;

namespace STL.Gameplay.TimeWeather
{
    public enum TimeOfDayPhase { Dawn, Day, Dusk, Night }

    public readonly struct WorldClockSnapshot
    {
        public double Progress { get; }
        public int DayNumber { get; }
        public double SecondsIntoDay { get; }
        public TimeOfDayPhase Phase { get; }

        public WorldClockSnapshot(double progress, int dayNumber, double secondsIntoDay, TimeOfDayPhase phase)
        {
            Progress = progress; DayNumber = dayNumber; SecondsIntoDay = secondsIntoDay; Phase = phase;
        }
    }

    /// <summary>Authoritative simulation clock. Rendering consumes snapshots; it never advances time.</summary>
    public sealed class WorldClock
    {
        private readonly double _dayLengthSeconds;
        private double _elapsedGameSeconds;

        public WorldClock(double dayLengthSeconds = 240.0)
        {
            if (double.IsNaN(dayLengthSeconds) || double.IsInfinity(dayLengthSeconds) || dayLengthSeconds <= 0.0)
                throw new ArgumentOutOfRangeException(nameof(dayLengthSeconds));
            _dayLengthSeconds = dayLengthSeconds;
        }

        public WorldClockSnapshot Advance(double elapsedRealSeconds, double multiplier = 1.0)
        {
            if (double.IsNaN(elapsedRealSeconds) || double.IsInfinity(elapsedRealSeconds) || elapsedRealSeconds < 0.0)
                throw new ArgumentOutOfRangeException(nameof(elapsedRealSeconds));
            if (double.IsNaN(multiplier) || double.IsInfinity(multiplier) || multiplier < 0.0)
                throw new ArgumentOutOfRangeException(nameof(multiplier));

            _elapsedGameSeconds += elapsedRealSeconds * multiplier;
            double seconds = _elapsedGameSeconds % _dayLengthSeconds;
            double progress = seconds / _dayLengthSeconds;
            TimeOfDayPhase phase = progress < 0.2 ? TimeOfDayPhase.Dawn
                : progress < 0.55 ? TimeOfDayPhase.Day
                : progress < 0.7 ? TimeOfDayPhase.Dusk : TimeOfDayPhase.Night;
            int dayNumber = checked((int)Math.Floor(_elapsedGameSeconds / _dayLengthSeconds) + 1);
            return new WorldClockSnapshot(progress, dayNumber, seconds, phase);
        }
    }
}
