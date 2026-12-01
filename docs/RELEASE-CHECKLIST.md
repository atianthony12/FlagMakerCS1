# Release checklist — Steam Workshop (Flag Maker: item 3846794625, published 2026-11-27)

Flag Maker 1.0.0 went up on 2026-11-27:
[Workshop item 3846794625](https://steamcommunity.com/sharedfiles/filedetails/?id=3846794625),
GitHub release `v1.0.0`. **Every release from now on is an UPDATE of that one item**, published
from the subscribed Workshop copy (see "6. Publish the update": a Share from the local folder would
make a second item). What the first upload took is kept at the end, for the record.

Made 2026-10-22 from Volumetric Weather's and Real Glass's checklists (`..\VolumetricClouds\docs\
RELEASE-CHECKLIST.md`, `..\RealGlass\docs\RELEASE-CHECKLIST.md`): the facts about the game's
upload flow were read from its IL for Volumetric Weather (`WorkshopModUploadPanel`, `PluginInfo`,
`WorkshopHelper`) and hold for every mod of the game.

**One command checks almost all of it:**

```
powershell -NoProfile -ExecutionPolicy Bypass -File tools\release.ps1 -DryRun
```

It changes nothing and lists every problem (a real run stops at the first): the game closed, the
tree committed, ModsLibCS1 pinned and pushed, `Mod.Version` 1.0.0 or later and not a tag yet,
`CHANGELOG.md` dated, no personal name in the repo's files, every platform's bundle built from the
shader sources as they stand, the Workshop texts and image there, then the build, what the DLL
embeds, the five shipped files, `bundle-apis.ps1` on all three bundles (real code for **Direct3D 11,
OpenGL Core and Metal**) and the tests -- settings, localization, cloth, Line Tool, **Metal**
(Apple's compiler on every shipped Metal program), **AMD** (AMD's compiler on every shipped
Direct3D 11 program, five chip generations) and **Dynamic Resolution** (the Unity 5.6 editor run).
**All of it runs for every release, whether or not the round touched a shader or the rendering**: a
release is never shipped without them (Real Glass's 2026-10-22 release broke on every Mac on a
shader `test-metal` would have caught; Real Glass 2.0.0 lost its reflections under Dynamic
Resolution). About half an hour, most of it the AMD check (23 minutes here: the older chips take
one program at a time). It never builds under a running game, dry run or not: the build deploys.
Without `-DryRun` it copies the five files into the subscribed Workshop folder, reads them back,
and parks the local copy (`$workshopId` in the script is set: 3846794625).

## 1.0.1 (released 2026-12-01)

- release.ps1 passed every step (Metal 55 programs, AMD 275 on five chips with no spills, Dynamic
  Resolution 0.0114 / 0.0030 / 0 on D3D11 and OpenGL Core) and staged build 1.0.1.24813, which
  loaded in a city with no warning before the upload.
- Workshop update 12:30 UTC: Steam's GetPublishedFileDetails gives 7,779,820 bytes (the five files),
  public, one item; the change note is on the item's change notes page; the subscribed folder is
  byte-identical to the GitHub zip after the sync. The item's description kept its text, with no
  version banner: the author's call 2026-12-01, "we no longer add the version banner in the
  description" (the banner taken out of `Workshop/Description.bbcode.txt` too).
- Tag `v1.0.1` (annotated, 08364d8) and the GitHub release (`FlagMaker-1.0.1.zip`), Latest. An
  earlier GitHub release of 1.0.1 (build 1.0.1.19087) was pulled the same day for two fixes.
- The local copy is parked at `Cities_Skylines\RealFlag-dev-parked`; a deploy makes
  `Addons\Mods\RealFlag` again (two copies load while the Workshop item is enabled).

## Where each piece lives

| Piece | Defined where | Notes |
| --- | --- | --- |
| Mod name and version in Content Manager | `Mod.DisplayName`, `Mod.Version` in `RealFlag/Mod.cs` | "Flag Maker 1.0.1". 0.x was the development series: release.ps1 refuses it, and a version that is a tag already |
| Mod description in Content Manager | `Mod.Description` in `RealFlag/Localization/en.xml` | "Fully animated, customizable flags" |
| Button icon | `RealFlag/Resources/FlagIcon.png` | Embedded; 72 × 72, white on clear, drawn from `FlagIcon.lucide.txt` by `ModsLibCS1\tools\make-button-icon.ps1` |
| Workshop title | On the item: **Flag Maker** | The Update panel pre-fills it from Steam. (The first upload's Share panel pre-filled the folder's name, `RealFlag`.) |
| Workshop description | `Workshop/Description.bbcode.txt`, pasted into the panel | BBCode, not Markdown. Steam caps it at 8000 characters, counting each line break twice and each apostrophe as `&#39;` (5): `tools\bbcode-preview.html` previews and counts it Steam's way, release.ps1 checks it. No version banner (the author, 2026-12-01: "we no longer add the version banner in the description"); Features gains a new feature's NAME |
| Change note | `Workshop/ChangeNotes/<version>.bbcode.txt` | Pasted into the same panel. The author's fixed shape: `[h1]Version X.Y.Z[/h1]`, then New / Fixed / Changed / Removed lists, only those that apply; concise |
| Preview image | `Workshop/PreviewImage.png` | 512 × 512 PNG, under 1 MB. An update keeps the item's image unless a new one is dropped into the new STAGING folder. A copy in the mod folder is never used as the preview |
| Screenshots | The item's Steam page, *Add/Edit images* (masters in `Workshop/Screenshots/`, seven) | 1920 × 1080 or larger, 16:9, each under 1 MB (JPEG ~90) |
| Required items, visibility, tags | The item's Steam page | Harmony `2040656402`. The game sends one tag, `Mod` |
| The Workshop item's id | `$workshopId` in `tools\release.ps1`, README, CHANGELOG | 3846794625 |

## Specifications (Volumetric Weather's, verified there)

- **PreviewImage.png**: exactly that name (`Path.Combine(stagingPath, "PreviewImage.png")`), at the
  root of `WorkshopStagingArea\<GUID>\` over the default the game wrote; square, read at a ~270 px
  thumbnail first: one clear image, the name large enough to survive it, no fine text. sRGB,
  8-bit; transparency is pointless (a dark page).
- **Screenshots**: in-game at the normal resolution, UI hidden where the shot is about the flags;
  the first one shows beside the description. Video is a linked YouTube URL, not an upload.
- **Text**: the description and change notes are BBCode -- `[h1]`, `[b]`, `[i]`, `[url=…]`,
  `[list]`/`[*]`, `[img]`. One line per paragraph: Steam keeps every line break.

## 1. Code and content

- [ ] `Mod.Version` the new version (`RealFlag/Mod.cs`), not a tag yet.
- [ ] `CHANGELOG.md`: `## X.Y.Z — unreleased` dated (`## X.Y.Z — 2026-..-..`) when the build is
      final; the next change opens the next `— unreleased`.
- [ ] **All three bundles** built after the last shader edit (`.\build-bundle.ps1`, no `-Only`):
      `-Only win` while iterating leaves the Mac and Linux ones stale. build-bundle.ps1 records
      what each was built from in `RealFlag\Resources\bundles-built-from.txt`; release.ps1 refuses
      any line that does not match `tools\bundle-sources.ps1`'s hash of every `.shader`/`.cginc`
      under `UnityProject\Assets\RealFlag` and `BundleBuilder.cs`. (Last built 2026-11-27, for
      1.0.0. A round with no shader edit needs no rebuild: the hashes still match.)
- [ ] `tools\bundle-apis.ps1` on each bundle (release.ps1 runs it): every shader with real code for
      every API (win D3D11 + OpenGL Core, linux OpenGL Core, mac Metal + OpenGL Core), no "not"
      that HLSLcc made never false, no Metal sampler past slot 15.
- [ ] **Metal**: `tools\test-metal.ps1` passes. Unity 5.6 ships Metal as source and the Mac compiles
      it when the shader loads; one program it refuses and the whole shader is unsupported, and the
      mod stands down there (Real Glass 1.1.2 did, on every Mac). Needs Apple's Metal Developer
      Tools for Windows (installed in `Program Files\Metal Developer Tools`; `-Metal` / `RF_METAL`).
      (2026-11-27: 55 programs of 3 shaders compile.)
- [ ] **AMD**: `tools\test-amd.ps1` passes -- `docs\AMD-COMPILE-CHECK.md` (the baseline, what to
      do when it fails). Needs Radeon GPU Analyzer (`Documents\Projects\RGA`; `-Rga` / `RF_RGA`).
      (2026-11-27: 275 programs on RX 7000, RX 9000, RX 6000, RX 5000 and Vega, no spills.)
- [ ] **Dynamic Resolution and Lumina** (every release, the author's call 2026-11-20; release.ps1 runs
      it): `gpu-render -DynRes "0.5,1.5,0.5+1.5,1"` in the Unity 5.6 editor on D3D11 and OpenGL Core
      (`-GLCore`), a pole with ropes, a concrete block and the Galvanized finish, each render compared
      with the plain run -- `-DrawOn all` (the mod's own way: every render shows the flag and pole, the
      frame within 0.03 of the plain one, 1.0 identical) and `-DrawOn game` (ropes, shadow and the
      cloth's coverage pictured alone). The gate shoots at `-Times 10` and refuses a plain shot with
      under 20 px of shadow. Report its numbers before staging. (2026-11-27: frame differences
      0.0114 at 50%, 0.0030 at 150%, 0.0000 at 100%, both APIs; the 11-15 bug, `-DrawOn main`,
      stops it: cloth and pole 0%.)
- [ ] `tools\test-cloth.ps1`, `test-settings.ps1`, `test-localization.ps1`, `test-linetool.ps1` pass
      (release.ps1 runs them on the deployed DLL), and `test-gamecheck.ps1` against the installed
      game. test-linetool holds what LineFlags reflects to the Workshop's Line Tool: an update there
      would hide the rows without a word.
- [ ] Defaults reviewed: a ball-top pole (the "With pole" preset), the United Nations' flag, the
      game's wind, Cloth detail High (32), self-collision and "keeps off buildings" on, freeze when
      paused on, freeze when creating or editing on, Snapping on, detailed logging OFF, Panel look
      Frosted, the mod icon in Unified UI.
- [ ] Languages: en, es, fr, zh complete (`test-localization.ps1` lists any text still in English),
      with the countries' names (`Localization\Countries`, `tools\fetch-country-names.ps1`). A new
      flag code needs a run of that script, or it stays English in its language.
- [ ] No personal name in the repo's files but README.md and LICENSE (release.ps1 checks it).
- [ ] CLAUDE.md and the plans are never committed (`.gitignore` has `/CLAUDE.md`); no token
      patterns or e-mail addresses in the history while the repository is, or goes, public.

## 2. Verified in the game

- [ ] **One copy running**: the dev copy (`Addons\Mods\RealFlag`) and the subscribed Workshop copy
      both load if both are there -- every flag drawn twice, each copy saving its own designs. Test
      a dev build with the Workshop item disabled; the release build is tested in the subscribed
      folder, the local copy parked (release.ps1 parks it).
- [ ] The release build itself loaded in a city on Windows, the log read by Claude: the first
      line's version, the shader bundle loaded, no ERROR/WARN but the expected, the "other mods
      patching" line, Move It's and Procedural Objects' patch lines.
- [ ] The rounds since the last release, seen (CLAUDE.md's "To see" lists).
- [ ] A city saved by the last release loads with every flag, its design and height (the save's
      formats are append only: Invariant 3), and saves again.
- [ ] **OpenGL, every release that changed a shader**: the game started with `-force-glcore` (Render
      It! off: its post-processing is D3D11-only) runs the Linux code path. Nothing offline compiles
      GLSL as a driver would: `bundle-apis.ps1` only proves the code is there.
- [ ] The Mac, if one is at hand (the first player's log: "shader bundle loaded: mac ... on Metal").

## 3. The folder that gets uploaded

An update uploads the SUBSCRIBED folder,
`C:\Program Files (x86)\Steam\steamapps\workshop\content\255710\3846794625`, as it stands:
release.ps1 copies the release build's files into it and reads them back.

- [ ] Exactly five files (release.ps1 checks it, the four besides the DLL byte-identical to the
      repo's): `FlagMaker.dll`, `UnifiedUILib.dll`, `CitiesHarmony.API.dll`, `MoveItIntegration.dll`
      and `THIRD-PARTY-NOTICES.md` (MIT asks for its notice "in all copies", and a GitHub link is
      not with the distribution). No PDB, no subfolder. UnifiedUILib.dll and MoveItIntegration.dll
      must ship: our code references their types, and the game resolves a reference by NAME among
      the assemblies already loaded; Unified UI the mod and Move It the mod stay optional.
- [ ] The build in that folder is the one tested in step 2: any `dotnet build` after it makes
      another build number (and deploys to `Addons\Mods\RealFlag`: a second copy).

## 4. Images

- [ ] `Workshop/PreviewImage.png`, 512 × 512, under 1 MB (release.ps1 checks it). Only dropped into
      the staging folder when it changed.
- [ ] New screenshots only for what a release adds that is worth showing (masters in
      `Workshop/Screenshots/`).

## 5. Text

- [ ] `Workshop/Description.bbcode.txt`: NO version banner (the author, 2026-12-01); Features gains the NAME
      of each new feature (a detail only if needed; small things stay in the change note). Volumetric
      Weather's format (Requirements / How to use / Features / Performance / Compatibility / Source
      code / Reporting a bug), within 8000 characters Steam's way. The compatibility lines CLAUDE.md
      keeps: Extended Managers Library / Prop Anarchy's larger limit not supported yet (Flag Maker
      stands down, designs kept); Mac and Linux new and experimental; flags placed by other tools
      (Find It, Picker) get the new flag's design; removing the mod loses a city's flags only if
      it is saved without it.
- [ ] `Workshop/ChangeNotes/<version>.bbcode.txt`, from CHANGELOG.md's entry.

## 6. Publish the update

A mod's published file id comes from **its folder name**: `PluginInfo`'s constructor takes
`Path.GetFileNameWithoutExtension` of the mod path, so the subscribed item in
`…\content\255710\3846794625` knows its id, while the local folder called `RealFlag` has
`PublishedFileId.invalid`. With an invalid id the panel calls `CreateItem` -- **a brand-new
Workshop item** (`WorkshopModUploadPanel.OnShare`). Only a folder that knows its id goes to
`UpdateItem`, and the panel then pre-fills the title and description from Steam.

So `tools\release.ps1` (no `-DryRun`) passes -- it copies the five files into the subscribed
folder, reads them back, and parks the local copy at `Cities_Skylines\RealFlag-dev-parked` so no
Share button can appear -- then by hand:

1. Skyve (or Content Manager): the Workshop item enabled.
2. Launch the game and load a city on that build; Claude reads the log.
3. Content Manager → **Mods** → Flag Maker: the button must read **UPDATE**. If it reads
   **Share**: STOP -- that is the local copy, and it would make a second item.
4. The description (if it changed) and the new change note pasted in; **Update**.
5. The Steam page still shows ONE item (3846794625), with the new change note.

## 7. After publishing

- [ ] The files Steam serves: `steamapps\workshop\content\255710\3846794625` byte-identical to the
      uploaded ones after Steam has synced.
- [ ] Tag `vX.Y.Z` (annotated) on the uploaded build's commit, pushed; then the **GitHub release**:
      a zip of exactly the five uploaded files in a `FlagMaker/` folder (ALWAYS FlagMaker, never
      RealFlag: the author's call 2026-11-27; forward-slash entries, not PowerShell 5.1's
      Compress-Archive, whose backslashes break other unzippers), notes = what the version
      brings + a link to `CHANGELOG.md` at the tag + how to install by hand (the folder into
      `Addons\Mods`, Harmony `2040656402` subscribed), latest.
      `gh release create vX.Y.Z FlagMaker-X.Y.Z.zip --title "Flag Maker X.Y.Z" --notes-file ... --latest`
      The tag must be on GitHub first: with no remote tag, `gh` makes one at main's tip.
- [ ] Open the next `## X.Y.Z — unreleased` in CHANGELOG.md.
- [ ] CLAUDE.md's "Where it stands": the release, the build number, what is parked where. A deploy
      after it makes `Addons\Mods\RealFlag` again: two copies until one is disabled.

## The first upload (done 2026-11-27, for the record)

1.0.0 was shared from the local folder, the only time a Share is right: the game made
`WorkshopStagingArea\<GUID>\` with its own `PreviewImage.png` and the mod folder under `Content\`;
ours was dropped over that image; the title typed over the folder's name (`RealFlag` -> **Flag
Maker**); the description and the change note pasted in. The item is live the moment the upload
finishes (the panel has no visibility control). Then: the id into `tools\release.ps1`, README and
CHANGELOG; the local copy parked; tag `v1.0.0` and the GitHub release (its zip first went out with
a `RealFlag/` folder and was replaced: always `FlagMaker/`).

On the Steam page, the author's to keep true:

- [ ] *Add/Remove Required Items* → Harmony, `2040656402`.
- [ ] Screenshots; tags beyond `Mod`; the description renders (lists, links).
- [ ] Visibility **Public**. (A fetched Workshop page's "This item has been removed from the
      community" sentence is a hidden template on every page: nothing to act on.)
- [ ] The GitHub repository the description links (`atianthony12/FlagMakerCS1`) public, or the
      link taken out. ModsLibCS1 is public; its pinned commit must be pushed (release.ps1 checks
      it) or a clone cannot build and GitHub shows the submodule as a 404.
