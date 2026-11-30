# Renders flags with the REAL cloth shader on this machine's GPU: Unity 5.6 (the editor that
# builds the bundles) steps the mod's own cloth and draws it through the same Graphics.DrawMesh +
# property block path the mod uses, in the game's legacy deferred lighting with a shadowing sun
# (UnityProject\Assets\Editor\FlagPreview.cs), and this script lays the frames out as a labelled
# contact sheet in tools\preview\out\<Name>.png.
#
#   powershell -NoProfile -ExecutionPolicy Bypass -File tools\preview\gpu-render.ps1
#   ... -Winds "0,2,4,8,16"        one row per wind speed (m/s at 10 m, the panel's)
#   ... -Patterns "0,1,2,3"        times one row per pattern value (FlagDesign.cs)
#   ... -Times "4,8,12"            one column per moment (seconds after the flag appears)
#   ... -Seq "12,0.05"             12 frames 0.05 s apart from the first -Times: the motion
#   ... -Night                     moonlight and a street lamp
#   ... -SunYaw 180                the sun behind the flag (the light through the cloth)
#   ... -Path forward              the forward path instead of the game's legacy deferred
#   ... -Bench 600                 no pictures: the cloth's cost per step in Unity's Mono
#   ... -Details "18,32"           one row per cloth detail (cells along; times the winds and patterns)
#   ... -Refines "1,4"             one row per drawn refinement (FlagMesh.Refine: drawn cells a cloth cell)
#   ... -NoSmooth                  the cloth's edges drawn as they are (ClothSurface.SmoothEdges off)
#   ... -NoCollide                 self-collision off (on in the game by default)
#   ... -NoSheet                   the frames alone, no contact sheet (a long -Seq for a video)
#   ... -Span 0                    the air's added mass down the hoist (FlagCloth.SpanwiseAir): 1 an ellipse with the drag
#                                  against the even inertia (the game's, the default), 0 even (before 2026-11-26), 2 the ellipse throughout
#   ... -Countries "fr,us,np"      countries' flags (their images) instead of -Patterns
#   ... -Darkness "0,20,40"        each design once per cloth darkness (percent, the panel's)
#   ... -Worn "0,0,0|60,40,30,50"  each design once per wear,dirt,holes[,torn[,torn edges]] (percent, the panel's); -WearSeed 0..255
#   ... -Sun 2.7                   the sun's intensity by day (1.3; Render It!'s "Sunny Default" has 2.7)
#   ... -Wet 1                     the game's ground wetness (_WeatherParams.w, 0..1): the cloth wet in rain
#   ... -Pole 1 -Ropes 2 -Thick 1 -PoleColours "#hex,#hex,#hex"   the mod's pole (1 ball, 2 flat, 3 spear, 4 cap)
#   ... -Poles "0,0,35,0,0,0|2,1,90,60,50,30,150"  each design once per pole look: profile (0 tapered, 1 straight,
#                                  2 sectional, 3 fluted), base (0 collar, 1 cast, 2 none, 3 block), shine, worn, rust, dirt
#                                  [, rope thickness] (percent); -RopeLook 0 a twist, 1 the texture
#   ... -Blocks "0,0.8,0.5|2,1.2,0.6,#8a8478,50"  each design once per concrete block (its base made a block):
#                                  shape (0 square, 1 rounded, 2 round), width, height (m)[, #colour[, wear %]]
#   ... -Finish "painted,galvanized"  each design once per pole finish
#   ... -Tilt 45 -Lean 0           the hoist's lean, degrees (a wall-mounted pole: 30-45)
#   ... -Hoist top                 hoisted from its top: a banner hanging from a crossbar
#   ... -Plate                     with -Hoist top: kept in front of its back plate (FlagCloth.SetPlate), its front -z
#   ... -Varied                    a waving flag in the varied air: gusts and eddies of several sizes (ClothJob.Varied),
#                                  as the game flies it with VariedWind on (off: as before 2026-11-14)
#   ... -Held 3                    held besides its hoist (FlagHold bits: 1 top, 2 bottom, 4 far edge, 8 far corners)
#   ... -Cuts "0,1,3,4:40"         each design once per cut (FlagCut: 0 rectangle, 1 swallowtail, 2 and tongue, 3 pennant,
#                                  4 burgee, 5 pointed, 6 rounded), a depth in percent after a colon (33 by default)
#   ... -Images "a.png,b.jpg" -ImageDir <folder>   pictures of the player's, laid on -Patterns' first pattern
#   ... -Crops "0.5,0.5,1,0|0.3,0.5,2,1"           each picture once per crop: the middle x,y on it, zoom, quarter turns
#   ... -Through                   their see-through parts show the fill, Color 1 (else cut out)
#   ... -Motion still              a flag that keeps one shape (StillPose; -Winds ignored): each -Times
#                                  column the shape after that many seconds of its breeze, "-1" its own
#                                  time (StillPose.StepsFor); "flat": laid flat
#   ... -Motions "waves,still,flat"  one row per motion (times the rest)
#   ... -Motion loop               a flag that plays a loop (ClothLoop.cs; -Winds ignored): baked whole, then each
#                                  -Times column a moment of the loop's clock, drawn by the shader from its texture.
#                                  -Times "-0.4" -Seq "8,0.1" straddles the seam (0 is the first frame);
#                                  -LoopCells 8: the grid drawn (cells along; 0 the finest); -WindShare 0.5: "Wind on it";
#                                  -LoopFile: through its file of the loops' folder (LoopFile) and back, in memory, before it is drawn
#   ... -Boxes "2.4,0,4,12,14"     buildings: boxes on the ground, middle x,z from the pole's foot, width
#                                  (x), depth (z), height; several with "|" -- the flag's SurfaceGrid
#   ... -Posts "-0.5,0,0.15,13"    props or trees: capsules at x,z, their radius and height (CapsuleSet)
#   ... -NoCity                    the cloth passes through them (as before the city was kept off)
#   ... -DynRes "0.5,1,1.5"        Dynamic Resolution / Lumina as they render the game's camera (DynResStandIn): the
#                                  scene's camera disabled, an empty stand-in tagged MainCamera rendering it by hand
#                                  into a target the screen x a factor; each listed factor a frame of its own, and
#                                  "0.5+1.5" one frame in which it renders twice (both mods on). Each moment gives a
#                                  column for the plain reference, then one per render, compared in "RF PREVIEW: DYNRES"
#                                  lines (coverage, shadow, difference, the pole's strands at the render's own size).
#                                  -DrawOn game (default: the meshes queued for the scene's camera) / main (Camera.main,
#                                  the stand-in) / all (null); -PixelRadius render (default: _RFPixelRadius set again at
#                                  each render's onPreRender) / frame (only from the screen, once a frame);
#                                  -Requeue: in a frame of two renders, the meshes queued again at the game camera's
#                                  onPreCull from its second render on (each render takes the camera's queue)
# The cloth and the sheet: -Length (m) -Proportion (height/length x 1000) -Waviness -Gusts
# -Elevation (m) -Colours "#hex,#hex,#hex"; the camera: -Yaw -Pitch -Dist (flag lengths away).

param(
    [int]$Width = 320,
    [int]$Height = 240,
    [string]$Winds = "6",
    [string]$Patterns = "5",
    [string]$Times = "8",
    [string]$Seq = "",
    [double]$Length = 3.0,
    [int]$Proportion = 667,
    [string]$Shapes = "",
    [double]$Waviness = 1.0,
    [double]$Gusts = 1.0,
    [double]$Elevation = 10.0,
    [string]$Colours = "",
    [switch]$Night,
    [double]$SunYaw = 35,
    [ValidateSet("deferred", "forward")][string]$Path = "deferred",
    [double]$Yaw = 0,
    [double]$Pitch = 8,
    [double]$Dist = 2.6,
    [int]$Bench = 0,
    [string]$Details = "18",
    [string]$Refines = "1",
    [switch]$NoSmooth,
    [switch]$NoCollide,
    [ValidateSet(0, 1, 2)][int]$Span = 1,
    [switch]$NoSheet,
    [string]$Countries = "",
    [string]$Darkness = "0",
    [string]$Worn = "0,0,0",
    [string]$Cuts = "0",
    [int]$WearSeed = 0,
    [double]$Sun = 1.3,
    [double]$Wet = 0,
    [double]$WetScale = 1,
    [int]$Pole = 0,
    [int]$Ropes = 2,
    [double]$Thick = 1.0,
    [string]$PoleColours = "",
    [string]$Poles = "",
    [string]$Blocks = "",
    [string]$Finish = "",
    [int]$RopeLook = 1,
    [double]$Tilt = 0,
    [double]$Lean = 0,
    [ValidateSet("side", "top")][string]$Hoist = "side",
    [switch]$Plate,
    [switch]$Varied,
    [int]$Held = 0,
    [string]$Images = "",
    [string]$ImageDir = (Join-Path $env:LOCALAPPDATA "Colossal Order\Cities_Skylines\FlagMaker\Images"),
    [string]$Crops = "0.5,0.5,1,0",
    [switch]$Through,
    [string]$Motion = "waves",
    [string]$Motions = "",
    [int]$LoopCells = 0,
    [double]$WindShare = 1.0,
    [switch]$LoopFile,
    # Metres added to the point looked at (the flag's middle), "x,y,z": "-1.5,1,0" is a 3 x 2 m flag's anchor.
    [string]$Look = "0,0,0",
    # The way the wind blows, degrees from the flag's heading: 180 blows it back over its pole.
    [double]$WindYaw = 0,
    [int]$Columns = 0,
    # Fabric overrides per row, cycling: "A=0.5|A=0.8" (FlagPreview.Fabric lists the keys).
    [string]$Fabric = "",
    # The city round the flag: boxes "x,z,w,d,h|...", posts "x,z,r,h|...", and whether it is kept off.
    [string]$Boxes = "",
    [string]$Posts = "",
    [switch]$NoCity,
    [string]$DynRes = "",
    [ValidateSet("game", "main", "all")][string]$DrawOn = "game",
    [ValidateSet("render", "frame")][string]$PixelRadius = "render",
    [switch]$Requeue,
    [switch]$GLCore,
    [string]$Name = "gpu",
    [string]$Unity = "C:\Program Files\Unity\Editor\Unity.exe"
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
$here = $PSScriptRoot
$root = Resolve-Path (Join-Path $here "..\..")
$project = Join-Path $root "UnityProject"
$out = Join-Path $here "out"
$frames = Join-Path $out "gpu-frames"
$log = Join-Path $project "gpu.log"
New-Item -ItemType Directory -Force $out, $frames | Out-Null
Get-ChildItem $frames -Filter "*.png" | Remove-Item -Force

if (-not (Test-Path $Unity)) { throw "Unity not found at $Unity" }

& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root "tools\sync-sim.ps1")

$inv = [Globalization.CultureInfo]::InvariantCulture
$env:RF_OUT = $frames
$env:RF_W = "$Width"
$env:RF_H = "$Height"
$env:RF_WINDS = $Winds
$env:RF_PATTERNS = $Patterns
$env:RF_TIMES = $Times
$env:RF_SEQ = $Seq
$env:RF_LENGTH = $Length.ToString($inv)
$env:RF_PROPORTION = "$Proportion"
# A country's flag flies at its own proportion unless -Proportion is given, or each of -Shapes
# (the cloth's proportions, 0 = its own; since 2026-11-10 a country's flag takes any shape).
$env:RF_PROPORTION_SET = if ($PSBoundParameters.ContainsKey('Proportion')) { "1" } else { "" }
$env:RF_SHAPES = $Shapes
$env:RF_WAVINESS = $Waviness.ToString($inv)
$env:RF_GUSTS = $Gusts.ToString($inv)
$env:RF_ELEVATION = $Elevation.ToString($inv)
$env:RF_COLOURS = $Colours
$env:RF_NIGHT = if ($Night) { "1" } else { "0" }
$env:RF_SUNYAW = $SunYaw.ToString($inv)
$env:RF_PATH = $Path
$env:RF_YAW = $Yaw.ToString($inv)
$env:RF_PITCH = $Pitch.ToString($inv)
$env:RF_DIST = $Dist.ToString($inv)
$env:RF_BENCH = "$Bench"
$env:RF_DETAILS = $Details
$env:RF_REFINES = $Refines
$env:RF_SMOOTH = if ($NoSmooth) { "0" } else { "1" }
$env:RF_COLLIDE = if ($NoCollide) { "0" } else { "1" }
$env:RF_SPAN = "$Span"
$env:RF_COUNTRIES = $Countries
$env:RF_DARKNESS = $Darkness
$env:RF_WORN = $Worn
$env:RF_CUTS = $Cuts
$env:RF_WEARSEED = "$WearSeed"
$env:RF_SUN = $Sun.ToString($inv)
$env:RF_WET = $Wet.ToString($inv)
$env:RF_WETSCALE = $WetScale.ToString($inv)
$env:RF_POLE = "$Pole"
$env:RF_ROPES = "$Ropes"
$env:RF_THICK = $Thick.ToString($inv)
$env:RF_POLECOLOURS = $PoleColours
$env:RF_POLES = $Poles
$env:RF_BLOCKS = $Blocks
$env:RF_FINISH = $Finish
$env:RF_ROPELOOK = "$RopeLook"
$env:RF_TILT = $Tilt.ToString($inv)
$env:RF_LEAN = $Lean.ToString($inv)
$env:RF_HOIST = $Hoist
$env:RF_PLATE = if ($Plate) { "1" } else { "0" }
$env:RF_VARIED = if ($Varied) { "1" } else { "0" }
$env:RF_HELD = "$Held"
$env:RF_IMAGES = $Images
$env:RF_IMAGEDIR = $ImageDir
$env:RF_CROPS = $Crops
$env:RF_THROUGH = if ($Through) { "1" } else { "0" }
$env:RF_LOOK = $Look
$env:RF_WINDYAW = $WindYaw.ToString($inv)
$env:RF_FABRIC = $Fabric
$env:RF_BOXES = $Boxes
$env:RF_POSTS = $Posts
$env:RF_CITY = if ($NoCity) { "0" } else { "1" }
$env:RF_MOTIONS = if ($Motions) { $Motions } else { $Motion }
$env:RF_LOOPCELLS = "$LoopCells"
$env:RF_WINDSHARE = $WindShare.ToString($inv)
$env:RF_LOOPFILE = if ($LoopFile) { "1" } else { "0" }
$env:RF_DYNRES = $DynRes
$env:RF_DRAWON = $DrawOn
$env:RF_PIXELRADIUS = $PixelRadius
$env:RF_REQUEUE = if ($Requeue) { "1" } else { "0" }

if (Test-Path $log) { Remove-Item $log -Force }
$sw = [Diagnostics.Stopwatch]::StartNew()
$unityArgs = @(
    "-batchmode", "-quit",
    "-projectPath", "`"$project`"",
    "-executeMethod", "FlagPreview.Render",
    "-logFile", "`"$log`"")
# -GLCore: the editor on OpenGL Core, the code a Windows game started with -force-glcore (and Linux) runs.
if ($GLCore) { $unityArgs += "-force-glcore" }
$p = Start-Process -FilePath $Unity -WindowStyle Hidden -Wait -PassThru -ArgumentList $unityArgs
"Unity ran for $([int]$sw.Elapsed.TotalSeconds) s, exit code $($p.ExitCode)"

$lines = Get-Content $log
$lines | Where-Object { $_ -match "RF PREVIEW|RF FRAME|RF BENCH|Shader error|Shader warning|error CS|RF PREVIEW FAILED" } | ForEach-Object { $_ }
if ($p.ExitCode -ne 0 -or -not ($lines | Where-Object { $_ -eq "RF PREVIEW OK" })) {
    $lines | Select-Object -Last 40
    throw "the GPU preview did not finish; see $log"
}
if ($Bench -gt 0) { return }
# -NoSheet: the frames alone (tools\preview\out\gpu-frames\rf-<row>-<col>.png), for a long -Seq made into a video.
if ($NoSheet) { "frames in $frames"; return }

# The sheet: the frames in the order rendered, row by row; -Columns wraps a long row (a -Seq).
$frameLines = @($lines | Where-Object { $_ -match "^RF FRAME " } | ForEach-Object {
    $m = [regex]::Match($_, "^RF FRAME row=(\d+) col=(\d+) t=(-?[\d.]+) wind=([\d.]+) pattern=(\d+) file=(.+?) \| (.*)$")
    @{ Row = [int]$m.Groups[1].Value; Col = [int]$m.Groups[2].Value; T = $m.Groups[3].Value; Wind = $m.Groups[4].Value;
       Pattern = $m.Groups[5].Value; File = $m.Groups[6].Value; Info = $m.Groups[7].Value }
})
if ($frameLines.Count -eq 0) { throw "no frames were rendered" }

$cells = @()
foreach ($f in ($frameLines | Sort-Object { $_.Row }, { $_.Col })) { $cells += $f }
$perRow = ($frameLines | ForEach-Object { $_.Col } | Measure-Object -Maximum).Maximum + 1
if ($Columns -gt 0) { $perRow = $Columns }
$rows = [int][Math]::Ceiling($cells.Count / [double]$perRow)
if ($Columns -le 0) { $rows = ($frameLines | ForEach-Object { $_.Row } | Sort-Object -Unique).Count }
$labelH = 16
$sheet = New-Object System.Drawing.Bitmap ([int]($Width * $perRow)), ([int](($Height + $labelH) * $rows))
$g = [System.Drawing.Graphics]::FromImage($sheet)
$g.Clear([System.Drawing.Color]::Black)
$font = New-Object System.Drawing.Font "Segoe UI", 8
$brush = [System.Drawing.Brushes]::White

for ($i = 0; $i -lt $cells.Count; $i++) {
    $f = $cells[$i]
    if ($Columns -gt 0) { $r = [int][Math]::Floor($i / $perRow); $c = $i % $perRow } else { $r = $f.Row; $c = $f.Col }
    $img = [System.Drawing.Image]::FromFile($f.File)
    $g.DrawImage($img, $c * $Width, $r * ($Height + $labelH) + $labelH, $Width, $Height)
    $img.Dispose()
    $droop = ($f.Info -replace ' \|.*$', '')
    $g.DrawString(("wind {0}  p{1}  t={2}s  {3}" -f $f.Wind, $f.Pattern, $f.T, $droop), $font, $brush, ($c * $Width + 2), ($r * ($Height + $labelH) + 1))
}
$g.Dispose()

$file = Join-Path $out ("{0}{1}.png" -f $Name, $(if ($Night) { "-night" } else { "" }))
$sheet.Save($file, [System.Drawing.Imaging.ImageFormat]::Png)
$sheet.Dispose()
"saved $file"
