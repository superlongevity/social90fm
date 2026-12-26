namespace SI.Match
{
    public enum EntityKind : sbyte { Unused }
    public enum IncidentImportance : byte { Skippable }
    public struct MatchEntitySetup
    {
        public EntityKind kind;
        public SI.Marshalling.BlittableString shirtName;
        public SI.Marshalling.BlittableString billboardName;
        public sbyte teamIndex;
        public int uniqueID;
    }
    public struct TeamKitSetup { public UnityEngine.Color titleBackgroundColor; public long teamID; }
    public struct MatchEnvironmentSetup { public TeamKitSetup homeTeamKit; public TeamKitSetup awayTeamKit; }
}
