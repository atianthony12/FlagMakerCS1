using System;
using System.Collections.Generic;
using ColossalFramework.UI;
using ModsLibCS1.UI;
using RealFlag.Flags;
using UnityEngine;

namespace RealFlag.UI
{
    /// <summary>
    /// The panel's Presets tab (the author, 2026-11-29: "Let's add a tab, Presets ... allow users to
    /// edit and save their current flag as a Preset, while not allowing them to edit the default 3
    /// presets that come with the mod. They work exactly like the mod's default presets, so the
    /// design/country isn't affected"): every preset -- the three built-in ones, marked and locked,
    /// then the player's (SavedPresets) -- a name field, and Save, Rename, Delete. Save keeps the
    /// New flag window's settings now (the values a preset holds: PlacementValues) under the
    /// field's name, a name in use replacing that preset once the player says so; Rename gives the
    /// one picked the field's name; Delete deletes the one named. "+ New flag" opens that window.
    /// </summary>
    /// <remarks>
    /// The Pattern window's saved list, grown: a click on a preset only picks it (its name in the
    /// field), never applies it -- the Preset dropdown does that -- so changing the New flag
    /// window's rows and saving over a preset is how one is edited. Save is greyed while the
    /// settings already make a preset (the line under the list names it): two alike would show as
    /// the first (PlacementPreset.Of). Nothing of this is in a save or FlagMaker.xml.
    /// </remarks>
    public class PresetsView : UIPanel
    {
        private const float RowHeight = 24f;
        private const int ListRows = 6;
        private const float Greyed = 0.45f;
        private const float ScanInterval = 1f;

        private Builder _ui;
        private UIPanel _box;
        private UIScrollbar _bar;
        private readonly UIButton[] _rows = new UIButton[ListRows];
        private readonly UILabel[] _tags = new UILabel[ListRows];
        private UILabel _status;
        private UITextField _name;
        private UIButton _save, _rename, _delete, _open;

        private int _offset, _listedVersion = -1, _listedOffset = -1;
        private string _listedLit;
        private bool _refreshing;
        private float _nextScan;

        /// <summary>The preset last clicked (its name as listed), for Rename; null for none.</summary>
        private string _picked;

        private static int BuiltIn
        {
            get { return PlacementPreset.Presets.Length; }
        }

        private static int Count
        {
            get { return BuiltIn + SavedPresets.All.Count; }
        }

        /// <summary>Entry <paramref name="at"/> of the list: a built-in preset's value, then the player's.</summary>
        private static int ValueAt(int at)
        {
            return at < BuiltIn ? at : PlacementPreset.UserBase + (at - BuiltIn);
        }

        /// <summary>Builds the tab inside its page, <paramref name="width"/> wide, in the panel's look.</summary>
        public void Build(float width, Builder ui)
        {
            _ui = ui;
            float y = 0f;

            _box = AddUIComponent<UIPanel>();
            PanelLook.DressListBox(ui, _box);
            _box.size = new Vector2(width, RowHeight * ListRows + 6f);
            _box.relativePosition = new Vector3(0f, y);
            _box.eventMouseWheel += (component, p) =>
            {
                Scroll(p.wheelDelta > 0 ? -2 : 2);
                p.Use();
            };

            float rowWidth = _box.width - 18f;
            for (int i = 0; i < ListRows; i++)
            {
                UIButton row = _box.AddUIComponent<UIButton>();
                PanelLook.DressListRow(ui, row);
                row.size = new Vector2(rowWidth, RowHeight);
                row.relativePosition = new Vector3(3f, 3f + i * RowHeight);
                row.textScale = 0.75f;
                row.textHorizontalAlignment = UIHorizontalAlignment.Left;
                row.textPadding = new RectOffset(10, 90, 5, 0);
                int index = i;
                row.eventClick += (component, e) => Pick(index);
                row.eventMouseWheel += (component, p) =>
                {
                    Scroll(p.wheelDelta > 0 ? -2 : 2);
                    p.Use();
                };

                // "built-in" at the right of the three that come with the mod.
                UILabel tag = ui.AddLabel(row, Localization.Get("Presets.BuiltIn"), new Vector3(rowWidth - 86f, 6f), 0.65f);
                tag.autoSize = false;
                tag.size = new Vector2(80f, 16f);
                tag.textAlignment = UIHorizontalAlignment.Right;
                tag.isInteractive = false;
                ui.Paint(tag, ui.Theme.Status);

                _rows[i] = row;
                _tags[i] = tag;
            }

            float barWidth = PanelLook.ListBarWidth(ui);
            _bar = PanelLook.AddListBar(ui, _box, new Vector2(barWidth, _box.height - 6f), new Vector3(_box.width - 3f - barWidth, 3f));
            _bar.incrementAmount = 2f;
            _bar.eventValueChanged += (component, value) =>
            {
                if (_refreshing)
                    return;
                _offset = Mathf.RoundToInt(value);
                FillRows();
            };
            y += _box.height + 6f;

            _status = ui.AddLabel(this, string.Empty, new Vector3(0f, y), ui.Theme.TextScale * 0.9f);
            _status.autoSize = false;
            _status.size = new Vector2(width, 18f);
            ui.Paint(_status, ui.Theme.Status);
            y += 24f;

            ui.AddName(this, Localization.Get("Presets.Name"), new Vector3(0f, y + 5f), 76f);
            _name = ui.AddTextField(this, new Vector2(width - 80f, 26f), new Vector3(80f, y), SavedPatternMax);
            _name.padding = new RectOffset(6, 6, 5, 3);
            _name.horizontalAlignment = UIHorizontalAlignment.Left;
            _name.tooltip = Localization.Get("Presets.NameTip");
            _name.eventTextChanged += (component, text) =>
            {
                // As the Pattern window's field (TextCut): a full field holding half an emoji is put right.
                if (text.Length >= _name.maxLength && TextCut.HasLoneSurrogate(text))
                    _name.text = TextCut.Whole(text);
                else
                    RefreshButtons();
            };
            y += 32f;

            float third = Mathf.Floor((width - 12f) / 3f);
            _save = AddButton(Localization.Get("Presets.Save"), Localization.Get("Presets.SaveTip"), third, new Vector3(0f, y), Save);
            _rename = AddButton(Localization.Get("Presets.Rename"), Localization.Get("Presets.RenameTip"), third, new Vector3(third + 6f, y), Rename);
            _delete = AddButton(Localization.Get("Presets.Delete"), Localization.Get("Presets.DeleteTip"), width - 2f * (third + 6f),
                                new Vector3(2f * (third + 6f), y), Delete);
            y += 34f;

            _open = AddButton(Localization.Get("NewFlag.Label"), Localization.Get("Presets.OpenTip"), width, new Vector3(0f, y), () =>
            {
                if (!NewFlagPanel.IsOpen)
                    NewFlagPanel.Toggle();
            });
            y += 32f;

            size = new Vector2(width, y);
            Refresh();
        }

        /// <summary>A name's longest, as a saved pattern's (SavedPatternFile.MaxName).</summary>
        private const int SavedPatternMax = SavedPatternFile.MaxName;

        private UIButton AddButton(string text, string tooltip, float width, Vector3 at, Action click)
        {
            UIButton button = _ui.AddButton(this, text, new Vector2(width, 28f), at);
            button.textScale = 0.85f;
            button.tooltip = tooltip;
            button.eventClick += (component, e) =>
            {
                if (button.isEnabled)
                    click();
            };
            return button;
        }

        /// <summary>
        /// The tab's state again (the panel calls it while the tab shows, every quarter second):
        /// the file looked at once a second, the list, the line under it, the buttons.
        /// </summary>
        public void Refresh()
        {
            if (_ui == null)
                return;

            float now = Time.realtimeSinceStartup;
            if (now >= _nextScan)
            {
                _nextScan = now + ScanInterval;
                SavedPresets.Refresh();
            }

            if (_picked != null && _picked != NameOf(_picked))
                _picked = null; // deleted (here or by hand)

            FillRows();
            RefreshButtons();
        }

        /// <summary>The listed name of the preset called <paramref name="name"/> (any case), or null.</summary>
        private static string NameOf(string name)
        {
            for (int i = 0; i < BuiltIn; i++)
            {
                string builtIn = PlacementPreset.Name(i);
                if (string.Equals(builtIn, name, StringComparison.OrdinalIgnoreCase))
                    return builtIn;
            }

            SavedPreset own = SavedPresets.Find(name);
            return own != null ? own.Name : null;
        }

        private void Scroll(int rows)
        {
            _offset = Mathf.Clamp(_offset + rows, 0, Mathf.Max(0, Count - ListRows));
            FillRows();
        }

        /// <summary>The rows from the list at the offset; the one picked lit. Only when one of those changed.</summary>
        private void FillRows()
        {
            int count = Count;
            _offset = Mathf.Clamp(_offset, 0, Mathf.Max(0, count - ListRows));
            string lit = _picked ?? string.Empty;
            if (_listedVersion == SavedPresets.Version && _listedLit == lit && _listedOffset == _offset)
                return;

            _listedVersion = SavedPresets.Version;
            _listedLit = lit;
            _listedOffset = _offset;

            _refreshing = true;
            try
            {
                _bar.maxValue = Mathf.Max(0, count - ListRows);
                _bar.scrollSize = Mathf.Min(ListRows, count);
                _bar.value = _offset;
            }
            finally
            {
                _refreshing = false;
            }

            for (int i = 0; i < ListRows; i++)
            {
                int at = _offset + i;
                UIButton row = _rows[i];
                if (at >= count)
                {
                    row.isVisible = false;
                    continue;
                }

                string name = PlacementPreset.Name(ValueAt(at));
                bool builtIn = at < BuiltIn;
                row.isVisible = true;
                if (row.text != name)
                    row.text = name;
                row.tooltip = builtIn ? Localization.Get("Presets.BuiltInTip") : null;
                _tags[i].isVisible = builtIn;
                PanelLook.SetListLit(_ui, row, string.Equals(name, _picked, StringComparison.OrdinalIgnoreCase));
            }
        }

        /// <summary>The line under the list, and each button on only where it would do something.</summary>
        private void RefreshButtons()
        {
            string name = SavedPresetFile.Sanitise(_name.text);
            bool builtInName = PlacementPreset.IsBuiltInName(name);
            SavedPreset own = name.Length > 0 ? SavedPresets.Find(name) : null;
            SavedPreset picked = _picked != null ? SavedPresets.Find(_picked) : null;
            int now = PlacementPreset.Of(PlacementPreset.Now());

            string status = builtInName
                ? Localization.Get("Presets.Locked")
                : Localization.Get("Presets.Now", PlacementPreset.Name(now));
            if (_status.text != status)
                _status.text = status;

            // Save: a name of the player's, and settings no preset makes yet (one that already
            // makes a preset would show as that one: PlacementPreset.Of).
            Enable(_save, name.Length > 0 && !builtInName && now == PlacementPreset.Custom);

            // Rename: one of the player's picked, a new name free for it (its own in another case too).
            Enable(_rename, picked != null && name.Length > 0 && !builtInName && name != picked.Name && (own == null || own == picked));

            Enable(_delete, own != null);
            Enable(_open, FlagRenderer.Instance != null && FlagPrefab.Info != null);
        }

        private static void Enable(UIButton button, bool on)
        {
            if (button.isEnabled == on)
                return;

            button.isEnabled = on;
            button.opacity = on ? 1f : Greyed;
        }

        /// <summary>A preset clicked: picked, its name in the field. Not applied: the Preset dropdown does that.</summary>
        private void Pick(int index)
        {
            int at = _offset + index;
            if (at < 0 || at >= Count)
                return;

            _picked = PlacementPreset.Name(ValueAt(at));
            _name.text = _picked;
            FillRows();
            RefreshButtons();
        }

        /// <summary>The New flag window's settings now under the field's name; one of the player's by that name replaced only if the player says so.</summary>
        private void Save()
        {
            string name = SavedPresetFile.Sanitise(_name.text);
            if (name.Length == 0 || PlacementPreset.IsBuiltInName(name))
                return;

            PlacementValues values = PlacementPreset.Now();
            values.Held &= FlagHold.All; // as the row keeps it (FlagMaker.xml's reading masks it too)
            if (!PlacementPreset.Fits(values))
                Log.Warn("presets: New flag's settings are outside a row's range (" + PlacementPreset.Describe(values) +
                         "): saved, but the next read of " + SavedPresets.FileName + " will leave this preset out");
            var preset = new SavedPreset { Name = name, Values = values };
            SavedPreset old = SavedPresets.Find(name);
            if (old == null)
            {
                Store(preset);
                return;
            }

            preset.Name = old.Name;
            preset.Extra = old.Extra;
            Ask(Localization.Get("Presets.ReplaceConfirm", old.Name), () => Store(preset));
        }

        private void Store(SavedPreset preset)
        {
            if (!SavedPresets.Store(preset))
            {
                Loader.Show(Localization.Get("Presets.SaveFailed"));
                return;
            }

            _picked = preset.Name;
            _name.text = preset.Name;
            ShowPicked();

            // The New flag window's dropdown now names the settings by it.
            PlacementPreset.Sync();
        }

        private void Rename()
        {
            SavedPreset picked = _picked != null ? SavedPresets.Find(_picked) : null;
            string name = SavedPresetFile.Sanitise(_name.text);
            if (picked == null || name.Length == 0 || PlacementPreset.IsBuiltInName(name))
                return;

            SavedPreset taken = SavedPresets.Find(name);
            if (taken != null && taken != picked)
                return;

            if (!SavedPresets.Rename(picked.Name, name))
            {
                Loader.Show(Localization.Get("Presets.SaveFailed"));
                return;
            }

            _picked = name;
            _name.text = name;
            ShowPicked();
        }

        private void Delete()
        {
            SavedPreset own = SavedPresets.Find(SavedPresetFile.Sanitise(_name.text));
            if (own == null)
                return;

            Ask(Localization.Get("Presets.DeleteConfirm", own.Name), () =>
            {
                if (!SavedPresets.Delete(own.Name))
                {
                    Loader.Show(Localization.Get("Presets.SaveFailed"));
                    return;
                }

                _picked = null;
                _name.text = string.Empty;
                FillRows();
                RefreshButtons();
                PlacementPreset.Sync();
            });
        }

        /// <summary>The list at the preset picked, in view.</summary>
        private void ShowPicked()
        {
            for (int at = 0; at < Count; at++)
            {
                if (!string.Equals(PlacementPreset.Name(ValueAt(at)), _picked, StringComparison.OrdinalIgnoreCase))
                    continue;

                if (at < _offset)
                    _offset = at;
                else if (at >= _offset + ListRows)
                    _offset = at - ListRows + 1;
                break;
            }

            FillRows();
            RefreshButtons();
        }

        private static void Ask(string question, Action yes)
        {
            try
            {
                ConfirmPanel.ShowModal(Mod.DisplayName, question, (component, result) =>
                {
                    if (result == 1)
                        yes();
                });
            }
            catch (Exception e)
            {
                Log.Error("Could not ask about a preset, so nothing was changed.", e);
            }
        }
    }
}
