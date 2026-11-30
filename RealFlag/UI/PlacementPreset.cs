using System;
using System.Collections.Generic;
using System.Globalization;
using RealFlag.Flags;

namespace RealFlag.UI
{
    /// <summary>
    /// What a placement preset sets of the new flag: how it is hoisted, what holds it, its size,
    /// and its whole pole as the New flag window's Flagpole popup holds it -- style, height, ropes,
    /// base, position, finish, profile, colours, shine, thickness, wear, the block (2026-11-26).
    /// Never the flag's own design (country, pattern, colours, picture, cut, wear and tears,
    /// motion, waviness, darkness). PURE.
    /// </summary>
    public struct PlacementValues
    {
        public int HoistedFrom;
        public float Tilt, Lean;
        public int Pole;
        public float Height;
        public int Ropes, PoleBase;
        public float PolePosition;
        public int Held;

        /// <summary>The flag's size as the Width and Height rows keep it (FlagSize): its length and its proportion (hoist / length x 1000).</summary>
        public float Length;
        public int Proportion;

        /// <summary>The pole's look, as the Flagpole popup's rows (Settings.NewPoleColour ... NewBlockWear): colours sRGB, the rest in the settings' own units.</summary>
        public int PoleColour, TopColour, RopeColour;
        public float PoleThickness;
        public int PoleProfile;
        public float PoleShine, PoleWear, PoleRust, PoleDirt, RopeThickness;
        public int PoleFinish;

        /// <summary>The concrete block, drawn only with a Block base: its shape, width and height (m), colour and wear.</summary>
        public int BlockShape;
        public float BlockWidth, BlockHeight;
        public int BlockColour;
        public float BlockWear;
    }

    /// <summary>
    /// The New flag window's placement presets (the author, 2026-11-19: "Presets for flag
    /// orientation, like flags on buildings ... Default ... Wall Flag ... easier for users to make
    /// flags that go on building walls. So flagpole should be very small, rotation maybe 45deg. A
    /// third option would be those banners" -- a photo of tall banners, each on its own pole, hung
    /// from a short arm at its top, their bottoms free): Default, Wall flag, Banner -- or Custom,
    /// whatever else the settings they write are. As the Quality preset (QualityPreset): it holds
    /// nothing of its own, Settings.NewPreset is DERIVED from the settings (<see cref="Sync"/>,
    /// every frame) and choosing one writes them (<see cref="Apply"/>). Nothing of it is in a
    /// flag's spec or a save; the New flag window's settings are not undone (FlagUndo).
    /// 2026-11-26 (the author: "When a preset is selected, the preset should also apply flagpole
    /// styles, etc. the purpose of presets is to make it easy for the user to just plop a flag
    /// without customizing. Also, 'With a pole' should be the default selected value"): a preset
    /// writes the whole pole too, its look the defaults' in all three; a fresh install, every
    /// setting at its default, shows With pole (test-settings.ps1 proves it).
    /// 2026-11-29 (the author: "allow users to edit and save their current flag as a Preset, while
    /// not allowing them to edit the default 3 presets"): the player's own presets too
    /// (SavedPresets, FlagMaker\Presets.xml), after the three and before Custom, the value
    /// <see cref="UserBase"/> + their place in that list. The three stay as they are, here.
    /// </summary>
    public static class PlacementPreset
    {
        public const int Default = 0;
        public const int Wall = 1;
        public const int Banner = 2;

        /// <summary>
        /// No preset: what <see cref="Of"/> answers for values no preset holds. No entry of the
        /// dropdown since 2026-11-30 (the author: "There's no need for the user to be able to select
        /// Custom"): the row shows "(unsaved preset)" or "X (not saved)" instead (<see cref="Shown"/>).
        /// </summary>
        public const int Custom = 3;

        /// <summary>The player's presets' values: UserBase + their place in SavedPresets.All (never in a file: NewPreset is transient).</summary>
        public const int UserBase = 100;

        /// <summary>The built-in presets (2026-11-25; the author: "it's best if we do a dropdown instead" of the icon buttons of 11-24).</summary>
        public static readonly int[] Values = { Default, Wall, Banner };

        /// <summary>Their names: "With pole", "Hanging on wall", "Banner".</summary>
        public static readonly string[] NameKeys = { "Preset.Default", "Preset.Wall", "Preset.Banner" };

        /// <summary>The dropdown's entries now: the three, then the player's (SavedPresets).</summary>
        public static int[] ChoiceValues()
        {
            IList<SavedPreset> own = SavedPresets.All;
            var values = new int[Presets.Length + own.Count];
            for (int i = 0; i < Presets.Length; i++)
                values[i] = i;
            for (int i = 0; i < own.Count; i++)
                values[Presets.Length + i] = UserBase + i;
            return values;
        }

        /// <summary>The player's preset a value stands for, or null (a built-in one, none, or one no longer in the list).</summary>
        public static SavedPreset Own(int preset)
        {
            int at = preset - UserBase;
            IList<SavedPreset> own = SavedPresets.All;
            return at >= 0 && at < own.Count ? own[at] : null;
        }

        /// <summary>A built-in preset's value (0 .. 2).</summary>
        public static bool IsBuiltIn(int preset)
        {
            return preset >= Default && preset < Presets.Length;
        }

        /// <summary>A preset's name in the game's language (the player's: as they named it); none: "(unsaved preset)".</summary>
        public static string Name(int preset)
        {
            if (IsBuiltIn(preset))
                return Localization.Get(NameKeys[preset]);

            SavedPreset own = Own(preset);
            return own != null ? own.Name : Localization.Get("Preset.Unsaved");
        }

        /// <summary>A preset's values, false for none (or one of the player's no longer in the list).</summary>
        public static bool TryValues(int preset, out PlacementValues values)
        {
            if (IsBuiltIn(preset))
            {
                values = Presets[preset];
                return true;
            }

            SavedPreset own = Own(preset);
            values = own != null ? own.Values : default(PlacementValues);
            return own != null;
        }

        /// <summary>
        /// A name the player may not give a preset of theirs: a built-in one's in ANY language the
        /// mod has a file for (Localization.InEveryLanguage) or the log's English, whatever the case --
        /// so a preset named in one language never clashes with a built-in one after the language
        /// changes (it would be left out of the list at the next read). Asked when a name is
        /// entered and when Presets.xml is read; the languages are read once.
        /// </summary>
        public static bool IsBuiltInName(string name)
        {
            if (string.IsNullOrEmpty(name))
                return false;

            for (int i = 0; i < NameKeys.Length; i++)
            {
                if (string.Equals(name, Localization.Get(NameKeys[i]), StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(name, LogName(i), StringComparison.OrdinalIgnoreCase))
                    return true;

                foreach (string text in Localization.InEveryLanguage(NameKeys[i]))
                {
                    if (string.Equals(name, text, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Every value within what its row in the New flag window allows (SettingsCatalog: a
        /// slider's range, a choice this copy knows, the holds' bits): a preset read from
        /// Presets.xml that does not fit is left out, never pulled in (Invariant 18: kept in
        /// Presets.bad.xml). A setting with no row is taken as it is.
        /// </summary>
        public static bool Fits(PlacementValues v)
        {
            return SettingsCatalog.Fits(Settings.NewHoistedFrom, v.HoistedFrom) && SettingsCatalog.Fits(Settings.NewTilt, v.Tilt) &&
                   SettingsCatalog.Fits(Settings.NewLean, v.Lean) && SettingsCatalog.Fits(Settings.NewPole, v.Pole) &&
                   SettingsCatalog.Fits(Settings.NewHeight, v.Height) && SettingsCatalog.Fits(Settings.NewRopes, v.Ropes) &&
                   SettingsCatalog.Fits(Settings.NewPoleBase, v.PoleBase) && SettingsCatalog.Fits(Settings.NewPolePosition, v.PolePosition) &&
                   SettingsCatalog.Fits(Settings.NewHeld, v.Held) && SettingsCatalog.Fits(Settings.NewLength, v.Length) &&
                   SettingsCatalog.Fits(Settings.NewProportion, v.Proportion) &&
                   SettingsCatalog.Fits(Settings.NewPoleThickness, v.PoleThickness) && SettingsCatalog.Fits(Settings.NewPoleProfile, v.PoleProfile) &&
                   SettingsCatalog.Fits(Settings.NewPoleShine, v.PoleShine) && SettingsCatalog.Fits(Settings.NewPoleWear, v.PoleWear) &&
                   SettingsCatalog.Fits(Settings.NewPoleRust, v.PoleRust) && SettingsCatalog.Fits(Settings.NewPoleDirt, v.PoleDirt) &&
                   SettingsCatalog.Fits(Settings.NewRopeThickness, v.RopeThickness) && SettingsCatalog.Fits(Settings.NewPoleFinish, v.PoleFinish) &&
                   SettingsCatalog.Fits(Settings.NewBlockShape, v.BlockShape) && SettingsCatalog.Fits(Settings.NewBlockWidth, v.BlockWidth) &&
                   SettingsCatalog.Fits(Settings.NewBlockHeight, v.BlockHeight) && SettingsCatalog.Fits(Settings.NewBlockWear, v.BlockWear);
        }

        /// <summary>
        /// The values with every number <see cref="Fits"/> checks brought within its row's range
        /// (SettingsCatalog.Clamp: what fits stays bit for bit), so a preset saved from them is read
        /// back (a selected flag's pole can be shorter or taller than the Pole height row allows).
        /// The choices are left as they are. <paramref name="changed"/>: any number moved.
        /// </summary>
        public static PlacementValues Clamped(PlacementValues v, out bool changed)
        {
            changed = false;
            v.Tilt = Clamp(Settings.NewTilt, v.Tilt, ref changed);
            v.Lean = Clamp(Settings.NewLean, v.Lean, ref changed);
            v.Height = Clamp(Settings.NewHeight, v.Height, ref changed);
            v.PolePosition = Clamp(Settings.NewPolePosition, v.PolePosition, ref changed);
            v.Length = Clamp(Settings.NewLength, v.Length, ref changed);
            v.PoleThickness = Clamp(Settings.NewPoleThickness, v.PoleThickness, ref changed);
            v.PoleShine = Clamp(Settings.NewPoleShine, v.PoleShine, ref changed);
            v.PoleWear = Clamp(Settings.NewPoleWear, v.PoleWear, ref changed);
            v.PoleRust = Clamp(Settings.NewPoleRust, v.PoleRust, ref changed);
            v.PoleDirt = Clamp(Settings.NewPoleDirt, v.PoleDirt, ref changed);
            v.RopeThickness = Clamp(Settings.NewRopeThickness, v.RopeThickness, ref changed);
            v.BlockWidth = Clamp(Settings.NewBlockWidth, v.BlockWidth, ref changed);
            v.BlockHeight = Clamp(Settings.NewBlockHeight, v.BlockHeight, ref changed);
            v.BlockWear = Clamp(Settings.NewBlockWear, v.BlockWear, ref changed);
            return v;
        }

        private static float Clamp(FloatSetting setting, float value, ref bool changed)
        {
            float clamped = SettingsCatalog.Clamp(setting, value);
            if (!clamped.Equals(value))
                changed = true;
            return clamped;
        }

        /// <summary>
        /// Each preset's values. Default ("With pole"): the New flag window's defaults
        /// (Settings.Defaults: a 10 m ball-top pole since 2026-11-24, "Default preset should be with
        /// pole"). Wall
        /// flag: a short ball-top pole tilted 45 degrees out from the wall (the heading out of it:
        /// FlagEdgeSnap.OnWall), no ropes, no base on the wall, a 1.5 x 1 m flag. Banner: a 6 m
        /// flat-topped pole on its collar, no ropes, the cloth held along its top edge (its arm,
        /// FlagPoleShape.ArmTop), 1.2 m wide and 3 m tall, its bottom free. The pole's look
        /// (finish, profile, colours, shine, thickness, wear, block) is the defaults' in all three
        /// (<see cref="DefaultLook"/>): no preset of its own was asked for.
        /// </summary>
        public static readonly PlacementValues[] Presets =
        {
            DefaultLook(new PlacementValues
            {
                HoistedFrom = Settings.Defaults.HoistedFrom, Tilt = Settings.Defaults.Tilt, Lean = Settings.Defaults.Lean,
                Pole = Settings.Defaults.Pole, Height = Settings.Defaults.Height, Ropes = Settings.Defaults.Ropes,
                PoleBase = Settings.Defaults.PoleBase, PolePosition = Settings.Defaults.PolePosition, Held = Settings.Defaults.Held,
                Length = Settings.Defaults.Length, Proportion = Settings.Defaults.Proportion,
            }),
            DefaultLook(new PlacementValues
            {
                HoistedFrom = FlagHoist.Side, Tilt = 45f, Lean = 0f,
                Pole = FlagPoleStyle.Ball, Height = 2.5f, Ropes = 0,
                PoleBase = FlagPoleBase.None, PolePosition = 1f, Held = FlagHold.None,
                Length = 1.5f, Proportion = 667,
            }),
            DefaultLook(new PlacementValues
            {
                HoistedFrom = FlagHoist.Side, Tilt = 0f, Lean = 0f,
                Pole = FlagPoleStyle.Flat, Height = 6f, Ropes = 0,
                PoleBase = FlagPoleBase.Collar, PolePosition = 1f, Held = FlagHold.TopEdge,
                Length = 1.2f, Proportion = 2500,
            }),
        };

        /// <summary>The values with the pole's look the New flag window's defaults (Settings.Defaults). PURE.</summary>
        private static PlacementValues DefaultLook(PlacementValues v)
        {
            v.PoleColour = Settings.Defaults.PoleColour;
            v.TopColour = Settings.Defaults.TopColour;
            v.RopeColour = Settings.Defaults.RopeColour;
            v.PoleThickness = Settings.Defaults.PoleThickness;
            v.PoleProfile = Settings.Defaults.PoleProfile;
            v.PoleShine = Settings.Defaults.PoleShine;
            v.PoleWear = Settings.Defaults.PoleWear;
            v.PoleRust = Settings.Defaults.PoleRust;
            v.PoleDirt = Settings.Defaults.PoleDirt;
            v.RopeThickness = Settings.Defaults.RopeThickness;
            v.PoleFinish = Settings.Defaults.PoleFinish;
            v.BlockShape = Settings.Defaults.BlockShape;
            v.BlockWidth = Settings.Defaults.BlockWidth;
            v.BlockHeight = Settings.Defaults.BlockHeight;
            v.BlockColour = Settings.Defaults.BlockColour;
            v.BlockWear = Settings.Defaults.BlockWear;
            return v;
        }

        /// <summary>
        /// The preset these values make -- a built-in one first, then the player's in their order
        /// (SavedPresets.All as last read: never the file itself, this runs every frame) -- or
        /// <see cref="Custom"/>: every one alike (the floats to well under a slider's step).
        /// </summary>
        public static int Of(PlacementValues v)
        {
            for (int i = 0; i < Presets.Length; i++)
            {
                if (Same(Presets[i], v))
                    return i;
            }

            IList<SavedPreset> own = SavedPresets.All;
            for (int i = 0; i < own.Count; i++)
            {
                if (Same(own[i].Values, v))
                    return UserBase + i;
            }

            return Custom;
        }

        /// <summary>
        /// Every field <see cref="Write"/> writes, compared: one left out would show a preset over
        /// settings it does not make, and choosing it again would change nothing (a setting ignores
        /// its own value). Ints and colours exactly; the floats to well under a slider's step and
        /// well over FlagMaker.xml's rounding (four decimals of what the row shows: 1e-6 of a
        /// percentage's value, 5e-5 m) -- percentages (5% steps) to 0.001, metres (0.05 m steps) to 0.005.
        /// </summary>
        /// <remarks>
        /// The height only for a pole that stands (FlagStand.PoleStands, from the values' own hoist,
        /// tilt and lean, which must be alike first): its row is greyed otherwise, and a selected
        /// flag's Pole height is then the New flag window's (FlagEditor.Fill) -- a flag placed with
        /// Hanging on wall (a pole tilted out from its wall) would never show as that preset.
        /// </remarks>
        public static bool Same(PlacementValues a, PlacementValues b)
        {
            return a.HoistedFrom == b.HoistedFrom && Math.Abs(a.Tilt - b.Tilt) < 0.05f && Math.Abs(a.Lean - b.Lean) < 0.05f &&
                   a.Pole == b.Pole && (!PoleStands(a) || Math.Abs(a.Height - b.Height) < 0.01f) && a.Ropes == b.Ropes && a.PoleBase == b.PoleBase &&
                   Math.Abs(a.PolePosition - b.PolePosition) < 0.001f && (a.Held & FlagHold.All) == (b.Held & FlagHold.All) &&
                   Math.Abs(a.Length - b.Length) < 0.005f && a.Proportion == b.Proportion &&
                   a.PoleColour == b.PoleColour && a.TopColour == b.TopColour && a.RopeColour == b.RopeColour &&
                   Math.Abs(a.PoleThickness - b.PoleThickness) < 0.001f && a.PoleProfile == b.PoleProfile &&
                   Math.Abs(a.PoleShine - b.PoleShine) < 0.001f && Math.Abs(a.PoleWear - b.PoleWear) < 0.001f &&
                   Math.Abs(a.PoleRust - b.PoleRust) < 0.001f && Math.Abs(a.PoleDirt - b.PoleDirt) < 0.001f &&
                   Math.Abs(a.RopeThickness - b.RopeThickness) < 0.001f && a.PoleFinish == b.PoleFinish &&
                   a.BlockShape == b.BlockShape && Math.Abs(a.BlockWidth - b.BlockWidth) < 0.005f &&
                   Math.Abs(a.BlockHeight - b.BlockHeight) < 0.005f && a.BlockColour == b.BlockColour &&
                   Math.Abs(a.BlockWear - b.BlockWear) < 0.001f;
        }

        /// <summary>A pole that stands on its foot (FlagStand.PoleStands), so its height is the player's to set: a pole chosen, hoisted from its side, upright by its tilt and lean. PURE.</summary>
        public static bool PoleStands(PlacementValues v)
        {
            if (v.Pole == FlagPoleStyle.None || v.HoistedFrom == FlagHoist.Top)
                return false;

            float hx, hy, hz, fx, fy, fz;
            FlagOrientation.Frame(0f, v.Tilt, v.Lean, v.HoistedFrom, out hx, out hy, out hz, out fx, out fy, out fz);
            return FlagStand.Upright(hy);
        }

        /// <summary>The new flag's values now.</summary>
        public static PlacementValues Now()
        {
            return PresetTarget.New.Now();
        }

        /// <summary>
        /// Settings.NewPreset follows what the New flag window's Preset row shows (<see cref="Shown"/>:
        /// a preset's value, or <see cref="Custom"/> for none): a file loaded or edited, a row changed.
        /// </summary>
        public static void Sync()
        {
            if (Settings.NewPreset != null && Settings.NewHoistedFrom != null)
            {
                PresetShown shown = Shown(PresetTarget.New);
                Settings.NewPreset.value = shown.State == PresetState.Preset ? shown.Value : Custom;
            }
        }

        /// <summary>
        /// What a window's Preset row shows (the author, 2026-11-30, on the panel's replica, after
        /// Real Glass's profile bar): the preset its values make -- the one picked last first, so a
        /// copy saved with Save as shows as the copy, not as the first alike -- which becomes the one
        /// remembered; changed from one of the PLAYER's, "X (not saved)" (Save writes it, picking it
        /// again puts it back); changed from a built-in one, or from none, "(unsaved preset)": a new
        /// preset of the player's to name ("built-in presets cannot be saved ... it should be treated
        /// as a new preset entirely, based off of the built in one"). Cheap: no file read.
        /// </summary>
        public static PresetShown Shown(PresetTarget target)
        {
            PlacementValues now = target.Now();
            int pick = target.Pick();

            PlacementValues picked;
            if (pick >= 0 && TryValues(pick, out picked) && Same(picked, now))
                return new PresetShown { Value = pick, State = PresetState.Preset };

            int of = Of(now);
            if (of != Custom)
            {
                target.Remember(of);
                return new PresetShown { Value = of, State = PresetState.Preset };
            }

            if (Own(pick) != null)
                return new PresetShown { Value = pick, State = PresetState.NotSaved };

            return new PresetShown { Value = Custom, State = PresetState.Unsaved };
        }

        /// <summary>
        /// A preset chosen for a window: its values written (<see cref="Write"/>), remembered as the
        /// row's pick, the log told, then the window's own follow-up (the selected flag redrawn: one
        /// undo step). The size as the Width and Height rows write it -- the length and proportion
        /// themselves (FlagSize), whatever the window's picture or country: a picture is cropped to
        /// the new shape, never stretched (FlagCrop), a country's flag stretched to it
        /// (CropMap.ForCountry), as when the player sizes the flag by hand. Never the design.
        /// </summary>
        public static void Apply(PresetTarget target, int preset)
        {
            PlacementValues p;
            if (!target.Ready || !TryValues(preset, out p))
                return;

            target.Write(p);
            target.Remember(preset);

            Log.Msg("setting: " + target.Who + "'s preset = " + LogName(preset) + " (" + Describe(p) + ")" +
                    (target.HasImage ? "; the picture cropped to the new shape" : ""));
            if (target.AfterWrite != null)
                target.AfterWrite();
            Sync();
        }

        /// <summary>The New flag window's Apply.</summary>
        public static void Apply(int preset)
        {
            Apply(PresetTarget.New, preset);
        }

        /// <summary>
        /// The values written over the New flag window's settings, every field of them (each one
        /// <see cref="Same"/> and <see cref="Now"/> know). No log line: Apply's, and the offline
        /// test's way in (test-settings.ps1).
        /// </summary>
        public static void Write(PlacementValues p)
        {
            PresetTarget.New.Write(p);
        }

        public static string LogName(int preset)
        {
            switch (preset)
            {
                case Default: return "With pole";
                case Wall: return "Hanging on wall";
                case Banner: return "Banner";
            }

            SavedPreset own = Own(preset);
            return own != null ? "the player's '" + own.Name + "'" : "none";
        }

        /// <summary>For the log: "hoisted from its side, tilted 45 deg, lean 0 deg, a ball-top pole 2.5 m, ropes 0, base 2, at 100% of it, held at its hoist only, 1.5 m x 667, painted tapered #E4E5E2".</summary>
        public static string Describe(PlacementValues p)
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            return "hoisted from its " + (p.HoistedFrom == FlagHoist.Top ? "top" : "side") + ", tilted " + p.Tilt.ToString("0.#", inv) +
                   " deg, lean " + p.Lean.ToString("0.#", inv) + " deg, pole " + FlagPoleStyle.LogName(p.Pole) + " " + p.Height.ToString("0.#", inv) +
                   " m, ropes " + p.Ropes + ", base " + p.PoleBase + ", at " + (p.PolePosition * 100f).ToString("F0", inv) + "% of it, held at " +
                   FlagHold.LogName(p.Held) + ", " + p.Length.ToString("0.##", inv) + " m long at " + FlagProportion.Name(p.Proportion) + ", " +
                   FlagPoleFinish.LogName(p.PoleFinish) + " " + FlagPoleProfile.LogName(p.PoleProfile) + " " + FlagColours.Hex((uint)p.PoleColour);
        }
    }

    /// <summary>What a window's Preset row shows: a preset; one of the player's, changed ("X (not saved)"); none ("(unsaved preset)").</summary>
    public enum PresetState { Preset, NotSaved, Unsaved }

    /// <summary>PlacementPreset.Shown's answer: the preset's value (Custom for none) and what the row shows.</summary>
    public struct PresetShown
    {
        public int Value;
        public PresetState State;

        /// <summary>The preset's name in the game's language ("(unsaved preset)" for none). Looked up only when asked: the offline test never reaches the language files.</summary>
        public string Name
        {
            get { return PlacementPreset.Name(Value); }
        }
    }

    /// <summary>
    /// A window whose settings a preset writes: the New flag window's (the New* settings) or the
    /// selected flag's (Sel*, the author, 2026-11-30: "Edit window for the most part should always
    /// be 1:1 with the new"). Each remembers the preset picked last -- the selected flag's found
    /// afresh for each flag selected (<see cref="Owner"/>) -- by the player's NAME for one of
    /// theirs, so a preset deleted or a list read again never leaves it on another.
    /// </summary>
    public sealed class PresetTarget
    {
        public static readonly PresetTarget New = new PresetTarget("the new flag", false);
        public static readonly PresetTarget Sel = new PresetTarget("the selected flag", true);

        private readonly bool _sel;

        /// <summary>For the log: "the new flag", "the selected flag".</summary>
        public readonly string Who;

        /// <summary>After a preset is written: the selected flag redrawn as one undo step (FlagEditor.ApplyPlacement; set by SettingsCatalog). Null: nothing.</summary>
        public Action AfterWrite;

        /// <summary>Whose settings these are now (the selected flag's prop): another, and the pick is found afresh. Null: always the same (New flag).</summary>
        public Func<uint> Owner;

        private int _pickBuiltIn = -1;
        private string _pickOwn;
        private uint _pickFor;

        private PresetTarget(string who, bool sel)
        {
            Who = who;
            _sel = sel;
        }

        /// <summary>The other window: the selected flag's for New flag's, New flag's for the selected flag's.</summary>
        public static PresetTarget Other(PresetTarget target)
        {
            return ReferenceEquals(target, New) ? Sel : New;
        }

        /// <summary>
        /// This window's row shows the PLAYER's preset by this name (any case), unchanged: its values
        /// those listed now. Saved over from the other window, it then drops to "(unsaved preset)"
        /// (<see cref="Forget"/>), never "X (not saved)" for values it did not change (the author,
        /// 2026-11-30; PresetBar.SaveClicked). No language file read.
        /// </summary>
        public bool ShowsSaved(string name)
        {
            if (!Ready || string.IsNullOrEmpty(name))
                return false;

            PresetShown shown = PlacementPreset.Shown(this);
            if (shown.State != PresetState.Preset)
                return false;

            SavedPreset own = PlacementPreset.Own(shown.Value);
            return own != null && string.Equals(own.Name, name, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Its settings exist (Settings.Init has run, or the offline test built them).</summary>
        public bool Ready
        {
            get { return _sel ? Settings.SelHoistedFrom != null : Settings.NewHoistedFrom != null; }
        }

        /// <summary>The window's flag has a picture of the player's (for the log).</summary>
        public bool HasImage
        {
            get
            {
                IntSetting image = _sel ? Settings.SelImage : Settings.NewImage;
                return image != null && image.value != 0;
            }
        }

        /// <summary>The preset remembered (a built-in one's value, or the player's by name now), -1 for none.</summary>
        public int Pick()
        {
            if (Owner != null)
            {
                uint owner = Owner();
                if (owner != _pickFor)
                {
                    // Another flag selected: its own preset, if its values make one.
                    _pickFor = owner;
                    Forget();
                    if (owner != 0 && Ready)
                    {
                        int of = PlacementPreset.Of(Now());
                        if (of != PlacementPreset.Custom)
                            Remember(of);
                    }
                }
            }

            if (_pickBuiltIn >= 0)
                return _pickBuiltIn;
            if (_pickOwn == null)
                return -1;

            int at = SavedPresets.IndexOf(_pickOwn);
            return at >= 0 ? PlacementPreset.UserBase + at : -1;
        }

        /// <summary>The preset picked (or saved, or found by its values) is remembered.</summary>
        public void Remember(int preset)
        {
            if (PlacementPreset.IsBuiltIn(preset))
            {
                _pickBuiltIn = preset;
                _pickOwn = null;
                return;
            }

            SavedPreset own = PlacementPreset.Own(preset);
            _pickBuiltIn = -1;
            _pickOwn = own != null ? own.Name : null;
        }

        public void Forget()
        {
            _pickBuiltIn = -1;
            _pickOwn = null;
        }

        /// <summary>The window's values now.</summary>
        public PlacementValues Now()
        {
            if (_sel)
            {
                return new PlacementValues
                {
                    HoistedFrom = Settings.SelHoistedFrom.value, Tilt = Settings.SelTilt.value, Lean = Settings.SelLean.value,
                    Pole = Settings.SelPole.value, Height = Settings.SelHeight.value, Ropes = Settings.SelRopes.value,
                    PoleBase = Settings.SelPoleBase.value, PolePosition = Settings.SelPolePosition.value, Held = Settings.SelHeld.value,
                    Length = Settings.SelLength.value, Proportion = Settings.SelProportion.value,
                    PoleColour = Settings.SelPoleColour.value, TopColour = Settings.SelTopColour.value, RopeColour = Settings.SelRopeColour.value,
                    PoleThickness = Settings.SelPoleThickness.value, PoleProfile = Settings.SelPoleProfile.value,
                    PoleShine = Settings.SelPoleShine.value, PoleWear = Settings.SelPoleWear.value, PoleRust = Settings.SelPoleRust.value,
                    PoleDirt = Settings.SelPoleDirt.value, RopeThickness = Settings.SelRopeThickness.value, PoleFinish = Settings.SelPoleFinish.value,
                    BlockShape = Settings.SelBlockShape.value, BlockWidth = Settings.SelBlockWidth.value, BlockHeight = Settings.SelBlockHeight.value,
                    BlockColour = Settings.SelBlockColour.value, BlockWear = Settings.SelBlockWear.value,
                };
            }

            return new PlacementValues
            {
                HoistedFrom = Settings.NewHoistedFrom.value, Tilt = Settings.NewTilt.value, Lean = Settings.NewLean.value,
                Pole = Settings.NewPole.value, Height = Settings.NewHeight.value, Ropes = Settings.NewRopes.value,
                PoleBase = Settings.NewPoleBase.value, PolePosition = Settings.NewPolePosition.value, Held = Settings.NewHeld.value,
                Length = Settings.NewLength.value, Proportion = Settings.NewProportion.value,
                PoleColour = Settings.NewPoleColour.value, TopColour = Settings.NewTopColour.value, RopeColour = Settings.NewRopeColour.value,
                PoleThickness = Settings.NewPoleThickness.value, PoleProfile = Settings.NewPoleProfile.value,
                PoleShine = Settings.NewPoleShine.value, PoleWear = Settings.NewPoleWear.value, PoleRust = Settings.NewPoleRust.value,
                PoleDirt = Settings.NewPoleDirt.value, RopeThickness = Settings.NewRopeThickness.value, PoleFinish = Settings.NewPoleFinish.value,
                BlockShape = Settings.NewBlockShape.value, BlockWidth = Settings.NewBlockWidth.value, BlockHeight = Settings.NewBlockHeight.value,
                BlockColour = Settings.NewBlockColour.value, BlockWear = Settings.NewBlockWear.value,
            };
        }

        /// <summary>The values written over the window's settings, every field of them. No log line, no follow-up (<see cref="PlacementPreset.Apply(PresetTarget, int)"/>'s).</summary>
        public void Write(PlacementValues p)
        {
            if (!Ready)
                return;

            if (_sel)
            {
                Settings.SelHoistedFrom.value = p.HoistedFrom; Settings.SelTilt.value = p.Tilt; Settings.SelLean.value = p.Lean;
                Settings.SelPole.value = p.Pole; Settings.SelHeight.value = p.Height; Settings.SelRopes.value = p.Ropes;
                Settings.SelPoleBase.value = p.PoleBase; Settings.SelPolePosition.value = p.PolePosition; Settings.SelHeld.value = p.Held;
                Settings.SelLength.value = p.Length; Settings.SelProportion.value = p.Proportion;
                Settings.SelPoleColour.value = p.PoleColour; Settings.SelTopColour.value = p.TopColour; Settings.SelRopeColour.value = p.RopeColour;
                Settings.SelPoleThickness.value = p.PoleThickness; Settings.SelPoleProfile.value = p.PoleProfile;
                Settings.SelPoleShine.value = p.PoleShine; Settings.SelPoleWear.value = p.PoleWear; Settings.SelPoleRust.value = p.PoleRust;
                Settings.SelPoleDirt.value = p.PoleDirt; Settings.SelRopeThickness.value = p.RopeThickness; Settings.SelPoleFinish.value = p.PoleFinish;
                Settings.SelBlockShape.value = p.BlockShape; Settings.SelBlockWidth.value = p.BlockWidth; Settings.SelBlockHeight.value = p.BlockHeight;
                Settings.SelBlockColour.value = p.BlockColour; Settings.SelBlockWear.value = p.BlockWear;
                return;
            }

            Settings.NewHoistedFrom.value = p.HoistedFrom; Settings.NewTilt.value = p.Tilt; Settings.NewLean.value = p.Lean;
            Settings.NewPole.value = p.Pole; Settings.NewHeight.value = p.Height; Settings.NewRopes.value = p.Ropes;
            Settings.NewPoleBase.value = p.PoleBase; Settings.NewPolePosition.value = p.PolePosition; Settings.NewHeld.value = p.Held;
            Settings.NewLength.value = p.Length; Settings.NewProportion.value = p.Proportion;
            Settings.NewPoleColour.value = p.PoleColour; Settings.NewTopColour.value = p.TopColour; Settings.NewRopeColour.value = p.RopeColour;
            Settings.NewPoleThickness.value = p.PoleThickness; Settings.NewPoleProfile.value = p.PoleProfile;
            Settings.NewPoleShine.value = p.PoleShine; Settings.NewPoleWear.value = p.PoleWear; Settings.NewPoleRust.value = p.PoleRust;
            Settings.NewPoleDirt.value = p.PoleDirt; Settings.NewRopeThickness.value = p.RopeThickness; Settings.NewPoleFinish.value = p.PoleFinish;
            Settings.NewBlockShape.value = p.BlockShape; Settings.NewBlockWidth.value = p.BlockWidth; Settings.NewBlockHeight.value = p.BlockHeight;
            Settings.NewBlockColour.value = p.BlockColour; Settings.NewBlockWear.value = p.BlockWear;
        }
    }
}
