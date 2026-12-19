# Changelog

Notable changes to Flag Maker. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/). Each Workshop upload is one version
below; the mods list shows it after the mod's name, and the first line of `FlagMaker.log` gives
it with the exact build. The version is `Mod.Version` in `RealFlag/Mod.cs` (0.x while in
development). On the Steam Workshop:
[Flag Maker](https://steamcommunity.com/sharedfiles/filedetails/?id=3846794625).

## 1.0.2 — unreleased

### Fixed

- **Transparency** in the Image window is there for every picture, not only one that can have
  see-through parts: with a JPG zoomed out so it doesn't cover the whole flag, pick **Color** to
  choose the color around it.

## 1.0.1 — 2026-12-01

### New

- **Freeze flags when creating or editing** (on by default; the Settings tab and the options page):
  the flag you are placing and the one you have selected are held **Flat**, whatever their Motion,
  so you see the whole design while you work on it. Each moves as its Motion says again once placed
  or let go; a Loop flag's loop is still recorded meanwhile.
- **Snapping** (on by default; the New flag window): on, a new flag stands on whatever is under
  your mouse, as before: a roof, a road, a bridge or the ground. Off, it always stands on the
  ground, and Snap to walls and Snap to edges are greyed out.
- **Your own presets**, saved right from the **Preset** row: save the setup (how the flag hangs,
  its pole and its size, never its design) as a preset of your own, save your changes into it, or
  delete it. Your presets show in the dropdown after the three built-in ones, which can't be
  changed. They are kept in `FlagMaker\Presets.xml`, for every city.
- **A fill color for your pictures' see-through parts** (the Image window): pick **Color** under
  **Transparency** and the see-through parts show a color of your choice. It starts as the picture's
  most common color; change it with the color picker, or take one from the picture with the
  eyedropper.
- **The selected flag has a Preset row too**, the same as the New flag window's: a preset sets the
  flag's hang, pole and size in one undo step, never its design.
- **Edit flags after placing** (off by default; the Settings tab and the options page): the flag
  you just placed is selected, ready to change or move.

### Changed

- **Placing a flag closes the New flag window** and the panel shows your flags again (with **Edit
  flags after placing** on, the new flag is selected). Click **+ New flag** again for the next one.
- **The Preset row**: no more **Custom** entry. Change a preset of yours and it shows "(not saved)"
  after its name; change a built-in one and it shows **(unsaved preset)**. **Save**, **Save as** and
  **Delete** sit beside the dropdown. Picking another preset asks first when your setup isn't saved;
  the row's reset icon undoes your changes to the preset.
- **The Flagpole window** is in folding sections (Pole, Colors and finish, Ropes, Concrete block,
  Wear and tear), and its title is just **Flagpole**. The block's wear is under Wear and tear.
- **The Image window**: "See-through parts" is now **Transparency**, and "Show flag" is now **Color**:
  a picture's see-through parts show one color, the fill color, no longer the flag's pattern.
- **Back plate** is now **Keep off walls**, with a tooltip saying what it does.
- **Lock width and height** is a lock icon beside the Width slider's name.
- **Cut depth** shows only for a shape that has a cut.
- **The Flagpole button** is hidden for a flag hoisted from its top, which has no pole.
- The selected flag's **Go to**, **Copy** and **Delete** are smaller, in one row, with icons.
- **No more duplicate flags among the countries**: United States Minor Outlying Islands, Bouvet
  Island, Svalbard and Jan Mayen and Saint Martin are gone, each another country's flag a second
  time. A flag that had one is now that country's: the United States, Norway or France.

### Fixed

- Your saved patterns are no longer written over when `FlagMaker\Patterns.xml` could not be read.

## 1.0.0 — 2026-11-27

The first release.

### Flags

- **Cloth that waves in the wind**: every flag is a piece of cloth simulated as it hangs and
  flutters, drawn with a fabric shader in the game's own lighting (the sun and its shadows, street
  lights at night, fog), wet-looking in rain (**Wet in the rain**, on the Settings tab and the
  options page, sets how much).
- **Motion**, each flag its own: **Waving** (the default: the cloth simulated in the wind, keeping
  off the city), **Loop** (a few seconds of waving recorded once and played back by the graphics
  card, at almost no cost: for hundreds of flags; **Recapture** records another take), **Still**
  (one shape, held) or **Flat**. A loop flag flies along its own rotation, whatever the wind.
- **The game's wind** by default (stronger in rain and higher up), or your own speed and gusts on
  the Settings tab. With Volumetric Weather on, its wind: the strength of its weather or of its Now
  tab, and the gusts that bend its trees passing each flag. Either way the **Direction** is yours:
  along each flag's rotation (the default), one fixed direction, or the game's.
- **Gusts and eddies of many sizes** in that wind, from a street's width down to the flag's own: a
  flag changes its posture every few seconds instead of holding one, as calm or as wild as before.
- **Designs**: every country's and territory's flag, fifteen patterns in your colours (previewed,
  and saved under a name for any city), or your own pictures (a folder of PNG and JPEG files, cropped and zoomed in the Image window, never
  stretched); width and height from 0.5 to 30 m, any proportions from 1:5 to 5:1 (a country's flag
  too: stretched to fit, turned on a tall shape as a flag hung upright is shown); hoisted from its
  side or its top; how wavy, how much of the wind reaches it (**Wind effect**: a banner can hang
  and sway instead of standing out), how dark (30% to begin with).
- **Anchor points**: besides its hoist, a flag can be held by its top edge, its bottom edge, its
  far edge or its far corners, as a banner tied on more than one side.
- **Seven shapes**: rectangle, swallowtail, swallowtail and tongue, pennant, burgee, pointed or
  rounded, with a Cut depth. The cloth itself is cut: a swallowtail's tails flap apart, a pennant's
  point flies free, and the shadow is cut too.
- **Wear and tear**: any flag worn (faded, its fly frayed), torn (its fly ripped to tatters like a
  pirate's flag, pieces missing; **Torn edges** rips its top and bottom too), dirty (grime, rain
  streaks) or holed (bullet holes, burns, tears; through its shadow too), each flag its own.
- **A flagpole of the mod's own** if you want one: ball, flat, spear or cap top, one or two halyard
  ropes, your colours, thickness, tilt and lean, a Pole height (1 to 50 m), and a **Position on
  pole** to fly the flag lower, at half-mast say. The cloth keeps off its pole. A banner hoisted
  from its top has no pole.
- **Banner arms**: a flag on the mod's pole held by its top (or bottom) edge hangs from an arm out
  from the pole along that edge, as street banners do.
- **Four pole shapes on three bases, and Shine**: tapered, straight, sectional or fluted, on a
  flash collar, a decorative cast base or none; Shine from matte to a glossy coat that reflects the
  sky (Real Glass's live sky when it's on). **Worn**, **Rust**
  and **Dirt** on the pole (chipped paint, rust running down, grime up from the foot), every pole
  its own; the ropes braided, with a **Rope thickness**.
- **Concrete block**: a fourth base, the pole standing in a square, rounded or round block of
  concrete, with its own width, height, colour and **Block wear** (stains, grime, streaks, chipped
  edges).
- **Cap top**: a plain cylinder cap on the pole, in the pole's own colour.
- **Galvanized finish**: bare zinc instead of paint, its own grey with a faint crystal pattern,
  worn to pale dull patches; Shine from dull old zinc to bright new.
- **Keeps off the city**: roofs, walls, props and trees (Settings tab, on by default), with
  **Detailed building shapes** reading buildings as they are drawn -- cornices, frames, columns --
  not only their simple shapes. A banner hoisted from its top near a roof's edge hangs down the
  facade instead of lying on the roof, and its **Back plate** keeps it in front of the wall behind
  it.
- **Quality** (Settings tab): Low, Medium, High, Very high or Ultra sets the cloth's options at
  once, or Custom. **Cloth detail** goes from Low to Extreme, finer near the camera. With more flags
  in view than the CPU has time for, the smallest on the screen go coarser and slower first, so
  every flag keeps moving.
- **CPU threads for cloth** (Settings tab): Auto, or more threads for more flags at full detail.
- **Shared motion** (Settings tab, on by default): with many like flags in view, the smallest
  share one cloth's motion, each at its own delay, before any goes coarser. A crowd of six or more
  like flags always does, so a street or a roundabout full of them stays smooth.
- **Loop in big crowds** (Settings tab, on by default): with more waving flags in view than can
  move at once, those left over play a loop instead of standing frozen, and take their cloth up
  again when there is room.
- **Crowds placed as Loop**: past twenty waving flags close together, new flags there are placed
  as Loop, with a note in the New flag window (choose Waving again to keep them waving). Flags
  already placed are never changed.
- **Hundreds of flags**: a flag far out of view lets its cloth go after two minutes, and takes it
  up again from a like flag's shape when it comes back into view.
- **Loops kept on disk**: a loop is made once and kept in `FlagMaker\Loops` (up to 200 MB), so a
  city with loop flags shows them sooner the next time it loads. Delete the folder at any time.

### Placing and editing

- **+ New flag**: the flag follows the pointer and stands on what is under it; the right button
  turns it, Page Up and Page Down raise it. It starts from the last flag's settings. With **Snap to
  edges**, a banner hoisted from its top snaps to the roof's edge under the pointer, along it or out
  from it.
- **Presets** in the New flag window: **With pole** (the default), **Hanging on wall** (a short
  pole tilted out, 1.5 x 1 m) or **Banner** (a 6 m pole, 1.2 x 3 m, on its arm). With **Snap to walls** (on by default),
  a wall flag goes on the wall under the pointer, pointing straight out of it.
- **The Flags tab** lists the city's flags (a double click takes the camera to one); a selected
  flag carries handles to move, turn, tilt and lean it, and every design setting applies to it live.
  **Go to**, **Copy** (its design into the New flag window) and **Delete** (or the Del key; it asks
  first).
- **Undo and redo**: Ctrl+Z undoes and Ctrl+Y (or Ctrl+Shift+Z) redoes what you did to a flag
  with Flag Maker: moving, turning and raising it, every design and flagpole change, placing a
  flag and deleting one. One step per drag; up to 100 steps; not saved with the city.
- **A reset icon** on every setting puts it back to its default.
- **Line Tool**: with that mod on, the New flag window places rows of flags in a line, a curve,
  freeform or a circle, each flag previewed before the click.
- **Move It** moves, copies, pastes and undoes flags with their designs. Procedural Objects'
  conversion leaves flags as they are.

### The panel

- **Groups that fold**: a flag's settings sit under Design, Size and shape, Pole and placement,
  Movement and Wear and tear, each folding away; with no flag selected the panel is only the list.
- **Panel look**: Frosted glass, See-through, Blue or Vanilla.
- **The mod's icon** sits in Unified UI, on the Toolbar as a button of its own, or nowhere (the key
  still opens the panel): **Where to show mod icon** in the mod's options.
- **In four languages**: English, Spanish, French and Simplified Chinese, following the game's
  language or your choice in the options. The countries' names and their order are translated too,
  from the Unicode standard's list, and the search finds a country in your language or in English.

### Saved with the city

- Every flag's design and height is saved with the city. A city whose flags this copy cannot read
  is left untouched, and the mod stands down there with a message.
- A city saved while the mod was off has lost its flags (the game lets go of props it has no
  prefab for). With the mod back on, it runs in that city and lets the lost flags' designs go.

### Known at release

- **Extended Managers Library** (and Prop Anarchy's larger prop limit) is not supported yet: the
  mod stands down in such a city and keeps its flags' designs.
- **Mac and Linux** are new and experimental.
- Flags placed by other tools (Find It, Picker) get the New flag window's design.
