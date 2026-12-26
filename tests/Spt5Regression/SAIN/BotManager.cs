namespace SAIN.Components
{
    public sealed class BotManagerComponent
    {
        public static BotManagerComponent Instance { get; set; }
        public object GameWorld { get; init; }
        public Dictionary<string, object> Bots { get; } = new();
    }

    public sealed record BotComponent(BotPlayer Player, BotInfo Info)
    {
        public object Mover { get; init; }
    }
    public sealed record BotPlayer(string ProfileId);
    public sealed class BotInfo
    {
        public SAIN.Models.Preset.Personalities.EPersonality Personality { get; set; }
    }
}

namespace SAIN.Models.Preset.Personalities
{
    public enum EPersonality { Normal, Rat, GigaChad }
}
