// Assets/Scripts/Core/HowToPlay.cs
// The Journal's "How to play" pages (playtest: the Journal was only a dry list, and players wanted to look the rules up
// again later, with clips). One page per part of the game, in the order a new player meets them. Each page has a short
// looping clip recorded from the real game (Resources/Clips/<Id>.png, made by the ClipRecorder play-mode tool) and the
// rules in plain words.
namespace RL.Core
{
    public struct HowToPage
    {
        public string Id, Title, Icon, Rules;
        public HowToPage(string id, string title, string icon, string rules) { Id = id; Title = title; Icon = icon; Rules = rules; }
    }

    public static class HowToPlay
    {
        public static HowToPage[] Pages(string act) => new[]
        {
            new HowToPage("shards", "1. Take shards", "box",
                $"Walk with WASD or the arrow keys. Follow the golden lights to the shard crates and {act}. Your satchel holds a few shards at a time: the counter by Maya shows how many."),
            new HowToPage("bench", "2. Open the case at the bench", "bench",
                $"Carry the shards to Bench 1 and {act} to lay them down. When the bench has enough shards for the case, {act} again to open the case sheet."),
            new HowToPage("casesheet", "3. Solve the case sheet", "magnifier",
                "Click a shard and read its clues: shape, material, era style and tool marks. Then Place it in its gap, Flag it if it is a forgery, or put it in Storage if it belongs to another artifact. Right calls earn stars; wrong ones cost a little."),
            new HowToPage("display", "4. Put the artifact on display", "star",
                $"Pick the finished artifact up from the bench and carry it to the glowing pedestal, then {act}. Every display raises your rating and brings more visitors."),
            new HowToPage("screen", "5. Your screen", "info",
                "Top left: coins, rating and visitors per minute. Top middle: how much of the hall is restored. The curator's request card pays a bonus when you reach its goal. Journal, Upgrades, Staff and Settings are at the top right."),
            new HowToPage("tickets", "6. Ticket money", "coin",
                $"Visitors pay at the ticket booth and their coins pile up on the counter. Walk to the booth and {act} to collect them, or hire Sam the ticket clerk to do it for you."),
            new HowToPage("mop", "7. Keep the floor clean", "check",
                $"Visitors walk mud in. Take the mop from the blue bucket, walk over the dirt, then put the mop back. At {Balance.LitterWarn} dirty patches the visitors pill turns yellow; at {Balance.LitterClosed} the museum closes until you mop it down to {Balance.LitterReopen}. A Cleaner mops for you."),
            new HowToPage("storeroom", "8. Collectors and the storeroom", "storage",
                $"Once a hall is complete, its bench makes copy pieces for collectors. Keep them on the storeroom shelves (up to {Balance.StoreroomSize}). When a collector waits at the counter, open the storeroom, take the piece in their thought cloud and hand it over. A Courier carries pieces for you."),
            new HowToPage("upgrades", "9. Upgrades and staff", "up",
                "The Upgrades desk (or the Upgrades button) sells a bigger satchel, a second bench and more. The Staff tab hires a Restorer, Courier, Cleaner, Digger and a ticket clerk who work while you play."),
            new HowToPage("night", "10. Night lantern tours", "hint",
                $"At night, walk to the lantern by the entrance and {act} to start a tour. Lead the group to the glowing displays: they leave tips and raise your rating."),
            new HowToPage("hall2", "11. Hall II, the Roman wing", "unlock",
                "Fill all 8 places in Hall I and the rope opens. Roman shards are dug up in the yard and washed at the basin before they go to the bench. Its first case is guided too."),
        };
    }
}
