// Assets/Scripts/Core/Feedback.cs
// Every line the player reads after an action. Tone: a senior conservator explaining, never mocking.
using System.Collections.Generic;

namespace RL.Core
{
    public static class Feedback
    {
        static readonly Dictionary<string, string> Lines = new Dictionary<string, string>
        {
            ["placed"] = "The break lines match. Shard {shard} belongs in slot {slot}.",
            ["flagged"] = "Forgery confirmed: {tool} marks. No ancient workshop could make them. +{bounty} bounty.",
            ["stored"] = "Sent to storage. It belongs to another artifact.",
            ["stored_needed"] = "Stored. You will need it for this artifact; take it back from the storage tab.",
            ["store_fake"] = "Storing a fake lets it slip back onto the market. Flag it instead.",
            ["place_fake"] = "The shape fits, but look at the tool marks: {tool}. Workshops of this era used hand tools.",
            ["wrong_shape"] = "Shard {shard} does not match slot {slot}: compare the shape and the markings.",
            ["wrong_material"] = "Wrong material: this is {mat}, the case file says {casemat}.",
            ["wrong_style"] = "Wrong era style: this piece is style {style}, the case file says style {casestyle}.",
            ["wrong_jar"] = "Wrong era style for this jar. Check which jar is style {style}.",
            ["wrong_tool"] = "These tool marks do not match this workshop.",
            ["flag_genuine"] = "Shard {shard} is genuine. Flagging real artifacts costs credibility.",
            ["slot_full"] = "That slot is already filled.",
            ["already_resolved"] = "That shard is already resolved.",
            ["already_stored"] = "That shard is already in storage.",
            ["no_slot"] = "Choose an empty slot on the artifact first.",
            ["select_first"] = "Select a shard from the tray first.",
        };

        /// <summary>Fill {placeholders} from the given values. Unknown keys return the key itself (easy to spot in QA).</summary>
        public static string Text(string key, IDictionary<string, string> values = null)
        {
            if (!Lines.TryGetValue(key, out var line)) return key;
            if (values != null)
                foreach (var kv in values) line = line.Replace("{" + kv.Key + "}", kv.Value);
            return line;
        }

        /// <summary>One sentence per clue for the Journal, recorded the first time a clue decides a shard.</summary>
        public static string JournalEntry(Clue clue)
        {
            switch (clue)
            {
                case Clue.Tool: return "Tool marks: hand tools, casting files, potters' wheels and blowpipes leave uneven, irregular traces. Perfectly round, identical holes come from a rotary drill; fine parallel lines come from a diamond saw. Both mean a modern forgery.";
                case Clue.Material: return "Material: alabaster is pale and translucent, limestone is chalky, faience is glazed blue-green, granite is speckled. In Rome: marble is white and fine-grained, bronze green-brown, terracotta orange clay, glass see-through. A shard of the wrong material belongs to another artifact.";
                case Clue.Style: return "Era style: cartouche style A is Middle Kingdom, style B New Kingdom, style C Late Period. In Rome, style A is Augustan, B Flavian, C Severan. Same material and shape can still be the wrong era.";
                case Clue.Shape: return "Shape and markings: a slot accepts only the shard whose outline and decoration continue the break.";
                default: return "";
            }
        }
    }
}
