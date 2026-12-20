// Miguel Rodríguez Gallego
namespace Prototypes.StoryEngine
{
    /// <summary> The sample story, written for this demo: a ferry, a dark lighthouse, and three ways the night can end </summary>
    public static class Stories
    {
        public const string LastFerry = @"
# The Last Ferry: a short story in the demo's script language
@scene dock
The fog came in early, and the harbour lights went out one by one.
@show ines right calm
ines: Last ferry leaves when the bell rings. If the bell rings.
@show oren left worried
oren: I need to cross tonight. My sister's boat never came back.
ines: Nobody crosses with the lighthouse dark. Rocks don't care how much you need to.
? Offer to pay double -> pay
? Tell her about your sister's boat -> truth
? Ask what happened to the lighthouse -> light

: pay
~ trust -= 1
@show ines right cold
ines: Money doesn't light lamps.
=> light

: truth
~ trust += 2
@show ines right soft
ines: ...The red sail? I saw it at noon, heading for the point.
oren: Then she might still be out there.
=> light

: light
@show ines right calm
ines: The keeper took ill on Tuesday. The lamp needs oil and a steady hand, and I have only one of those.
ines: Trust between us is at {trust}, by my count. Make of that what you like.
? Offer to climb the lighthouse with her -> climb
? Insist on the ferry now -> ferry
? Take a rowing boat alone [if trust <= 0] -> alone

: climb
~ lamp = 1
@scene lighthouse
@show ines right calm
@show oren left calm
The stairs went round and round, wet with the sea's breath.
ines: Hold the light steady. Steady, I said.
@if trust >= 2 -> spark
oren: My hands are shaking.
ines: Then breathe. Again.
~ trust += 1
: spark
The wick caught. A long white beam swept the fog aside.
@show oren left happy
oren: There, past the point: a red sail!
? Signal the boat with the lamp -> signal
? Run down to the ferry -> ferry

: signal
~ ending = 1
@show ines right happy
Three long flashes, then three short. The red sail turned towards the harbour.
ines: She saw it. Whoever she is, she saw it.
oren: Her name is Lia. And she's coming home.
@end

: ferry
@scene sea
@show ines right worried
@show oren left worried
The ferry nosed into the grey, engine coughing.
@if lamp >= 1 -> lit_crossing
ines: I can't see the rocks. I can't see anything.
@if trust >= 2 -> turn_back
~ ending = 3
The hull scraped stone. They spent the night on the reef, waiting for a dawn that came late.
@end

: turn_back
~ ending = 2
oren: Turn back. She'd rather I came home than not at all.
ines: Wise. We'll try again at first light.
@end

: lit_crossing
~ ending = 1
@show ines right happy
The beam they had lit cut a path through the fog, and the ferry followed it to the point, and the red sail.
@end

: alone
@scene sea
@hide ines
@show oren left worried
~ ending = 3
The oars were stiff and the fog was thick. Somewhere a bell rang, but it was too far to row back.
@end
";
    }
}
