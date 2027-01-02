using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Piglings.Meta
{
    public enum ProfileReadResult
    {
        Ok,
        Corrupt,          // not JSON, or not the shape this build writes (wrong types, negative counts, empty ids…)
        UnknownVersion,   // valid JSON, but no version or one this build doesn't know (e.g. a save from a newer build)
    }

    /// <summary>
    /// The save format, version 1:
    /// <code>
    /// {
    ///   "version": 1,
    ///   "weapons": { "stone":         { "directHits": 137 } },
    ///   "robots":  { "wolfbot_basic": { "ballKnocks": 412, "knockedByBall": 300, "dropped": 950, "swept": 210 } },
    ///   "pegs":    { "peg_bomb":      { "knocks": 12, "triggers": [9, 2, 0] } },
    ///   "campaign": { "night": 1, "dawns": { "night_01": 3 }, "startInNight": false },
    ///   "tower":   ["slice_barn", "slice_wood", "slice_barn"],
    ///   "shelf":   ["peg_bouncy", "peg_bomb"],
    ///   "seenPegs": ["peg_bomb"],
    ///   "records": { "bestThrow": 620, "longestChain": 9, "deepestChain": 3, "bestNightScore": 4100, "mostWolves": 94 },
    ///   "debug":   { "origin": "scenario Scenario_Night3" }
    /// }
    /// ("lastNights" — #154, how each night went the last time: { "night_01": { "won": true, "stonesLeft": 8, "hour": 5, "stones": [3, 5, 4, 6, 6] } } —
    /// is written once there is one; a save without it has nothing to compare with.)
    /// ("debug" — M11.T3, written only when the save came from the debug panel — is one more of those additions.)
    /// ("shelf" — #107, the peg types picked for the night — and "seenPegs" are two more; a save without them gets
    /// the default pick, and its unlocked types show as new once.)
    /// ("oak" — #164, the abilities hung, in order — is written once something hangs; the apples are counted from the dawns, so a save without it
    /// has them all to spend. The one part that is read kindly: a broken list is an empty oak, never a lost save. "debug" may hold "apples".
    /// "seenApples": how many of them the player has seen come to the basket.)
    /// ("wolfTree" — #164: { "before": { "wolfbot_basic": 900 }, "guests": { "night_splitter": ["wolfbot_basic"] } } — which of the counted falls don't
    /// count for the tree, and who was invited to which night. Written once a save has met the tree; one without it gets its start then
    /// (WolfTree.Begin). Read as kindly as the oak.)
    /// ("tipsOff" — #162, true once the TIPS sign was turned off; without it they are on.)
    /// ("sound" — #182, how loud, 0..100: { "all": 80, "music": 50 }, only when one isn't full; "musicAt": where the night's music goes on after a
    /// fast Retry, gone once it is used. Both read kindly, like the oak.)
    /// ("lessons" — #190, the save had its start on the onboarding; "again" while it is being played once more, "keptSlices" and
    /// "keptShelfPlace" what it had before the order changed.)
    /// ("learned" — #181, the ways on the player has taken himself, by Ways' ids; written once there is one, read as kindly as the oak.)
    /// ("weapon" — #149, the id of the weapon picked — is another; a save without it throws the campaign's own.)
    /// ("pegs", "triggers", "campaign", "tower" (R3; the per-night "towers" before it is ignored), and M10.E's "dropped", "swept", "startInNight" and "records" came later, inside
    /// version 1: an older build reads the file fine and ignores them — but would drop them if it then saved.)
    /// </code>
    /// One object per id (not a bare number), so a later field (feats…) is an addition, not a new version.
    /// Reading is strict about what it does read — anything our writer can't produce means the file was damaged or
    /// edited, and is reported (the caller backs it up and starts over), never half-loaded. Unknown fields are ignored
    /// and missing ones read as 0, so adding a field later stays readable both ways.
    ///
    /// Parsed with Newtonsoft's JObject (no reflection, so it's IL2CPP/AOT-safe) and checked by hand.
    /// </summary>
    public static class ProfileJson
    {
        private static readonly JsonLoadSettings Strict = new JsonLoadSettings
        {
            // Two "stone" entries can't come from our writer, and silently keeping one of them would lose hits.
            DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error,
            CommentHandling = CommentHandling.Ignore,
        };

        public static string Write(PlayerProfile profile)
        {
            var weapons = new JObject();
            foreach (var w in profile.Weapons)
                weapons[w.Key] = new JObject { ["directHits"] = w.Value.DirectHits };

            var robots = new JObject();
            foreach (var r in profile.Robots)
                robots[r.Key] = new JObject
                {
                    ["ballKnocks"] = r.Value.BallKnocks, ["knockedByBall"] = r.Value.KnockedByBall, ["dropped"] = r.Value.Dropped,
                    ["swept"] = r.Value.Swept,
                };

            var pegs = new JObject();
            foreach (var p in profile.Pegs)
                pegs[p.Key] = new JObject { ["knocks"] = p.Value.Knocks, ["triggers"] = new JArray(p.Value.Triggers) };

            var dawns = new JObject();
            foreach (var d in profile.Dawns) dawns[d.Key] = d.Value;


            var root = new JObject
            {
                ["version"] = PlayerProfile.CurrentVersion,
                ["weapons"] = weapons,
                ["robots"] = robots,
                ["pegs"] = pegs,
                ["campaign"] = new JObject { ["night"] = profile.CurrentNight, ["nightId"] = profile.CurrentNightId, ["dawns"] = dawns, ["startInNight"] = profile.StartInNight },
                ["tower"] = new JArray(profile.Tower),
                ["shelf"] = new JArray(profile.Shelf),
                ["seenPegs"] = new JArray(profile.SeenPegs),
                ["records"] = new JObject
                {
                    ["bestThrow"] = profile.Records.BestThrow, ["longestChain"] = profile.Records.LongestChain,
                    ["deepestChain"] = profile.Records.DeepestChain, ["bestNightScore"] = profile.Records.BestNightScore,
                    ["mostWolves"] = profile.Records.MostWolves,
                },
            };
            if (profile.LastNights.Count > 0)
            {
                var nights = new JObject();
                foreach (var n in profile.LastNights)
                    nights[n.Key] = new JObject { ["won"] = n.Value.Won, ["stonesLeft"] = n.Value.StonesLeft, ["hour"] = n.Value.Hour, ["stones"] = new JArray(n.Value.Stones) };
                root["lastNights"] = nights;
            }
            if (!string.IsNullOrEmpty(profile.EquippedWeapon)) root["weapon"] = profile.EquippedWeapon;
            if (profile.SeenApples > 0) root["seenApples"] = profile.SeenApples;
            if (profile.Oak.Count > 0) root["oak"] = new JArray(profile.Oak);
            if (profile.Wolf.Begun)
            {
                var before = new JObject();
                foreach (var b in profile.Wolf.Before) before[b.Key] = b.Value;
                var guests = new JObject();
                foreach (var g in profile.Wolf.Guests) guests[g.Key] = new JArray(g.Value);
                root["wolfTree"] = new JObject { ["before"] = before, ["guests"] = guests };
            }
            if (profile.TipsOff) root["tipsOff"] = true;
            if (profile.SoundLevel != 100 || profile.MusicLevel != 100)
                root["sound"] = new JObject { ["all"] = profile.SoundLevel, ["music"] = profile.MusicLevel };
            if (profile.MusicMilliseconds > 0)
                root["musicAt"] = new JObject { ["pass"] = profile.MusicPass, ["ms"] = profile.MusicMilliseconds };
            if (profile.Learned.Count > 0) root["learned"] = new JArray(profile.Learned);
            if (profile.LessonsBegun)
            {
                var lessons = new JObject { ["again"] = profile.LessonsAgain };
                if (profile.KeptSlices.Count > 0) lessons["keptSlices"] = new JArray(profile.KeptSlices);
                if (profile.KeptShelfPlace) lessons["keptShelfPlace"] = true;
                root["lessons"] = lessons;
            }
            var note = new JObject();
            if (!string.IsNullOrEmpty(profile.Origin)) note["origin"] = profile.Origin;
            if (profile.GiftApples > 0) note["apples"] = profile.GiftApples;
            if (note.Count > 0) root["debug"] = note;
            return root.ToString(Formatting.Indented);
        }

        /// <summary>
        /// Reads a save. Ok → profile is the save. Anything else → profile is null and problem says why (for the log).
        /// </summary>
        public static ProfileReadResult Read(string text, out PlayerProfile profile, out string problem)
        {
            profile = null;
            problem = null;
            if (string.IsNullOrWhiteSpace(text)) { problem = "the file is empty"; return ProfileReadResult.Corrupt; }

            JObject root;
            try { root = JObject.Parse(text, Strict); }
            catch (JsonException e) { problem = "not valid JSON: " + e.Message; return ProfileReadResult.Corrupt; }

            var versionToken = root["version"];
            if (versionToken == null) { problem = "no version field"; return ProfileReadResult.UnknownVersion; }
            if (!TryCount(versionToken, out int version)) { problem = "the version isn't a whole number"; return ProfileReadResult.Corrupt; }
            if (version != PlayerProfile.CurrentVersion)
            {
                // Older versions would be migrated here; there are none yet. Newer = a save from a newer build.
                problem = $"version {version}, this build reads version {PlayerProfile.CurrentVersion}";
                return ProfileReadResult.UnknownVersion;
            }

            var result = new PlayerProfile();
            if (!ReadSection(root, "weapons", out var weapons, ref problem)) return ProfileReadResult.Corrupt;
            if (weapons != null)
                foreach (var entry in weapons.Properties())
                {
                    if (!ReadEntry(entry, out var fields, ref problem)) return ProfileReadResult.Corrupt;
                    var w = result.Weapon(entry.Name);
                    if (!ReadField(fields, entry.Name, "directHits", ref w.DirectHits, ref problem)) return ProfileReadResult.Corrupt;
                }

            if (!ReadSection(root, "robots", out var robots, ref problem)) return ProfileReadResult.Corrupt;
            if (robots != null)
                foreach (var entry in robots.Properties())
                {
                    if (!ReadEntry(entry, out var fields, ref problem)) return ProfileReadResult.Corrupt;
                    var r = result.Robot(entry.Name);
                    if (!ReadField(fields, entry.Name, "ballKnocks", ref r.BallKnocks, ref problem)) return ProfileReadResult.Corrupt;
                    if (!ReadField(fields, entry.Name, "knockedByBall", ref r.KnockedByBall, ref problem)) return ProfileReadResult.Corrupt;
                    if (!ReadField(fields, entry.Name, "dropped", ref r.Dropped, ref problem)) return ProfileReadResult.Corrupt;
                    if (!ReadField(fields, entry.Name, "swept", ref r.Swept, ref problem)) return ProfileReadResult.Corrupt;
                }

            if (!ReadSection(root, "pegs", out var pegs, ref problem)) return ProfileReadResult.Corrupt;
            if (pegs != null)
                foreach (var entry in pegs.Properties())
                {
                    if (!ReadEntry(entry, out var fields, ref problem)) return ProfileReadResult.Corrupt;
                    var p = result.Peg(entry.Name);
                    if (!ReadField(fields, entry.Name, "knocks", ref p.Knocks, ref problem)) return ProfileReadResult.Corrupt;
                    if (!ReadCounts(fields, entry.Name, "triggers", p.Triggers, ref problem)) return ProfileReadResult.Corrupt;
                }

            if (!ReadSection(root, "campaign", out var campaign, ref problem)) return ProfileReadResult.Corrupt;
            if (campaign != null)
            {
                if (!ReadField(campaign, "campaign", "night", ref result.CurrentNight, ref problem)) return ProfileReadResult.Corrupt;
                var nightId = campaign["nightId"];   // #135: missing in an older save
                if (nightId != null && nightId.Type != JTokenType.String) { problem = "campaign.nightId isn't text"; return ProfileReadResult.Corrupt; }
                if (nightId != null) result.CurrentNightId = (string)nightId;
                if (!ReadFlag(campaign, "campaign", "startInNight", ref result.StartInNight, ref problem)) return ProfileReadResult.Corrupt;
                if (!ReadSection(campaign, "dawns", out var dawns, ref problem)) return ProfileReadResult.Corrupt;
                if (dawns != null)
                    foreach (var entry in dawns.Properties())
                    {
                        if (entry.Name.Length == 0) { problem = "a dawn entry has an empty night id"; return ProfileReadResult.Corrupt; }
                        if (!TryCount(entry.Value, out int n)) { problem = $"dawns.{entry.Name} isn't a whole number from 0 up"; return ProfileReadResult.Corrupt; }
                        result.Dawns[entry.Name] = n;
                    }
            }

            // R3: one tower for the campaign. The old per-night "towers" section is no longer read (ignored like any unknown
            // field), so an older save starts with no tower choice.
            if (!ReadIds(root, "tower", result.Tower, ref problem)) return ProfileReadResult.Corrupt;
            // #107: missing in an older save = never picked (the default pick, CampaignPlan.ShelfFor).
            if (!ReadIds(root, "shelf", result.Shelf, ref problem)) return ProfileReadResult.Corrupt;
            if (!ReadIds(root, "seenPegs", result.SeenPegs, ref problem)) return ProfileReadResult.Corrupt;

            // #164: taking everything back is free, so a list we can't read costs a minute; refusing the whole save for it would cost it all.
            if (root["oak"] is JArray oak)
                foreach (var item in oak)
                    if (item.Type == JTokenType.String && ((string)item).Length > 0 && !result.Oak.Contains((string)item)) result.Oak.Add((string)item);

            // Only which apples come down again: read as kindly as the oak.
            if (root["seenApples"] != null && TryCount(root["seenApples"], out int seenApples)) result.SeenApples = seenApples;
            // #164: never worth a lost save either. Not there or not an object = a save from before the tree: it gets its start again.
            if (root["wolfTree"] is JObject wolf)
            {
                result.Wolf.Begun = true;
                if (wolf["before"] is JObject before)
                    foreach (var entry in before.Properties())
                        if (entry.Name.Length > 0 && TryCount(entry.Value, out int n) && n > 0) result.Wolf.Before[entry.Name] = n;
                if (wolf["guests"] is JObject guests)
                    foreach (var entry in guests.Properties())
                    {
                        if (entry.Name.Length == 0 || !(entry.Value is JArray list)) continue;
                        var ids = new System.Collections.Generic.List<string>();
                        foreach (var item in list)
                            if (item.Type == JTokenType.String && ((string)item).Length > 0 && !ids.Contains((string)item)) ids.Add((string)item);
                        if (ids.Count > 0) result.Wolf.Guests[entry.Name] = ids;
                    }
            }
            // #162: a switch, never worth a lost save. Anything but true = the tags are on.
            result.TipsOff = root["tipsOff"] is JValue tips && tips.Type == JTokenType.Boolean && (bool)tips;
            // #181: the worst a broken list does is show a small tag once more.
            // #190: missing = a save from before the lessons; it gets its start once, at load (Lessons.Begin). Read as kindly as the oak.
            if (root["lessons"] is JObject lessons)
            {
                result.LessonsBegun = true;
                result.LessonsAgain = lessons["again"] is JValue again && again.Type == JTokenType.Boolean && (bool)again;
                result.KeptShelfPlace = lessons["keptShelfPlace"] is JValue place && place.Type == JTokenType.Boolean && (bool)place;
                if (lessons["keptSlices"] is JArray kept)
                    foreach (var item in kept)
                        if (item.Type == JTokenType.String && ((string)item).Length > 0) result.KeptSlices.Add((string)item);
            }
            if (root["learned"] is JArray learned)
                foreach (var item in learned)
                    if (item.Type == JTokenType.String && ((string)item).Length > 0) result.Learned.Add((string)item);

            // #182: how loud, and where the music was: never worth a lost save. What can't be read is full, and from the start.
            if (root["sound"] is JObject sound)
            {
                if (sound["all"] != null && TryCount(sound["all"], out int all)) result.SoundLevel = Math.Min(100, all);
                if (sound["music"] != null && TryCount(sound["music"], out int music)) result.MusicLevel = Math.Min(100, music);
            }
            if (root["musicAt"] is JObject at && at["pass"] != null && at["ms"] != null && TryCount(at["pass"], out int pass) && TryCount(at["ms"], out int ms))
            {
                result.MusicPass = pass;
                result.MusicMilliseconds = ms;
            }

            var weaponToken = root["weapon"];
            if (weaponToken != null && weaponToken.Type != JTokenType.String) { problem = "weapon isn't text"; return ProfileReadResult.Corrupt; }
            if (weaponToken != null) result.EquippedWeapon = (string)weaponToken;

            if (!ReadSection(root, "records", out var records, ref problem)) return ProfileReadResult.Corrupt;
            if (records != null)
            {
                var rec = result.Records;
                if (!ReadField(records, "records", "bestThrow", ref rec.BestThrow, ref problem)) return ProfileReadResult.Corrupt;
                if (!ReadField(records, "records", "longestChain", ref rec.LongestChain, ref problem)) return ProfileReadResult.Corrupt;
                if (!ReadField(records, "records", "deepestChain", ref rec.DeepestChain, ref problem)) return ProfileReadResult.Corrupt;
                if (!ReadField(records, "records", "bestNightScore", ref rec.BestNightScore, ref problem)) return ProfileReadResult.Corrupt;
                if (!ReadField(records, "records", "mostWolves", ref rec.MostWolves, ref problem)) return ProfileReadResult.Corrupt;
            }

            if (!ReadSection(root, "lastNights", out var lastNights, ref problem)) return ProfileReadResult.Corrupt;
            if (lastNights != null)
                foreach (var entry in lastNights.Properties())
                {
                    if (!ReadEntry(entry, out var fields, ref problem)) return ProfileReadResult.Corrupt;
                    var last = new LastNight();
                    if (!ReadFlag(fields, entry.Name, "won", ref last.Won, ref problem)) return ProfileReadResult.Corrupt;
                    if (!ReadField(fields, entry.Name, "stonesLeft", ref last.StonesLeft, ref problem)) return ProfileReadResult.Corrupt;
                    if (!ReadField(fields, entry.Name, "hour", ref last.Hour, ref problem)) return ProfileReadResult.Corrupt;
                    if (!ReadCounts(fields, entry.Name, "stones", last.Stones, ref problem)) return ProfileReadResult.Corrupt;
                    result.LastNights[entry.Name] = last;
                }

            if (!ReadSection(root, "debug", out var debug, ref problem)) return ProfileReadResult.Corrupt;
            if (debug != null)
            {
                var origin = debug["origin"];
                if (origin != null && origin.Type != JTokenType.String) { problem = "debug.origin isn't text"; return ProfileReadResult.Corrupt; }
                if (origin != null) result.Origin = (string)origin;
                var gift = debug["apples"];
                if (gift != null && TryCount(gift, out int apples)) result.GiftApples = apples;
            }

            profile = result;
            return ProfileReadResult.Ok;
        }

        /// <summary>
        /// A separate copy of a profile (the post-run's "before tonight", taken when the scene loads). Through the format
        /// itself, so a field added to the save is copied too — no second list of fields to keep in step.
        /// </summary>
        public static PlayerProfile Copy(PlayerProfile profile)
        {
            if (profile == null) return new PlayerProfile();
            return Read(Write(profile), out var copy, out _) == ProfileReadResult.Ok ? copy : new PlayerProfile();
        }

        // A missing section is fine (nothing banked there yet); one that isn't an object is not.
        private static bool ReadSection(JObject root, string name, out JObject section, ref string problem)
        {
            section = null;
            var token = root[name];
            if (token == null || token.Type == JTokenType.Null) return true;
            section = token as JObject;
            if (section == null) problem = $"\"{name}\" isn't an object";
            return section != null;
        }

        private static bool ReadEntry(JProperty entry, out JObject fields, ref string problem)
        {
            fields = entry.Value as JObject;
            if (entry.Name.Length == 0) { problem = "an entry has an empty id"; return false; }
            if (fields == null) { problem = $"\"{entry.Name}\" isn't an object"; return false; }
            return true;
        }

        // Missing = 0. Present = a whole number from 0 to int.MaxValue, or the file is corrupt.
        private static bool ReadField(JObject fields, string id, string name, ref int value, ref string problem)
        {
            var token = fields[name];
            if (token == null) return true;
            if (TryCount(token, out value)) return true;
            problem = $"{id}.{name} isn't a whole number from 0 up ({token.ToString(Formatting.None)})";
            return false;
        }

        // Missing = false. Present = true or false, or the file is corrupt.
        private static bool ReadFlag(JObject fields, string id, string name, ref bool value, ref string problem)
        {
            var token = fields[name];
            if (token == null) return true;
            if (token.Type == JTokenType.Boolean) { value = (bool)token; return true; }
            problem = $"{id}.{name} isn't true or false ({token.ToString(Formatting.None)})";
            return false;
        }

        // Missing = empty. Present = a list of whole numbers from 0 up, or the file is corrupt.
        private static bool ReadCounts(JObject fields, string id, string name, System.Collections.Generic.List<int> into, ref string problem)
        {
            var token = fields[name];
            if (token == null) return true;
            if (!(token is JArray array)) { problem = $"{id}.{name} isn't a list"; return false; }
            foreach (var item in array)
            {
                if (!TryCount(item, out int n)) { problem = $"{id}.{name} has an entry that isn't a whole number from 0 up"; return false; }
                into.Add(n);
            }
            return true;
        }

        // Missing = empty. Present = a list of ids (non-empty texts), or the file is corrupt.
        private static bool ReadIds(JObject root, string name, System.Collections.Generic.List<string> into, ref string problem)
        {
            var token = root[name];
            if (token == null || token.Type == JTokenType.Null) return true;
            if (!(token is JArray array)) { problem = $"{name} isn't a list"; return false; }
            foreach (var item in array)
            {
                if (item.Type != JTokenType.String || ((string)item).Length == 0) { problem = $"{name} has an entry that isn't an id"; return false; }
                into.Add((string)item);
            }
            return true;
        }

        private static bool TryCount(JToken token, out int value)
        {
            value = 0;
            // An Integer token holds a long, or a BigInteger when it doesn't fit one; 3.0 or "3" aren't Integer tokens.
            if (token.Type != JTokenType.Integer || !(((JValue)token).Value is long n)) return false;
            if (n < 0 || n > int.MaxValue) return false;
            value = (int)n;
            return true;
        }
    }
}
