namespace Piglings.Simulation
{
    /// <summary>Where the campaign scene is between scene load and the reload (M10.C). Only NightFlow writes it. Append only.</summary>
    public enum FlowState
    {
        Boot,         // the camera eases from the Doors (where the last scene left it) into the barn room
        BarnRoom,     // the day loadout: open a corner of the barn, or pull the cord out to the sky (#148)
        Tower,        // slice placement (the whole tower in view)
        Rising,       // the moon was held until it was full: the camera goes to the Night frame as the night falls
        Night,        // the night is being played (Running / PegPlacement)
        Settling,     // the night ended: the wolf's climb (a loss) and the sweep landing
        PostRun,      // the night's result, over the Night frame
        Descending,   // on the way home: the camera goes down to the doors, they open
        Leaving,      // the scene is reloading (after the doors, or at once for a fast Retry)
        // #107 / #108: the barn's other pickers, opened from the barn room like the Tower.
        PegPicker,    // the camera on the pegboard: the peg picker
        WeaponPicker, // the camera on the stone pile: the main-weapon picker
        NightMap,     // the whole tower under a night sky: the moon picks the night, and held until it's full starts it (#125, #148)
        ChangingNight,// another night was picked: the tower changes to that night's floors in view, then its barn room
        // After a won night (#148): PostRun shows the result on the ladder, then these. A lost night goes from PostRun to Summary.
        WhatOpened,   // what the dawn opened flies out of the ladder's dawn rung
        RoofNews,     // the camera at the roof: tonight's stones and pegs land on the pile and the shelf
        Home,         // the camera back at the whole barn at dawn, the doors open, the wolfbots' heap
        Summary,      // the camera further back: the night's summary in the sky over the barn (#154), after a dawn and after a loss. The barn is the way in
        NewStones,    // the pig took another kind (#159): the camera steps back out to the doors, where the scene starts again with it
        Oak,          // the camera at the oak left of the barn, still under the night map's sky (#164): apples are hung and taken back
        WolfTree,     // its mirror: the camera at the wolf's tree right of the barn (#164): who he is, and tonight's guest
    }
}
