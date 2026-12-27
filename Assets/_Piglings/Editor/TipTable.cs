namespace Piglings.EditorTools
{
    /// <summary>
    /// The tags' starting words (#162): what TipsTool writes into Tips.asset. Engine-free, so CoreCheck holds them to the game's one glossary:
    ///   wolfbots (never robots or enemies) · points · chain · multiplier · hour, dawn, night · pegs · stones · the golden line · floor · wall.
    /// A title is all capitals, a line is one or two short sentences that say what the player gets from the thing.
    /// </summary>
    internal static class TipTable
    {
        internal static readonly (string id, string title, string line)[] All =
        {
            // The barn
            ("sign", "NIGHT {night}", "Tonight, and how many hours it has till dawn."),
            ("signStars", "STARS", "One star for each hour. They turn gold once you reach dawn."),
            ("cord", "MOON CORD", "Pull it to go out and choose a night."),
            ("drum", "PEG DRUM", "Choose the pegs you take into the night."),
            ("shelf", "PEG SHELF", "These pegs go with you into the night."),
            ("materials", "MATERIALS", "Choose what each floor of the barn is made of."),
            ("pile", "STONES", "Choose what the pig throws."),
            ("refill", "PER HOUR", "Stones you get back at every new hour."),
            ("pig", "THE PIG", "He throws the stones and defends the barn."),
            ("tips", "TIPS", "Turn these little tags on or off."),

            // Pegs, wherever they are
            ("pegPlain", "PLAIN PEG", "Adds a few points each time something hits it."),
            ("pegBouncy", "BOUNCY PEG", "Bounces things hard and raises the chain’s multiplier."),
            ("pegBomb", "BOMB PEG", "Blows up when hit and knocks nearby wolfbots off."),
            ("pegSplitter", "SPLITTER PEG", "Splits a stone in two. Higher levels split it into more."),
            ("pegGravity", "GRAVITY PEG", "What hits it falls up, as far as the golden line."),
            ("pegLocked", "LOCKED", "Unlocks at dawn, night {night}."),
            ("drumRoll", "PEG DRUM", "Roll it to see the other pegs."),

            // Walls: on the barn and on the hoist
            ("wallStraw", "STRAW WALL", "A bomb peg here burns every wolfbot off this floor."),
            ("wallWood", "WOOD WALL", "Splinters fly when something hits a splitter peg here."),
            ("wallBrick", "BRICK WALL", "A gravity peg here also throws up a brick."),
            ("wallRed", "RED WALL", "A plain wall. Pegs do nothing extra on it."),
            ("crate", "CRATE", "The last wall you took off. Drag it back anytime."),

            // The stone choice
            ("stoneOn", "{name}", "The pig throws this one. Touch it to look closer."),
            ("stoneOther", "{name}", "Pull it to the middle and the pig throws it."),
            ("stoneLocked", "LOCKED", "You don’t have this one yet."),
            ("stoneBar", "EVOLUTION", "Hit wolfbots with it. Every notch is one more stone."),
            ("stoneNow", "NOW", "What the pig’s throw looks like today."),
            ("stoneNext", "NEXT EVOLUTION", "Fill the bar and your throw becomes this."),
            ("stoneLater", "LATER EVOLUTION", "It comes after the next one."),
            ("stonePast", "PASSED", "What your throw looked like before."),
            ("statPieces", "PIECES", "How many pieces fly in one throw."),
            ("statPoints", "POINTS", "The points every throw’s chain starts with."),
            ("statSize", "SIZE", "Bigger is easier to hit with."),
            ("statWeight", "WEIGHT", "Heavier pushes wolfbots harder."),
            ("statPile", "PILE", "How many stones you start the night with."),
            ("statPerHour", "PER HOUR", "Stones you get back at every new hour."),
            ("back", "BACK", "Back to the barn."),

            // The night map
            ("mapMoon", "MOON", "Hold it to start the night."),
            ("mapStar", "NIGHT {night}", "Move the moon here to choose this night."),
            ("mapLocked", "NIGHT {night}", "Locked. Reach dawn on the night before it."),
            ("mapSign", "NIGHT {night}", "The night under the moon. One star for each hour."),
            ("mapGift", "DAWN GIFT", "Reach dawn on this night and it’s yours."),
            ("mapBarn", "THE BARN", "Touch it to go back in."),

            // The night's board
            ("hour", "HOUR {hour}", "Every chain’s points are multiplied by {mult} this hour."),
            ("toHour", "TO HOUR {hour}", "Score this many more points to reach the next hour."),
            ("toDawn", "TO DAWN", "Score this many more points and you made it."),
            ("nextHour", "NEXT HOUR", "It brings a bigger multiplier, stones and pegs."),
            ("laterHour", "HOUR {hour}", "The points this hour takes, and its multiplier."),
            ("passedHour", "HOUR {hour}", "You already got through this one."),
            ("dawn", "DAWN", "Get through every hour and the night is won."),
            ("dawnGift", "DAWN GIFT", "Reach dawn and it’s yours."),
            ("best", "BEST THROW", "Your best one so far tonight."),

            // The night
            ("moon", "MOON", "It goes down from star to star as you earn points."),
            ("star", "HOUR {hour}", "The moon gets here when this hour begins."),
            ("nightPile", "YOUR STONES", "Run out of stones and the night is lost."),
            ("nightPegs", "YOUR PEGS", "You throw one onto the wall at every new hour."),
            ("line", "GOLDEN LINE", "Wolfbots over it are close to your stones, but worth more."),
            ("heap", "WOLFBOT HEAP", "The wolfbots you knocked off tonight, and in all."),

            // The hill, and the kinds of wolfbots wherever they are
            ("wolf", "THE WOLF", "He sends the wolfbots. Reach dawn and he runs."),
            ("tree", "THE WOLF’S TREE", "Tonight’s wolfbots hang here. Most are the kind in the red light."),
            ("wolfbot", "WOLFBOT", "Knock it off before it steals a stone."),
            ("jumper", "JUMPER", "Crouches, then leaps. Hit it while it crouches."),
            ("plungers", "PLUNGERS", "Holds on after the first hit. Hit it twice."),
            ("listener", "LISTENER", "Climbs away from the wolfbot nearest to it."),
            ("pathfinder", "PATHFINDER", "Keeps away from your special pegs. The dots show its way."),
            ("dodger", "DODGER", "Leaps away once, then loses its balance. Hit it then."),
        };
    }
}
