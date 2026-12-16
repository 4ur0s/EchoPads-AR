using System;
using System.Collections.Generic;

namespace EchoPads
{
    public enum GamePhase { Ready, Playback, Input, RoundComplete, Failed }
    public enum PadResult { Ignored, Match, RoundComplete, Mistake }

    public sealed class SequenceGame
    {
        public const int PadCount = 4;
        private readonly Func<int> nextPad;
        private readonly List<int> pattern = new();

        public IReadOnlyList<int> Pattern { get; }
        public GamePhase Phase { get; private set; }
        public int CompletedRounds { get; private set; }
        public int MatchedCount { get; private set; }

        public SequenceGame(Func<int> nextPad)
        {
            this.nextPad = nextPad;
            Pattern = pattern.AsReadOnly();
        }

        public void Start()
        {
            pattern.Clear();
            CompletedRounds = 0;
            AppendPad();
        }

        public void BeginInput()
        {
            if (Phase == GamePhase.Playback)
                Phase = GamePhase.Input;
        }

        public bool Replay()
        {
            if (Phase != GamePhase.Playback && Phase != GamePhase.Input)
                return false;

            MatchedCount = 0;
            Phase = GamePhase.Playback;
            return true;
        }

        public void NextRound()
        {
            if (Phase == GamePhase.RoundComplete)
                AppendPad();
        }

        public PadResult Press(int pad)
        {
            if (Phase != GamePhase.Input || pad < 0 || pad >= PadCount)
                return PadResult.Ignored;

            if (pad != pattern[MatchedCount])
            {
                Phase = GamePhase.Failed;
                return PadResult.Mistake;
            }

            MatchedCount++;
            if (MatchedCount < pattern.Count)
                return PadResult.Match;

            CompletedRounds++;
            Phase = GamePhase.RoundComplete;
            return PadResult.RoundComplete;
        }

        private void AppendPad()
        {
            pattern.Add(nextPad());
            MatchedCount = 0;
            Phase = GamePhase.Playback;
        }
    }
}
