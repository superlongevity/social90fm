namespace FM.Match
{
    using Il2CppInterop.Runtime.InteropTypes.Arrays;
    using Il2CppSystem.Collections.Generic;
    public enum FixtureTeam { Invalid }
    public class MatchCommentaryEvent : Il2CppSystem.Object
    {
        public MatchCommentaryEvent(System.IntPtr p) : base(p) { }
        public FixtureTeam Team { get { throw null; } }
        public Il2CppStringArray TextPast { get { throw null; } }
        public Il2CppStructArray<int> PlayerUniqueIDs { get { throw null; } }
        public int TimeSlice { get { throw null; } }
        public SI.MatchTypes.CommentaryEventDefinitions CommentaryEventID { get { throw null; } }
        public SI.Match.IncidentImportance IncidentImportance { get { throw null; } }
        public int Data1 { get { throw null; } }
    }
    public class MatchFrame : Il2CppSystem.Object
    {
        public MatchFrame(System.IntPtr p) : base(p) { }
        public sbyte HomeGoals { get { throw null; } }
        public sbyte AwayGoals { get { throw null; } }
        public int ClockMinutes { get { throw null; } }
        public int ClockSeconds { get { throw null; } }
        public int CurrentTimeSlice { get { throw null; } }
    }
    public class Match : UnityEngine.MonoBehaviour
    {
        public Match(System.IntPtr p) : base(p) { }
        public MatchFrame m_matchFrame { get { throw null; } }
        public List<MatchCommentaryEvent> m_commentaryEvents { get { throw null; } }
    }
    public class MatchSetup : Il2CppSystem.Object
    {
        public MatchSetup(System.IntPtr p) : base(p) { }
        public Il2CppStructArray<SI.Match.MatchEntitySetup> Entities { get { throw null; } }
        public SI.Match.MatchEnvironmentSetup Environment { get { throw null; } }
    }
    public class MatchPlaybackController : UnityEngine.MonoBehaviour
    {
        public MatchPlaybackController(System.IntPtr p) : base(p) { }
        public Match Match { get { throw null; } }
        public MatchSetup Setup { get { throw null; } }
        public bool IsPastMatch { get { throw null; } }
        public bool IsPkmReplay { get { throw null; } }
        public bool IsFinished { get { throw null; } }
        public bool MatchKickedOff { get { throw null; } }
    }
}
