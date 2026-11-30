using System;
using ColossalFramework.UI;
using ModsLibCS1.UI;
using RealFlag.Flags;
using UnityEngine;

namespace RealFlag.UI
{
    /// <summary>
    /// A window's Preset row (the author's design on the panel's replica, 2026-11-30, after Real
    /// Glass's profile bar), the same in the New flag window and on the selected flag:
    ///   Preset  [ With pole              v ]  [save] [save+] [trash]
    /// The dropdown lists the built-in presets and the player's (no Custom entry); it shows the
    /// preset the window's settings make, or -- changed from one of the player's -- "X (not saved)",
    /// or "(unsaved preset)" (PlacementPreset.Shown). Save writes the settings into the player's
    /// preset showing "(not saved)" (greyed over an unsaved new preset, Save as lit then); Save as swaps the
    /// dropdown for a name field (Enter saves a new preset and picks it; Esc or a click anywhere
    /// else cancels); Delete deletes the player's preset showing, after asking. A built-in preset is
    /// never written or deleted: its Save and Delete are greyed, their tooltips saying why.
    /// </summary>
    /// <remarks>
    /// Picking a preset asks first when the settings now are in no preset ("X (not saved)", or
    /// "(unsaved preset)"): the pick would throw them away (the author: "a warning modal ... if they
    /// have unsaved changes, this should apply also to the New Flag"); otherwise nothing is lost
    /// and it applies at once. "X (not saved)" / "(unsaved preset)" is an entry of its own, first,
    /// listed only while it applies and picked then (drawn in the warning colour; picking it does
    /// nothing), as Real Glass's "(unsaved profile)": so picking the preset it came from is a change
    /// of index, which a pick of the same index would not be (UIDropDown.set_selectedIndex returns
    /// early on an equal one, IL). Not "nothing picked" (-1): opening the list selects
    /// Mathf.Max(0, selectedIndex) in it, which comes back as a pick of the first entry (OpenPopup,
    /// PopupSelectedIndexChanged, IL).
    ///
    /// The game's dropdown changes its pick on the mouse wheel unless told not to (OnMouseWheel,
    /// IL); ModsLibCS1's AddDropDown already turns that off (enableMouseWheel = false).
    ///
    /// The name field: ModsLibCS1's submits when it loses the focus; here losing the focus CANCELS
    /// (the author's bug report: Reset left it open), a frame later -- Enter unfocuses the field
    /// before raising its own event (UITextField.OnSubmit, IL), so a cancel made at once would beat
    /// Enter's save. Esc is taken by the field's own key event (see Build). A press of Save or Save as while it is open closes it
    /// (never reopens it): whether the field's focus or the button's click comes first is not ours
    /// to rely on (Real Glass's comment), so the press is told apart at its mouse-down.
    ///
    /// Greyed buttons stay enabled, only faded, their clicks ignored: a disabled button's tooltip
    /// ("Built-in presets can't be saved") is not ours to rely on in the game either.
    /// </remarks>
    public class PresetBar : UIPanel
    {
        private const float ButtonWidth = 30f;
        private const float ButtonGap = 6f;
        private const float ControlHeight = 26f;
        private const float IconSize = 18f;
        private const int VisibleItems = 10;
        private const float Greyed = 0.45f;
        private const float InvalidShownFor = 3f;

        private static bool _loggedFallback;

        private Builder _ui;
        private PresetTarget _target;
        private UIDropDown _drop;
        private UIButton _cycle;
        private UITextField _field;
        private UILabel _hint;
        private UIButton _save, _saveAs, _delete;
        private float _room;

        /// <summary>The value of the first entry "X (not saved)" / "(unsaved preset)": no preset's.</summary>
        private const int StateEntry = int.MinValue;

        /// <summary>The dropdown's entries' values, in its order: the state's entry while it applies, then PlacementPreset.ChoiceValues as last listed.</summary>
        private int[] _values = new int[0];
        private int _listedVersion = -1;

        /// <summary>The state's entry's words as last listed; null when it was not listed.</summary>
        private string _listedState;

        private bool _refreshing, _refreshFailed, _resync;
        private UIListBox _popup;

        private bool _naming, _cancelPending, _toggleOff;
        private float _invalidUntil = -1f;

        // What each button shows now (-1: not yet): on, lit.
        private int _saveState = -1, _saveAsState = -1, _deleteState = -1;

        private bool ListOpen
        {
            get { return _popup != null; }
        }

        /// <summary>Builds the row: its name, the dropdown (or its stand-in), the name field over it, the three buttons; <paramref name="width"/> to the reset icon's column.</summary>
        public void Build(Builder ui, PresetTarget target, string label, float width, float rowHeight)
        {
            _ui = ui;
            _target = target;
            size = new Vector2(width, rowHeight);

            // The dropdown starts where the row's name ends (the replica: "reaches into the names
            // column", as a choice strip does), never past the page's names column.
            float left = Mathf.Min(ui.LabelWidth + ui.Theme.Gap, Mathf.Ceil(ui.NameWidth(label)) + 16f);
            ui.AddName(this, label, new Vector3(0f, 8f), left - 6f);

            float right = width - 3f * ButtonWidth - 3f * ButtonGap;
            float dropWidth = Mathf.Max(60f, right - left);
            Vector3 at = new Vector3(left, Mathf.Round(0.5f * (rowHeight - ControlHeight)));
            Vector2 box = new Vector2(dropWidth, ControlHeight);

            string missing;
            _drop = ui.AddDropDown(this, box, at, VisibleItems, out missing);
            if (_drop != null)
            {
                _drop.eventSelectedIndexChanged += (component, index) =>
                {
                    if (_refreshing || index < 0 || index >= _values.Length)
                        return;

                    // The state's own entry is what the settings are, nothing to pick.
                    if (_values[index] == StateEntry)
                        _resync = true;
                    else
                        Picked(_values[index]);
                };

                // Just before the list opens (its click comes after this press): the file read again,
                // a list changed since listed again -- never while it is open (setting the items
                // closes it: UIDropDown.set_items).
                _drop.triggerButton.eventMouseDown += (component, e) =>
                {
                    if (ListOpen)
                        return;
                    SavedPresets.Refresh();
                    if (_listedVersion != SavedPresets.Version)
                    {
                        PresetShown shown = PlacementPreset.Shown(_target);
                        Relist(shown);
                        ShowPick(shown);
                    }
                };

                _drop.eventDropdownOpen += (UIDropDown dropdown, UIListBox popup, ref bool overridden) => _popup = popup;
                _drop.eventDropdownClose += (UIDropDown dropdown, UIListBox popup, ref bool overridden) => _popup = null;

                // The face's room for a name: the dropdown less its text's padding and its arrow.
                _room = Mathf.Max(20f, dropWidth - _drop.textFieldPadding.horizontal);
            }
            else
            {
                // No dropdown in this look (a sprite missing): a button showing the preset, the next
                // one on each click, as Real Glass's bar does.
                _cycle = ui.AddButton(this, string.Empty, box, at);
                _cycle.textScale = 0.8f;
                _cycle.canFocus = false;
                _cycle.eventClick += (component, e) => Cycle();
                _room = dropWidth - 16f;
                if (!_loggedFallback)
                {
                    _loggedFallback = true;
                    Log.Warn("preset row: the look has no '" + missing + "', so the presets are a button that moves to the next one on each click");
                }
            }

            _field = ui.AddTextField(this, box, at, SavedPatternFile.MaxName);
            _field.padding = new RectOffset(8, 8, 6, 3);
            _field.horizontalAlignment = UIHorizontalAlignment.Left;
            _field.submitOnFocusLost = false;
            _field.isVisible = false;
            _field.eventTextSubmitted += (component, text) => Submitted(text);
            _field.eventTextCancelled += (component, text) => StopNaming();

            // Esc is taken here, first: UITextField.OnKeyDown hands the key to UIComponent.OnKeyDown
            // BEFORE its own Esc (IL), which raises this field's event and then every window's up
            // the tree -- New flag's and the panel's own Esc handlers would close the window. Used
            // here, they leave it alone, and so does the field's own cancel (it returns on a used key).
            _field.eventKeyDown += (component, p) =>
            {
                if (p.used || p.keycode != KeyCode.Escape || !_naming)
                    return;

                p.Use();
                Log.Msg("presets: naming a preset of " + _target.Who + " cancelled (Esc)");
                StopNaming();
            };
            _field.eventLostFocus += (component, e) =>
            {
                if (_naming)
                    _cancelPending = true;
            };
            _field.eventTextChanged += (component, text) =>
            {
                // As the Pattern window's field (TextCut): a full field holding half an emoji is put right.
                if (text.Length >= _field.maxLength && TextCut.HasLoneSurrogate(text))
                    _field.text = TextCut.Whole(text);
                ShowHint();
            };

            // "Pick a name then press Enter" while the field is empty; a name refused, in its place.
            _hint = ui.AddLabel(_field, string.Empty, new Vector3(8f, 0f), 0.7f);
            _hint.autoSize = false;
            _hint.size = new Vector2(dropWidth - 16f, ControlHeight);
            _hint.verticalAlignment = UIVerticalAlignment.Middle;
            _hint.isInteractive = false;

            float x = right + ButtonGap;
            _save = AddIconButton("icon-save", x, at.y, true, SaveClicked);
            _saveAs = AddIconButton("icon-save-plus", x + ButtonWidth + ButtonGap, at.y, true, SaveAsClicked);
            _delete = AddIconButton("icon-trash-2", x + 2f * (ButtonWidth + ButtonGap), at.y, false, DeleteClicked);

            if (_target.Ready)
                Relist(PlacementPreset.Shown(_target));
            Refresh();
        }

        private UIButton AddIconButton(string icon, float x, float y, bool togglesNaming, Action click)
        {
            UIButton button = _ui.AddButton(this, string.Empty, new Vector2(ButtonWidth, ControlHeight), new Vector3(x, y));
            button.canFocus = false;
            if (FlagWidgets.HasIcon(icon))
                FlagWidgets.AddIcon(button, icon, new Vector3(Mathf.Round(0.5f * (ButtonWidth - IconSize)), Mathf.Round(0.5f * (ControlHeight - IconSize))), IconSize);
            else
                button.text = "...";

            if (togglesNaming)
                button.eventMouseDown += (component, e) => _toggleOff = _naming;

            button.eventClick += (component, e) =>
            {
                try
                {
                    click();
                }
                catch (Exception ex)
                {
                    Log.Error("preset row: a button failed", ex);
                }
            };
            return button;
        }

        public override void Update()
        {
            base.Update();

            // A click anywhere but the field and Save / Save as (which close it themselves): a
            // button that cannot take the focus (a row's reset icon, the lock) may leave the field
            // focused, so the press itself is looked at, not only the focus.
            if (_naming && (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1)) &&
                !_field.containsMouse && !_save.containsMouse && !_saveAs.containsMouse)
                _cancelPending = true;

            // The field lost its focus (or the press above), and no Enter came with it: cancelled.
            // Not while it has the focus again (a name refused, focused once more).
            if (_cancelPending)
            {
                _cancelPending = false;
                if (_naming && (!_field.hasFocus || Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1)))
                {
                    Log.Msg("presets: naming a preset of " + _target.Who + " cancelled (a click elsewhere)");
                    StopNaming();
                }
            }

            if (_resync)
            {
                _resync = false;
                Refresh();
            }
        }

        /// <summary>From the window's refresh, four times a second: the list, what it shows, the buttons.</summary>
        public void Refresh()
        {
            try
            {
                RefreshNow();
            }
            catch (Exception e)
            {
                // Once: this runs four times a second.
                if (!_refreshFailed)
                {
                    _refreshFailed = true;
                    Log.Error("preset row: refreshing failed", e);
                }
            }
        }

        private void RefreshNow()
        {
            if (_ui == null || _target == null || !_target.Ready)
                return;

            PresetShown shown = PlacementPreset.Shown(_target);
            if (!ListOpen)
            {
                if (_listedVersion != SavedPresets.Version || StateText(shown) != _listedState)
                    Relist(shown);
                ShowPick(shown);
            }

            RefreshButtons(shown);

            if (_invalidUntil >= 0f && Time.realtimeSinceStartup > _invalidUntil)
            {
                _invalidUntil = -1f;
                _field.textColor = _ui.Theme.FieldText;
                ShowHint();
            }
        }

        // ---- the list ------------------------------------------------------------------------------

        /// <summary>The state's entry's words: "X (not saved)" (the name cut to fit, the rest whole), "(unsaved preset)"; null for a preset.</summary>
        private string StateText(PresetShown shown)
        {
            return shown.State == PresetState.NotSaved ? Fit(shown.Name, "Preset.NotSaved")
                 : shown.State == PresetState.Unsaved ? Fit(Localization.Get("Preset.Unsaved"), null)
                 : null;
        }

        /// <summary>The entries: the state's while it applies, then the presets, their names cut to the dropdown's room.</summary>
        private void Relist(PresetShown shown)
        {
            string state = StateText(shown);
            int[] presets = PlacementPreset.ChoiceValues();
            int first = state != null ? 1 : 0;
            _values = new int[presets.Length + first];
            var names = new string[_values.Length];
            if (state != null)
            {
                _values[0] = StateEntry;
                names[0] = state;
            }

            for (int i = 0; i < presets.Length; i++)
            {
                _values[first + i] = presets[i];
                names[first + i] = Fit(PlacementPreset.Name(presets[i]), null);
            }

            _listedVersion = SavedPresets.Version;
            _listedState = state;
            if (_drop == null)
                return;

            _refreshing = true;
            try
            {
                _drop.items = names;
                _drop.selectedIndex = -1; // set again at once (ShowPick): no stale index across lists
            }
            finally
            {
                _refreshing = false;
            }
        }

        /// <summary>The dropdown at the preset shown, or at the state's entry, in the warning colour.</summary>
        private void ShowPick(PresetShown shown)
        {
            int index = shown.State == PresetState.Preset ? Array.IndexOf(_values, shown.Value) : Array.IndexOf(_values, StateEntry);

            if (_drop != null)
            {
                if (_drop.selectedIndex != index)
                {
                    _refreshing = true;
                    try
                    {
                        _drop.selectedIndex = index;
                    }
                    finally
                    {
                        _refreshing = false;
                    }
                }

                // The face only: the list's entries keep the list's colour.
                Color32 colour = shown.State == PresetState.Preset ? _ui.Theme.DropText : _ui.Theme.Warning;
                Color32 now = _drop.textColor;
                if (now.r != colour.r || now.g != colour.g || now.b != colour.b || now.a != colour.a)
                    _drop.textColor = colour;
                return;
            }

            if (_cycle != null)
            {
                string text = index >= 0 && index < _values.Length && _values[index] != StateEntry
                    ? Fit(PlacementPreset.Name(shown.Value), null)
                    : StateText(shown) ?? string.Empty;
                if (_cycle.text != text)
                    _cycle.text = text;
            }
        }

        /// <summary>
        /// A name within the dropdown's room: cut with "..." (never through half a character,
        /// TextCut) -- in "<paramref name="key"/>" ("{0} (not saved)") the name alone is cut, the
        /// words after it kept whole (the replica: "a long name cut with '...', '(not saved)' whole").
        /// </summary>
        private string Fit(string name, string key)
        {
            string whole = key != null ? Localization.Get(key, name) : name;
            float scale = _drop != null ? _drop.textScale : 0.8f;
            if (_ui == null || _ui.Measure(whole, scale) <= _room)
                return whole;

            for (int n = name.Length - 1; n > 0; n--)
            {
                string cut = TextCut.Whole(TextCut.First(name, n)) + "...";
                string text = key != null ? Localization.Get(key, cut) : cut;
                if (_ui.Measure(text, scale) <= _room)
                    return text;
            }

            return key != null ? Localization.Get(key, "...") : "...";
        }

        /// <summary>A preset picked in the list: applied, or asked about first (<see cref="Pick"/>); what the row shows follows a frame later (never inside the list's own click).</summary>
        private void Picked(int value)
        {
            try
            {
                Pick(_target, value);
            }
            catch (Exception e)
            {
                Log.Error("preset row: picking a preset failed", e);
            }

            _resync = true;
        }

        /// <summary>The stand-in for the dropdown: each click picks the next preset.</summary>
        private void Cycle()
        {
            int[] presets = PlacementPreset.ChoiceValues();
            if (presets.Length == 0)
                return;

            PresetShown shown = PlacementPreset.Shown(_target);
            int at = shown.State == PresetState.Preset ? Array.IndexOf(presets, shown.Value) : -1;
            Picked(presets[(at + 1) % presets.Length]);
        }

        /// <summary>
        /// A preset picked for a window (the dropdown, its reset icon): applied at once when the
        /// window's settings make a preset now (nothing is lost: picking that one again puts it
        /// back), else asked about first -- the settings kept in no preset would be thrown away.
        /// </summary>
        public static void Pick(PresetTarget target, int value)
        {
            PlacementValues values;
            if (target == null || !target.Ready || !PlacementPreset.TryValues(value, out values))
                return;

            PresetShown shown = PlacementPreset.Shown(target);
            if (shown.State == PresetState.Preset)
            {
                if (shown.Value != value)
                    ApplyNow(target, value);
                return;
            }

            string to = PlacementPreset.Name(value);
            string question = shown.State == PresetState.NotSaved
                ? Localization.Get("Preset.Confirm.Discard", shown.Name, to)
                : Localization.Get("Preset.Confirm.Replace", to);

            try
            {
                ConfirmPanel.ShowModal(Mod.DisplayName, question, (component, result) =>
                {
                    if (result != 1)
                    {
                        Log.Msg("presets: picking " + PlacementPreset.LogName(value) + " for " + target.Who + " cancelled; its changes kept");
                        SettingsCatalog.RefreshAllUIs();
                        return;
                    }

                    try
                    {
                        ApplyNow(target, value);
                    }
                    catch (Exception e)
                    {
                        Log.Error("presets: applying " + PlacementPreset.LogName(value) + " failed", e);
                    }
                });
            }
            catch (Exception e)
            {
                // Nothing is thrown away without an answer.
                Log.Error("Could not ask before picking the preset, so it was not picked.", e);
            }
        }

        /// <summary>
        /// The row's reset icon (the author, 2026-11-30, in game: "it shouldn't reset to With pole,
        /// it should reset to the preset that was selected and changes were made after on"): the
        /// preset remembered, its values put back after asking (Preset.Confirm.Revert: the changes
        /// are kept nowhere). None remembered: With pole, as a pick. Nothing while the settings are
        /// a preset's own (the icon is faded then).
        /// </summary>
        public static void Revert(PresetTarget target)
        {
            if (target == null || !target.Ready)
                return;

            PresetShown shown = PlacementPreset.Shown(target);
            if (shown.State == PresetState.Preset)
                return;

            int pick = target.Pick();
            PlacementValues values;
            if (!PlacementPreset.TryValues(pick, out values))
            {
                Pick(target, PlacementPreset.Default);
                return;
            }

            try
            {
                ConfirmPanel.ShowModal(Mod.DisplayName, Localization.Get("Preset.Confirm.Revert", PlacementPreset.Name(pick)), (component, result) =>
                {
                    if (result != 1)
                    {
                        Log.Msg("presets: reverting " + target.Who + " to " + PlacementPreset.LogName(pick) + " cancelled; its changes kept");
                        SettingsCatalog.RefreshAllUIs();
                        return;
                    }

                    try
                    {
                        ApplyNow(target, pick);
                    }
                    catch (Exception e)
                    {
                        Log.Error("presets: reverting to " + PlacementPreset.LogName(pick) + " failed", e);
                    }
                });
            }
            catch (Exception e)
            {
                // Nothing is thrown away without an answer.
                Log.Error("Could not ask before reverting the preset, so nothing changed.", e);
            }
        }

        private static void ApplyNow(PresetTarget target, int value)
        {
            PlacementPreset.Apply(target, value);
            SettingsCatalog.RefreshAllUIs();
        }

        // ---- the buttons ---------------------------------------------------------------------------

        private void RefreshButtons(PresetShown shown)
        {
            bool unsaved = shown.State == PresetState.Unsaved;
            bool notSaved = shown.State == PresetState.NotSaved;
            bool builtIn = shown.State == PresetState.Preset && PlacementPreset.IsBuiltIn(shown.Value);
            bool own = shown.State != PresetState.Unsaved && PlacementPreset.Own(shown.Value) != null;

            // Save writes into the player's preset showing "(not saved)" only. An unsaved new preset
            // has nothing to save into: Save greyed, Save as lit instead (the author, 2026-11-30, in
            // game: "there are two buttons that do the same thing ... disable the Save button in this
            // case, and keep the Save as"). Greyed, its tooltip says why: a built-in one changed, or none.
            bool fromBuiltIn = unsaved && PlacementPreset.IsBuiltIn(_target.Pick());
            SetButton(_save, ref _saveState, notSaved, notSaved && !_naming,
                      Localization.Get(unsaved ? (fromBuiltIn ? "Preset.CantSave" : "Preset.UseSaveAs")
                                       : builtIn ? "Preset.CantSave" : "Preset.SaveTo"));
            SetButton(_saveAs, ref _saveAsState, true, _naming || unsaved, Localization.Get("Preset.SaveNew"));
            SetButton(_delete, ref _deleteState, own, false, Localization.Get(builtIn ? "Preset.CantDelete" : "Preset.Delete"));
        }

        /// <summary>A button on (clickable) or faded (its tooltip still there), lit or not -- set only when it changed.</summary>
        private void SetButton(UIButton button, ref int state, bool on, bool lit, string tooltip)
        {
            if (button.tooltip != tooltip)
                button.tooltip = tooltip;

            int now = (on ? 1 : 0) | (lit ? 2 : 0);
            if (state == now)
                return;

            state = now;
            _ui.SetAccent(button, false); // its own sprites back (a faded one had no hover)
            PanelLook.SetLit(_ui, button, lit);
            button.opacity = on ? 1f : Greyed;
            if (!on)
            {
                // No hover over a faded button: it does nothing.
                button.hoveredBgSprite = button.normalBgSprite;
                button.pressedBgSprite = button.normalBgSprite;
            }
        }

        private bool IsOn(int state)
        {
            return (state & 1) != 0;
        }

        /// <summary>Save: the settings into the player's preset showing "(not saved)" (greyed otherwise: an unsaved new preset is Save as's).</summary>
        private void SaveClicked()
        {
            if (_toggleOff)
            {
                _toggleOff = false;
                if (_naming)
                    StopNaming();
                return;
            }

            if (!IsOn(_saveState))
                return;

            PresetShown shown = PlacementPreset.Shown(_target);
            SavedPreset own = shown.State == PresetState.NotSaved ? PlacementPreset.Own(shown.Value) : null;
            if (own == null)
                return;

            // The other window showing this preset as it was keeps those values, now no longer the
            // preset's: "(unsaved preset)" there, not "X (not saved)" (its Save would write them back).
            PresetTarget other = PresetTarget.Other(_target);
            bool otherShowed = other.ShowsSaved(own.Name);

            var preset = new SavedPreset { Name = own.Name, Values = ValuesNow(), Extra = own.Extra };
            if (!SavedPresets.Store(preset))
            {
                Loader.Show(Localization.Get("Presets.SaveFailed"));
                return;
            }

            _target.Remember(PlacementPreset.UserBase + SavedPresets.IndexOf(preset.Name));
            if (otherShowed)
                other.Forget();
            Log.Msg("presets: " + _target.Who + "'s settings saved over '" + preset.Name + "'" +
                    (otherShowed ? "; " + other.Who + " showed it as it was: no preset picked there now" : ""));
            SettingsCatalog.RefreshAllUIs(); // listed again there (SavedPresets.Version moved)
        }

        /// <summary>Save as: the name field in the dropdown's place, or (pressed while it is open) closed again.</summary>
        private void SaveAsClicked()
        {
            if (_toggleOff)
            {
                _toggleOff = false;
                if (_naming)
                    StopNaming();
                return;
            }

            StartNaming();
        }

        /// <summary>Delete: the player's preset showing, after asking. Flags placed with it stay as they are.</summary>
        private void DeleteClicked()
        {
            if (!IsOn(_deleteState))
                return;

            PresetShown shown = PlacementPreset.Shown(_target);
            SavedPreset own = shown.State != PresetState.Unsaved ? PlacementPreset.Own(shown.Value) : null;
            if (own == null)
                return;

            string name = own.Name;
            try
            {
                ConfirmPanel.ShowModal(Mod.DisplayName, Localization.Get("Presets.DeleteConfirm", name), (component, result) =>
                {
                    if (result != 1)
                        return;

                    if (!SavedPresets.Delete(name))
                    {
                        Loader.Show(Localization.Get("Presets.SaveFailed"));
                        return;
                    }

                    SettingsCatalog.RefreshAllUIs();
                });
            }
            catch (Exception e)
            {
                // Nothing is deleted without an answer.
                Log.Error("Could not ask about deleting the preset, so nothing was deleted.", e);
            }
        }

        /// <summary>
        /// The window's settings as a preset keeps them: its holds as the row keeps them (FlagMaker.xml's
        /// reading masks them too), every number within its row's range (PlacementPreset.Clamped: what
        /// is written is read back; a selected flag's pole can be under 1 m or over 200 m).
        /// </summary>
        private PlacementValues ValuesNow()
        {
            PlacementValues values = _target.Now();
            values.Held &= FlagHold.All;

            bool clamped;
            values = PlacementPreset.Clamped(values, out clamped);
            if (clamped)
                Log.Msg("presets: " + _target.Who + "'s settings brought within the rows' ranges to be saved (" + PlacementPreset.Describe(values) + ")");

            if (!PlacementPreset.Fits(values))
                Log.Warn("presets: " + _target.Who + "'s settings are outside a row's range (" + PlacementPreset.Describe(values) +
                         "): saved, but the next read of " + SavedPresets.FileName + " will leave this preset out");
            return values;
        }

        // ---- the name field ------------------------------------------------------------------------

        private void StartNaming()
        {
            if (_naming)
                return;

            try
            {
                _naming = true;
                _cancelPending = false;
                _invalidUntil = -1f;
                if (_drop != null)
                    _drop.Hide();
                if (_cycle != null)
                    _cycle.Hide();

                _field.text = string.Empty;
                _field.textColor = _ui.Theme.FieldText;
                _field.Show();
                _field.Focus();
                ShowHint();
                RefreshNow();
            }
            catch (Exception e)
            {
                Log.Error("preset row: could not open the name field", e);
                StopNaming();
            }
        }

        /// <summary>Enter: a new preset of the player's under that name, picked; a name that cannot be used turns red, the field stays.</summary>
        private void Submitted(string text)
        {
            // Enter unfocused the field first (OnSubmit): that was no click elsewhere.
            _cancelPending = false;
            if (!_naming)
                return;

            string name = SavedPresetFile.Sanitise(text);
            if (name.Length == 0)
            {
                StopNaming();
                return;
            }

            if (PlacementPreset.IsBuiltInName(name))
            {
                Refuse("Preset.NameBuiltIn");
                return;
            }

            if (SavedPresets.Find(name) != null)
            {
                Refuse("Preset.NameTaken");
                return;
            }

            var preset = new SavedPreset { Name = name, Values = ValuesNow() };
            if (!SavedPresets.Store(preset))
            {
                StopNaming();
                Loader.Show(Localization.Get("Presets.SaveFailed"));
                return;
            }

            _target.Remember(PlacementPreset.UserBase + SavedPresets.IndexOf(name));
            Log.Msg("presets: " + _target.Who + "'s settings saved as the new preset '" + name + "'");
            StopNaming();
            SettingsCatalog.RefreshAllUIs(); // listed again there (SavedPresets.Version moved)
        }

        /// <summary>A name that cannot be used: in red, the reason in the field, the field open again.</summary>
        private void Refuse(string key)
        {
            _field.textColor = _ui.Theme.Invalid;
            _invalidUntil = Time.realtimeSinceStartup + InvalidShownFor;
            _hint.text = Localization.Get(key);
            _hint.textAlignment = UIHorizontalAlignment.Right;
            _ui.Paint(_hint, _ui.Theme.Warning);
            _hint.isVisible = true;
            _field.Focus();
        }

        /// <summary>The field's words: the hint while it is empty, nothing once a name is typed (a refusal shows until it times out).</summary>
        private void ShowHint()
        {
            if (_hint == null || _invalidUntil >= 0f)
                return;

            _hint.text = Localization.Get("Preset.Naming");
            _hint.textAlignment = UIHorizontalAlignment.Left;
            _ui.Paint(_hint, _ui.Theme.Status);
            _hint.isVisible = _field.text.Length == 0;
        }

        private void StopNaming()
        {
            _naming = false;
            _cancelPending = false;
            _invalidUntil = -1f;
            if (_field.hasFocus)
                _field.Unfocus();
            _field.Hide();

            if (_drop != null)
                _drop.Show();
            if (_cycle != null)
                _cycle.Show();

            _resync = true;
        }
    }
}
