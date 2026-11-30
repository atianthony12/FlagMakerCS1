using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Xml;
using RealFlag.Flags;

namespace RealFlag.UI
{
    /// <summary>
    /// A placement preset of the player's (the author, 2026-11-29: "allow users to edit and save
    /// their current flag as a Preset, while not allowing them to edit the default 3 presets ...
    /// They work exactly like the mod's default presets, so the design/country isn't affected"):
    /// a name and the values a built-in preset holds (<see cref="PlacementValues"/>), nothing of a
    /// flag's design.
    /// </summary>
    public sealed class SavedPreset
    {
        public string Name;
        public PlacementValues Values;

        /// <summary>
        /// The entry's attributes this copy does not know (a later version's fields), in the
        /// file's order: written back as they were, never this copy's to throw away (Invariant 18).
        /// </summary>
        public List<KeyValuePair<string, string>> Extra = new List<KeyValuePair<string, string>>();
    }

    /// <summary>The text of Presets.xml. PURE: written and read here, the file itself in <see cref="SavedPresets"/>.</summary>
    public static class SavedPresetFile
    {
        private const string Root = "Presets";
        private const string Entry = "Preset";

        /// <summary>The attributes, in the order they are written: a field each of <see cref="PlacementValues"/>, after the name.</summary>
        private static readonly string[] Known =
        {
            "name", "hoistedFrom", "tilt", "lean", "pole", "height", "ropes", "poleBase", "polePosition", "held", "length", "proportion",
            "poleColour", "topColour", "ropeColour", "poleThickness", "poleProfile", "poleShine", "poleWear", "poleRust", "poleDirt",
            "ropeThickness", "poleFinish", "blockShape", "blockWidth", "blockHeight", "blockColour", "blockWear",
        };

        /// <summary>A name as it is kept: as a saved pattern's (no control characters, no spaces round it, 40 characters at most, no half character).</summary>
        public static string Sanitise(string name)
        {
            return SavedPatternFile.Sanitise(name);
        }

        private static string Escape(string text)
        {
            return text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
        }

        private static string F(float v)
        {
            // Round-trips exactly: a preset read back is the one written (PlacementPreset.Same).
            return v.ToString("R", CultureInfo.InvariantCulture);
        }

        private static string I(int v)
        {
            return v.ToString(CultureInfo.InvariantCulture);
        }

        private static string C(int v)
        {
            return FlagColours.Hex((uint)v & 0xFFFFFFu);
        }

        public static string Write(IEnumerable<SavedPreset> presets)
        {
            var text = new StringBuilder();
            text.Append("<?xml version=\"1.0\" encoding=\"utf-8\"?>\n");
            text.Append("<!-- Flag Maker's own placement presets: a name, how the flag is hoisted and held, its size and its whole pole.\n");
            text.Append("     Numbers in FlagMaker.xml's units (metres, degrees, 0..1); a choice by its number. -->\n");
            text.Append('<').Append(Root).Append(">\n");
            foreach (SavedPreset p in presets)
            {
                PlacementValues v = p.Values;
                string[] values =
                {
                    p.Name, I(v.HoistedFrom), F(v.Tilt), F(v.Lean), I(v.Pole), F(v.Height), I(v.Ropes), I(v.PoleBase), F(v.PolePosition),
                    I(v.Held), F(v.Length), I(v.Proportion), C(v.PoleColour), C(v.TopColour), C(v.RopeColour), F(v.PoleThickness),
                    I(v.PoleProfile), F(v.PoleShine), F(v.PoleWear), F(v.PoleRust), F(v.PoleDirt), F(v.RopeThickness), I(v.PoleFinish),
                    I(v.BlockShape), F(v.BlockWidth), F(v.BlockHeight), C(v.BlockColour), F(v.BlockWear),
                };

                text.Append("  <").Append(Entry);
                for (int i = 0; i < Known.Length; i++)
                    text.Append(' ').Append(Known[i]).Append("=\"").Append(Escape(values[i])).Append('"');
                if (p.Extra != null)
                {
                    foreach (KeyValuePair<string, string> extra in p.Extra)
                        text.Append(' ').Append(extra.Key).Append("=\"").Append(Escape(extra.Value ?? string.Empty)).Append('"');
                }

                text.Append(" />\n");
            }

            text.Append("</").Append(Root).Append(">\n");
            return text.ToString();
        }

        /// <summary>
        /// The presets in a file's text; null if it is not such a file at all. An entry that cannot
        /// be used -- no name, a name already read or one in <paramref name="taken"/> (the built-in
        /// presets'), a value that is not a number, or one <paramref name="fits"/> refuses (out of
        /// its row's range, a choice this copy does not know) -- is left out and counted: the
        /// caller keeps the file's text rather than lose it. A field missing takes
        /// <paramref name="missing"/>'s value (With pole's). Null delegates accept everything.
        /// </summary>
        public static List<SavedPreset> Read(string text, PlacementValues missing, Func<string, bool> taken, Func<PlacementValues, bool> fits,
                                             out int skipped)
        {
            skipped = 0;
            var document = new XmlDocument { XmlResolver = null };
            try
            {
                document.LoadXml(text);
            }
            catch (XmlException)
            {
                return null;
            }

            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != Root)
                return null;

            var presets = new List<SavedPreset>();
            var names = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            foreach (XmlNode node in root.ChildNodes)
            {
                var element = node as XmlElement;
                if (element == null)
                    continue;

                SavedPreset preset = element.Name == Entry ? ReadEntry(element, missing) : null;
                if (preset == null || names.ContainsKey(preset.Name) || (taken != null && taken(preset.Name)) ||
                    (fits != null && !fits(preset.Values)))
                {
                    skipped++;
                    continue;
                }

                names[preset.Name] = true;
                presets.Add(preset);
            }

            return presets;
        }

        private static SavedPreset ReadEntry(XmlElement element, PlacementValues v)
        {
            string name = Sanitise(element.GetAttribute("name"));
            if (name.Length == 0)
                return null;

            bool ok = true;
            ok &= Int(element, "hoistedFrom", ref v.HoistedFrom);
            ok &= Float(element, "tilt", ref v.Tilt);
            ok &= Float(element, "lean", ref v.Lean);
            ok &= Int(element, "pole", ref v.Pole);
            ok &= Float(element, "height", ref v.Height);
            ok &= Int(element, "ropes", ref v.Ropes);
            ok &= Int(element, "poleBase", ref v.PoleBase);
            ok &= Float(element, "polePosition", ref v.PolePosition);
            ok &= Int(element, "held", ref v.Held);
            ok &= Float(element, "length", ref v.Length);
            ok &= Int(element, "proportion", ref v.Proportion);
            ok &= Colour(element, "poleColour", ref v.PoleColour);
            ok &= Colour(element, "topColour", ref v.TopColour);
            ok &= Colour(element, "ropeColour", ref v.RopeColour);
            ok &= Float(element, "poleThickness", ref v.PoleThickness);
            ok &= Int(element, "poleProfile", ref v.PoleProfile);
            ok &= Float(element, "poleShine", ref v.PoleShine);
            ok &= Float(element, "poleWear", ref v.PoleWear);
            ok &= Float(element, "poleRust", ref v.PoleRust);
            ok &= Float(element, "poleDirt", ref v.PoleDirt);
            ok &= Float(element, "ropeThickness", ref v.RopeThickness);
            ok &= Int(element, "poleFinish", ref v.PoleFinish);
            ok &= Int(element, "blockShape", ref v.BlockShape);
            ok &= Float(element, "blockWidth", ref v.BlockWidth);
            ok &= Float(element, "blockHeight", ref v.BlockHeight);
            ok &= Colour(element, "blockColour", ref v.BlockColour);
            ok &= Float(element, "blockWear", ref v.BlockWear);
            if (!ok)
                return null;

            var preset = new SavedPreset { Name = name, Values = v };
            foreach (XmlAttribute attribute in element.Attributes)
            {
                if (Array.IndexOf(Known, attribute.Name) < 0)
                    preset.Extra.Add(new KeyValuePair<string, string>(attribute.Name, attribute.Value));
            }

            return preset;
        }

        /// <summary>The attribute's number into <paramref name="value"/>; false if it is there but not one (missing: the value stays).</summary>
        private static bool Int(XmlElement element, string name, ref int value)
        {
            if (!element.HasAttribute(name))
                return true;

            int number;
            if (!int.TryParse(element.GetAttribute(name).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
                return false;

            value = number;
            return true;
        }

        private static bool Float(XmlElement element, string name, ref float value)
        {
            if (!element.HasAttribute(name))
                return true;

            float number;
            if (!float.TryParse(element.GetAttribute(name).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out number) ||
                float.IsNaN(number) || float.IsInfinity(number))
                return false;

            value = number;
            return true;
        }

        private static bool Colour(XmlElement element, string name, ref int value)
        {
            if (!element.HasAttribute(name))
                return true;

            uint rgb;
            if (!FlagColours.TryParseHex(element.GetAttribute(name).Trim(), out rgb))
                return false;

            value = (int)rgb;
            return true;
        }
    }

    /// <summary>
    /// The player's placement presets, FlagMaker\Presets.xml beside Patterns.xml: for every city,
    /// kept when the mod is not, in no save. The Preset row's dropdown lists them after the three
    /// built-in ones (PlacementPreset); the row itself (PresetBar, in the New flag window and on the
    /// selected flag) saves, saves as and deletes them. Choosing one COPIES its values into the
    /// window's settings (New flag's or the selected flag's), so changing or deleting one never
    /// touches a flag. Main thread.
    /// </summary>
    /// <remarks>
    /// As SavedPatterns: read again when the file changes (looked at when the panel is built by
    /// FlagsPanel, when the New flag window opens in NewFlagPanel.Open, and as a Preset row's list
    /// opens in PresetBar -- never by PlacementPreset.Of, which runs every frame and offline);
    /// what this copy cannot read is copied to Presets.bad.xml before the next save writes over
    /// it, and nothing is written if that fails.
    /// </remarks>
    public static class SavedPresets
    {
        public const string FileName = "Presets.xml";
        private const string BadName = "Presets.bad";

        private static readonly List<SavedPreset> List = new List<SavedPreset>();

        private static DateTime _seenTime;
        private static long _seenLength = -1;
        private static bool _read, _unreadParts, _warnedRead;

        /// <summary>The last look at the file could not read it (open in an editor, say): the list is not the file's, so nothing is written over it (<see cref="ReadBeforeWriting"/>).</summary>
        private static bool _readFailed;

        /// <summary>Goes up whenever the list changes.</summary>
        public static int Version { get; private set; }

        /// <summary>The player's presets, in the file's order, the newest last. Not to be changed.</summary>
        public static IList<SavedPreset> All
        {
            get { return List; }
        }

        /// <summary>FlagMaker\Presets.xml.</summary>
        public static string FilePath
        {
            get { return Path.Combine(Path.GetDirectoryName(FlagImageFolder.FolderPath), FileName); }
        }

        public static SavedPreset Find(string name)
        {
            foreach (SavedPreset p in List)
            {
                if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))
                    return p;
            }

            return null;
        }

        public static int IndexOf(string name)
        {
            for (int i = 0; i < List.Count; i++)
            {
                if (string.Equals(List[i].Name, name, StringComparison.OrdinalIgnoreCase))
                    return i;
            }

            return -1;
        }

        /// <summary>The file again if it changed since it was last read (or written); cheap otherwise.</summary>
        public static void Refresh()
        {
            try
            {
                var file = new FileInfo(FilePath);
                if (!file.Exists)
                {
                    bool had = List.Count > 0;
                    List.Clear();
                    _read = true;
                    _readFailed = false;
                    _unreadParts = false;
                    _seenLength = -1;
                    if (had)
                        Version++;
                    return;
                }

                if (_read && file.Length == _seenLength && file.LastWriteTimeUtc == _seenTime)
                {
                    _readFailed = false;
                    return;
                }

                string text = File.ReadAllText(file.FullName);
                _read = true;
                _seenLength = file.Length;
                _seenTime = file.LastWriteTimeUtc;

                int skipped = 0;
                List<SavedPreset> presets = text.Trim().Length == 0
                    ? new List<SavedPreset>()
                    : SavedPresetFile.Read(text, PlacementPreset.Presets[PlacementPreset.Default], PlacementPreset.IsBuiltInName,
                                           PlacementPreset.Fits, out skipped);
                _readFailed = false;
                List.Clear();
                if (presets == null)
                {
                    _unreadParts = true;
                    Log.Warn("presets: " + FileName + " cannot be read; none shown. The next save keeps it as " + BadName + ".xml");
                }
                else
                {
                    List.AddRange(presets);
                    _unreadParts = skipped > 0;
                    Log.Msg("presets: " + List.Count + " preset(s) of the player's read from " + FileName +
                            (skipped > 0 ? "; " + skipped + " left out (the next save keeps the file as " + BadName + ".xml)" : ""));
                }

                Version++;
                _warnedRead = false;
            }
            catch (Exception e)
            {
                // Not read (open in an editor, say): as it was, and tried again at the next look --
                // read again then, even if it looks unchanged (a throw after the read). Nothing is
                // written over it meanwhile (ReadBeforeWriting).
                if (!_warnedRead)
                    Log.Warn("presets: could not read " + FileName + ": " + e.Message);
                _warnedRead = true;
                _read = false;
                _readFailed = true;
            }
        }

        /// <summary>
        /// The file as it is now, not as it was at the last look (as SavedPatterns'); false, said,
        /// if it could not be read just now: the list in memory is not what is in it, so writing it
        /// would lose the presets there (a file that reads but is not a presets file is another
        /// case: kept as Presets.bad.xml by Commit).
        /// </summary>
        private static bool ReadBeforeWriting()
        {
            Refresh();
            if (!_readFailed)
                return true;

            Log.Warn("presets: " + FileName + " could not be read just now, so it is not written over");
            return false;
        }

        /// <summary>Keeps a preset under its name, in the place of one by that name. False if the file could not be read or written: nothing changed.</summary>
        public static bool Store(SavedPreset preset)
        {
            if (!ReadBeforeWriting())
                return false;

            var list = new List<SavedPreset>(List);
            int at = list.FindIndex(p => string.Equals(p.Name, preset.Name, StringComparison.OrdinalIgnoreCase));
            if (at >= 0)
                list[at] = preset;
            else
                list.Add(preset);

            if (!Commit(list))
                return false;

            Log.Msg("presets: '" + preset.Name + "' " + (at >= 0 ? "updated" : "saved") + " (" + PlacementPreset.Describe(preset.Values) + ")");
            return true;
        }

        public static bool Delete(string name)
        {
            if (!ReadBeforeWriting()) // as Store
                return false;

            var list = new List<SavedPreset>(List);
            int removed = list.RemoveAll(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
            if (removed == 0 || !Commit(list))
                return false;

            Log.Msg("presets: '" + name + "' deleted");
            return true;
        }

        private static bool Commit(List<SavedPreset> list)
        {
            string path = FilePath, temp = path + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));

                // The new file first: a save that cannot be written keeps no copy of the old one.
                File.WriteAllText(temp, SavedPresetFile.Write(list), new UTF8Encoding(false));

                if (_unreadParts && File.Exists(path))
                {
                    string kept = KeepPath(path);
                    File.Copy(path, kept, false);
                    Log.Warn("presets: what could not be read of " + FileName + " is kept in " + Path.GetFileName(kept));
                }

                if (!File.Exists(path))
                {
                    File.Move(temp, path);
                }
                else
                {
                    // As SettingsXml: replaced whole; where File.Replace does not work, copied over.
                    try
                    {
                        File.Replace(temp, path, null);
                    }
                    catch (Exception e) when (e is IOException || e is PlatformNotSupportedException || e is UnauthorizedAccessException)
                    {
                        File.Copy(temp, path, true);
                        File.Delete(temp);
                    }
                }

                var file = new FileInfo(path);
                _seenLength = file.Length;
                _seenTime = file.LastWriteTimeUtc;
                _read = true;
                _readFailed = false;
                _unreadParts = false;
                List.Clear();
                List.AddRange(list);
                Version++;
                return true;
            }
            catch (Exception e)
            {
                // The file as it was stays; its unfinished copy goes.
                try
                {
                    if (File.Exists(temp))
                        File.Delete(temp);
                }
                catch (Exception)
                {
                }

                Log.Error("presets: could not write " + FileName, e);
                return false;
            }
        }

        /// <summary>Presets.bad.xml, or the first number free after it: an older one is never written over.</summary>
        private static string KeepPath(string path)
        {
            string folder = Path.GetDirectoryName(path);
            string kept = Path.Combine(folder, BadName + ".xml");
            for (int i = 2; File.Exists(kept); i++)
                kept = Path.Combine(folder, BadName + i.ToString(CultureInfo.InvariantCulture) + ".xml");

            return kept;
        }

        /// <summary>For the offline test (test-settings.ps1): the list as if read from a file, the file untouched.</summary>
        public static void SetForTest(List<SavedPreset> presets)
        {
            List.Clear();
            if (presets != null)
                List.AddRange(presets);
            Version++;
        }
    }
}
