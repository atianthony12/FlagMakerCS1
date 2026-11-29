using System;
using System.Collections.Generic;
using UnityEngine;

namespace RealFlag.Flags
{
    /// <summary>
    /// One loop the renderer keeps (FlagMotion.Loop), by what makes it (LoopMotion.Key): asked for
    /// by flags, made a job at a time on the cloth's threads (<see cref="Bake"/>), then played by
    /// every flag of its shape (<see cref="Loop"/>), let go when none has wanted it for a while.
    /// </summary>
    public sealed class LoopEntry
    {
        public string Key;
        public FlagSpec Spec;
        public int Detail;
        public bool SelfCollision;

        /// <summary>Being made (its job may be out with the batch); made; not to be made until <see cref="FailedUntil"/> (real time).</summary>
        public LoopBake Bake;
        public FlagLoop Loop;
        public float FailedUntil = -1f;

        /// <summary>Real time: first asked for, last asked for, last asked for by a flag in the player's hand, and when its making began.</summary>
        public float Since, Wanted, InHand = -1e6f, Began;

        /// <summary>Real time: last asked for by a flag that waits for it undrawn (no cloth to wave meanwhile).</summary>
        public float Waited = -1e6f;

        /// <summary>
        /// Real time: last asked for by a flag whose own Motion is Loop. One only waving flags'
        /// stand-ins ask for (FlagRenderer.PlanStandIn) is made within a reserve and gives way to
        /// the player's own loops (PlanLoops, MakeRoom).
        /// </summary>
        public float Real = -1e6f;

        /// <summary>
        /// Waving flags that asked for it as their stand-in this frame, and those of them standing
        /// frozen for want of it (PlanStandIn); the last frame's, for the detailed log (PlanLoops).
        /// </summary>
        public int Asked, Frozen, AskedLast, FrozenLast;

        /// <summary>No longer kept (let go, or never made): a flag still naming it looks its loop up again.</summary>
        public bool Gone;

        /// <summary>
        /// The loops' folder (LoopCache, 2026-11-12): its read of this loop while one is out (asked
        /// at <see cref="DiskAskedAt"/>, real time), and whether the folder has had its say -- read,
        /// none there, or given up on -- so a bake may begin. Never asked again once it has.
        /// </summary>
        public LoopCache.Request Disk;
        public float DiskAskedAt;
        public bool DiskDone;

        /// <summary>Real time the main thread first saw the folder's thread begin that read (Request.Begun); below 0 until then.</summary>
        public float DiskBegunAt = -1f;

        /// <summary>The identity its bake was begun with (LoopFile.Identity: its key and the edges' smoothing), kept in the folder under it once made.</summary>
        public string BakeIdentity;
    }

    /// <summary>Where a flag's own loop stands, for the panel (FlagRenderer.LoopStateOf): no loop to speak of, being recorded, made, or not to be made.</summary>
    public enum LoopState
    {
        None,
        Recording,
        Ready,
        Failed,
    }

    /// <summary>
    /// Flags that play a loop (FlagMotion.Loop): the renderer's part. PURE of it: ClothLoop.cs
    /// (LoopMotion, LoopBake); the texture and the grids: FlagLoop.cs.
    /// </summary>
    /// <remarks>
    /// A flag asks for its loop by its key (<see cref="EntryFor"/>). Made, the flag takes it
    /// (<see cref="PlanLoop"/>): its cloth, mesh and city are let go, and from then on it is one
    /// draw a frame (<see cref="DrawLoop"/>) -- the loop's texture, the grid its size on the screen
    /// asks for, its own place in the loop, its heading as the draw's turn. Not made yet, a flag
    /// that has a cloth (it waved until now) or is in the player's hand (the flag being placed, the
    /// selected one, one just changed) waves meanwhile, so nothing freezes or vanishes while a
    /// slider moves; any other waits, undrawn, the second or so its loop takes -- a city's
    /// hundreds do not each settle a cloth to throw away.
    ///
    /// Loops are made <see cref="MaxBakes"/> at a time, those a flag in hand wants first, each a
    /// job of some steps a frame (LoopBake.Run on a cloth thread, <see cref="BakeMs"/> of it);
    /// begun only once a key has been wanted for <see cref="Debounce"/> (a slider on its way
    /// passes through a key a frame), dropped if no flag wants it any more.
    /// </remarks>
    public sealed partial class FlagRenderer
    {
        /// <summary>At most this many loops kept (2 MB of the graphics card's memory each at High, 3 x 2 m); past it the one longest unwanted goes, or the flag waves.</summary>
        private const int MaxLoops = 48;

        /// <summary>Loops made at once.</summary>
        private const int MaxBakes = 2;

        /// <summary>A loop is begun once its key has been wanted this long, seconds, and dropped unmade after <see cref="Unwanted"/> without.</summary>
        private const float Debounce = 0.3f;
        private const float Unwanted = 1f;

        /// <summary>
        /// A loop's job is given this much of a cloth thread a 1/60 s frame, milliseconds (more in
        /// a longer frame, as the flags' budget): one in the player's hand <see cref="BakeMsInHand"/>
        /// -- the player is watching for it.
        /// </summary>
        private const double BakeMs = 6.0;
        private const double BakeMsInHand = 12.0;

        /// <summary>
        /// A loop the player is waiting for -- one in hand, or one whose flags wait undrawn (a
        /// city just loaded) -- gets this share of the frame itself, however long the frame: its
        /// job runs on a cloth thread while the frame is drawn, so a long frame has that much
        /// room. Held to 4 frames of <see cref="BakeMs"/> (24 ms) it crawled at a low frame rate:
        /// the author's city of 3,019 loop flags, 2026-11-11, loaded at 7-32 fps and its one loop
        /// took 11.8 s to make, the flags undrawn meanwhile (3.7 s when it was first made, in
        /// hand at 77 fps; ~2.8 s of a thread's work).
        /// </summary>
        private const double BakeShareWaited = 0.75;

        /// <summary>A loop whose making failed for want of room is tried again after this long, seconds.</summary>
        private const float RetrySeconds = 60f;

        private readonly Dictionary<string, LoopEntry> _loops = new Dictionary<string, LoopEntry>();
        private readonly List<LoopEntry> _loopList = new List<LoopEntry>();

        /// <summary>The loops' clock, seconds (a double: it runs for as long as the city is open), stopped with the flags' when paused.</summary>
        private double _loopClock;

        private int _loopsMade, _loopsFailed, _loopsRead;
        private bool _loopsFullSaid;

        /// <summary>The loops' folder (null: not kept on disk this session).</summary>
        private LoopCache _loopCache;

        /// <summary>
        /// A loop asked of the loops' folder begins no bake for this long, seconds of real time,
        /// from when the folder's thread BEGAN its read: past it the folder's answer is given up
        /// on (dropped when it comes) and the loop is made as ever. A read is a few milliseconds;
        /// this is for a disk that hangs. Counted from the ask, a city's reads queued one behind
        /// another on a slow disk ran out of it while still waiting their turn, and each was made
        /// instead (seconds of a thread's work).
        /// </summary>
        private const float DiskPatience = 2f;

        /// <summary>A read the folder's thread has not begun this long after the ask, seconds (the one before it hangs), is given up on too.</summary>
        private const float DiskCeiling = 10f;

        /// <summary>Loops read from the folder taken a frame at most: each is a texture made on the main thread (a city's load may answer many at once).</summary>
        private const int DiskTakesPerFrame = 2;

        /// <summary>Real time of the last PlanLoops: an entry wanted since is one a flag still asks for.</summary>
        private float _loopsPlannedAt = -1e6f;

        /// <summary>The flag is drawn with its loop: the one its design asks for, or an older one while nothing else of it is ready.</summary>
        private static bool ShowsLoop(FlagInstance f)
        {
            LoopEntry e = f.Loop;
            if (e == null || e.Loop == null)
                return false;
            if (f.Spec.Motion == FlagMotion.Loop && (f.LoopWanted == null || f.LoopWanted == e))
                return true;
            return f.Mesh == null || !f.Settled;
        }

        /// <summary>The loop this flag's design asks for (kept on the flag until its design or the options change); null for none.</summary>
        private LoopEntry EntryFor(FlagInstance f, float now)
        {
            int detail = LoopMotion.DetailFor(_finest);
            LoopEntry e = f.LoopWanted;
            if (e != null && !e.Gone && e.Detail == detail && e.SelfCollision == _selfCollision)
                return e;

            // By the design's own (a flag held Flat in the player's hand keeps its loop asked for: Shown).
            string key = LoopMotion.Key(f.Design, detail, _selfCollision);
            if (!_loops.TryGetValue(key, out e))
            {
                e = new LoopEntry { Key = key, Spec = f.Design, Detail = detail, SelfCollision = _selfCollision, Since = now, Wanted = now };
                _loops[key] = e;
                _loopList.Add(e);
            }

            f.LoopWanted = e;
            return e;
        }

        // ---- what the panel reads (2026-11-12) -----------------------------------------------------

        /// <summary>
        /// The selected flag's own loop, for its Recapture button (the author, 2026-11-12: "it's a
        /// bit confusing when I switch to Loop and nothing changes"): Recording with how far
        /// (0..1) while the loop its design asks for is being made or waits to be begun, Ready
        /// once made, Failed while it may not be made (its making failed, or no room: the flag
        /// waves). None with no renderer, no such flag, a flag whose Motion is not Loop, or one out
        /// of sight whose loop nothing asks for (it is begun when the camera comes to it). The
        /// loop judged is the one its design asks for, never the one it is drawn with: after
        /// Recapture the old loop shows until the new is made, and the button reads Recording
        /// meanwhile. Reads only; makes no entry (the UI and the renderer share the main thread).
        /// </summary>
        public static LoopState LoopStateOf(uint prop, out float progress)
        {
            progress = 0f;
            FlagRenderer r = Instance;
            FlagInstance f;
            if (r == null || prop == 0 || !r._byProp.TryGetValue(prop, out f) || f.Design.Motion != FlagMotion.Loop)
                return LoopState.None;

            // As EntryFor finds it: the one kept on the flag while still good, else by its key.
            int detail = LoopMotion.DetailFor(r._finest);
            LoopEntry e = f.LoopWanted;
            if (e == null || e.Gone || e.Detail != detail || e.SelfCollision != r._selfCollision)
                r._loops.TryGetValue(LoopMotion.Key(f.Design, detail, r._selfCollision), out e);

            // None asked for, and none will be while it stays out of sight (WantLoop's own test):
            // a flag picked from the list far off is not said to be recording.
            if (e == null && !f.Visible && f.Pixels < MovePixels)
                return LoopState.None;
            return StateOf(e, out progress);
        }

        /// <summary>
        /// The same for a design not placed yet -- the New flag window's, the flag being placed --
        /// by its key alone: the ghost is let go while the pointer is over a window (FlagTool
        /// places nothing there), and its loop's entry with it a second later (Unwanted). No entry
        /// reads Recording at 0: it is begun once the ghost is back on the map.
        /// </summary>
        public static LoopState LoopStateOf(FlagSpec spec, out float progress)
        {
            progress = 0f;
            FlagRenderer r = Instance;
            if (r == null || spec.Motion != FlagMotion.Loop)
                return LoopState.None;

            LoopEntry e;
            r._loops.TryGetValue(LoopMotion.Key(spec, LoopMotion.DetailFor(r._finest), r._selfCollision), out e);
            return StateOf(e, out progress);
        }

        /// <summary>
        /// The flag being placed keeps its loop wanted, in hand, for as long as the tool places --
        /// the pointer on the map or on a window (2026-11-12). The ghost alone asked for it, and
        /// FlagTool has no ghost while the pointer is over a window: choosing Loop there (the
        /// pointer is on the window then) began nothing, the button read "Recording... 0%" until
        /// the pointer went back to the map, and going back to the window to watch it let the
        /// unfinished loop go a second later (Unwanted), to begin again. The entry is the ghost's
        /// own (the same key); looked up again only when the design or the options change.
        /// </summary>
        private void WantNewFlagLoop(float now)
        {
            if (!FlagTool.IsPlacing)
            {
                _newLoop = null;
                return;
            }

            FlagSpec spec = Settings.NewSpec();
            if (spec.Motion != FlagMotion.Loop)
            {
                _newLoop = null;
                return;
            }

            int detail = LoopMotion.DetailFor(_finest);
            LoopEntry e = _newLoop;
            if (e == null || e.Gone || e.Detail != detail || e.SelfCollision != _selfCollision || !Same(spec, _newLoopSpec))
            {
                string key = LoopMotion.Key(spec, detail, _selfCollision);
                if (!_loops.TryGetValue(key, out e))
                {
                    e = new LoopEntry { Key = key, Spec = spec, Detail = detail, SelfCollision = _selfCollision, Since = now, Wanted = now };
                    _loops[key] = e;
                    _loopList.Add(e);
                }

                _newLoop = e;
                _newLoopSpec = spec;
            }

            e.Wanted = now;
            e.Real = now;
            e.InHand = now;
        }

        private LoopEntry _newLoop;
        private FlagSpec _newLoopSpec;

        /// <summary>An entry's state: no entry yet, or one wanted and not begun (Debounce, MaxBakes), reads Recording at 0.</summary>
        private static LoopState StateOf(LoopEntry e, out float progress)
        {
            progress = 0f;
            if (e != null && e.Loop != null)
            {
                progress = 1f;
                return LoopState.Ready;
            }

            if (e != null && e.Bake == null && Time.realtimeSinceStartup < e.FailedUntil)
                return LoopState.Failed;

            if (e != null && e.Bake != null)
                progress = e.Bake.Progress;
            return LoopState.Recording;
        }

        /// <summary>
        /// Every frame, for every flag (after its place on the screen is known): the loops it
        /// shows and asks for are wanted while it is in view or big enough to be seen move were the
        /// camera turned to it; a loop let go meanwhile is no longer its.
        /// </summary>
        private void WantLoop(FlagInstance f, float now)
        {
            if (f.Loop != null && f.Loop.Gone)
                f.Loop = null;
            // The design's Motion: one held Flat in the player's hand (Shown) keeps its loop asked
            // for and made, ready when it is let go, and Recapture's words true meanwhile.
            if (f.Loop == null && f.Design.Motion != FlagMotion.Loop)
                return;
            if (!f.Visible && f.Pixels < MovePixels)
                return;

            if (f.Loop != null)
                f.Loop.Wanted = now;
            if (f.Design.Motion == FlagMotion.Loop)
            {
                LoopEntry e = EntryFor(f, now);
                e.Wanted = now;
                e.Real = now;
                if (f.Loop != null)
                    f.Loop.Real = now;
            }
        }

        /// <summary>
        /// A flag that plays a loop, planned: true when there is nothing to step -- it has its loop
        /// (taken here the frame it is made, its cloth let go), or it waits for it. False: it waves
        /// this frame (PlanFlag goes on) -- its loop is not made yet and it has a cloth or is in the
        /// player's hand, or its loop cannot be made.
        /// </summary>
        private bool PlanLoop(FlagInstance f, bool ghost)
        {
            float now = Time.realtimeSinceStartup;
            LoopEntry e = EntryFor(f, now);
            e.Wanted = now;
            e.Real = now;
            bool inHand = ghost || f.Prop == FlagEditor.Selected || f.AwakeUntil > now;
            if (inHand)
                e.InHand = now;

            if (e.Loop != null)
            {
                if (f.Loop != e || f.Cloth != null)
                {
                    // From a cloth that waved meanwhile: the loop begins at the frame nearest its pose.
                    f.LoopShift = f.Cloth != null && f.Settled ? ShiftToPose(f, e.Loop) : 0f;
                    f.Loop = e;
                    f.LoopCells = 0;
                    LetClothGo(f);
                }

                // Its pick volume's axis out: its fly at rest, as a still flag's.
                f.WindDir = f.Fly;
                f.Pending = 0f;
                return true;
            }

            if (now < e.FailedUntil)
                return false;

            // Not made yet: a flag with a cloth, or in hand, waves meanwhile; the rest wait.
            if (f.Cloth != null || inHand)
                return false;

            e.Waited = now;
            return true;
        }

        // ---- loops standing in for waving flags with no room to move (2026-11-11) -----------------

        /// <summary>Loops only stand-ins ask for: made one at a time, and only while fewer than this many loops are kept (the player's own Loop flags keep the rest of <see cref="MaxLoops"/>).</summary>
        private const int StandInLoops = MaxLoops / 2;

        /// <summary>Stand-in loops made at once (a player's own loop being made does not count: it never holds one back), within <see cref="MaxBakes"/>.</summary>
        private const int StandInBakes = 1;

        /// <summary>
        /// Stand-ins' loops are asked for AHEAD (2026-11-12; the author's morning run: 320 waving
        /// flags stood frozen ~20 s before any loop stood in -- it was asked for only once they
        /// were frozen, and took 9.8 s to make): once the flags in view that want a cloth's room
        /// are this share of <see cref="MaxMoving"/>, every one of them that may stand in keeps its
        /// stand-in's loop wanted, settled or not, moving or not. A first guess.
        /// </summary>
        private const float StandInSoon = 0.75f;

        /// <summary>
        /// An unmade loop only stand-ins asked for, its making begun, is kept this long unwanted,
        /// seconds -- not <see cref="Unwanted"/>'s 1 s: a camera move giving its flags room for a
        /// moment threw away a 5-10 s bake. A player's own loops as ever.
        /// </summary>
        private const float StandInKeepBegun = 10f;

        /// <summary>A waving flag's stand-in share (StandInEntry: its wind against its loop's breeze, some trig) is looked at again after this long, seconds; meanwhile its entry is taken as it is.</summary>
        private const float StandInRecheck = 1f;

        private bool _standIns = true, _planFrozen, _standInSaid, _standInsSoon;
        private int _standing, _frozenPastMost, _frozenTouching, _frozenNoLoop, _standInsTaken, _standInsBack;

        /// <summary>No flag whose Motion is Loop (nor the new flag) has ever asked for this loop: only stand-ins have.</summary>
        private static bool OnlyStandIns(LoopEntry e)
        {
            return e.Real < 0f;
        }

        /// <summary>A loop stands in for this waving flag: it has no cloth of its own, and a made loop it is drawn with.</summary>
        private static bool StandingIn(FlagInstance f)
        {
            return f.Spec.Motion == FlagMotion.Waves && f.Cloth == null && f.Loop != null && f.Loop.Loop != null;
        }

        /// <summary>
        /// A waving flag the plan has no room to move this frame -- past the <see cref="MaxMoving"/>
        /// biggest on the screen -- stood frozen at its last step until the camera came nearer
        /// (the author, 2026-11-11: "a part of them just stops animating until i pan my camera
        /// near them ... if we can substitute that with Loop that would be so much better"). Now
        /// a loop stands in for it (ClothPlan.StandsIn): the loop of its own size and shape
        /// (LoopMotion.Key, the one it would play were its Motion Loop), taken once that is made --
        /// its settled cloth stands frozen until then, as before, never undrawn -- its cloth, mesh
        /// and city let go. Its Motion stays Waves: nothing of this is saved. With room again (or
        /// in the player's hand, at once) the plan goes on as for any flag with no cloth: a new one
        /// settles, from a like flag's shape if it can, the loop showing until it has (ShowsLoop).
        /// True: a loop stands in, nothing to step. NOT taken: by a flag whose cloth touches the
        /// city (a loop knows no walls), with the wind not along each flag's own rotation (a loop
        /// flies that way alone), while the game is paused and the flags frozen (no change either
        /// way: a screenshot does not pop), or with the option off.
        /// </summary>
        private bool PlanStandIn(FlagInstance f, bool moving, bool ghost, Wind wind)
        {
            if (ghost || f.Prop == 0)
                return false;

            bool standing = StandingIn(f);
            if (_unseenPass)
                return standing;

            float now = Time.realtimeSinceStartup;
            if (moving)
                f.RoomAt = now;
            else
                f.NoRoomAt = now;

            bool want = standing;
            if (!_planFrozen)
            {
                bool inHand = f.Prop == FlagEditor.Selected || f.AwakeUntil > now;
                bool able = _standIns && !inHand && wind.Mode == Settings.WindModes.EachFlag && (standing || f.Pixels >= MovePixels);
                want = ClothPlan.StandsIn(standing, able, moving, f.Order, MaxMoving, now - f.RoomAt, now - f.NoRoomAt);

                // A crowd coming: its loop asked for now, so it is made by the time the flag has
                // no room (or has settled, with the city on). Never for one whose cloth touches
                // the city (it never stands in).
                if (able && !standing && _standInsSoon && !Touching(f))
                {
                    LoopEntry soon = StandInEntry(f, now, wind);
                    soon.Wanted = now;
                    soon.Asked++;
                }
            }

            if (!want)
            {
                // Given back: PlanFlag makes its cloth now, flying on from the loop's pose (TakePose).
                if (standing)
                {
                    _standInsBack++;
                    f.PoseFrom = f.Loop;
                }
                else if (!moving && f.Pixels >= MovePixels && f.Cloth != null && f.Settled)
                    _frozenPastMost++;
                return false;
            }

            if (!standing)
            {
                // A settled cloth standing still is stood in for. One still to settle settles first
                // while the cloth keeps off the city -- only its cloth says whether it touches a
                // wall -- and never waits on its loop being made (a city's flags settle as ever);
                // with the city off, it takes a loop already made and settles none.
                bool settled = f.Cloth != null && f.Settled;
                if (!settled && _cityCollision)
                    return false;

                if (settled)
                    _frozenPastMost++;
                if (Touching(f))
                {
                    _frozenTouching++;
                    return false;
                }

                LoopEntry e = StandInEntry(f, now, wind);
                e.Wanted = now;
                if (e.Loop == null)
                {
                    // Frozen, waiting for it: its making gets the waited share of the frame, as
                    // undrawn Loop flags' does (PlanLoops).
                    if (settled)
                    {
                        _frozenNoLoop++;
                        e.Waited = now;
                        e.Frozen++;
                    }
                    return false;
                }

                // The loop begins at the frame nearest the cloth's pose, not anywhere.
                f.LoopShift = settled ? ShiftToPose(f, e.Loop) : 0f;
                f.Loop = e;
                f.LoopCells = 0;
                LetClothGo(f);
                if (settled)
                    _frozenPastMost--;
                _standInsTaken++;
                if (!_standInSaid)
                {
                    _standInSaid = true;
                    Log.Msg("flags: loops stand in -- a waving flag with no room to move (past the " + MaxMoving + " biggest on the screen) plays a loop " +
                            "instead of standing frozen, and waves again when it has room (the first: #" + f.Prop + ", " + f.Spec.Describe() + ")");
                }
            }

            // Its pick volume's axis out: its fly at rest, as a loop flag's.
            f.WindDir = f.Fly;
            f.Pending = 0f;
            _standing++;
            return true;
        }

        /// <summary>
        /// The loop that stands in for a waving flag: its own key's (LoopMotion.Key) but made in
        /// the share of its breeze nearest the wind the flag flies in (LoopMotion.ShareFor) -- a
        /// flag drooping in a light air does not jump to flying in a fresh breeze. Kept on the
        /// flag (LoopWanted, StandInShare) until its design, the options or that share change --
        /// the share looked at every <see cref="StandInRecheck"/>, and held against the wind's
        /// small changes (LoopMotion.ShareHold, 2026-11-12).
        /// </summary>
        private LoopEntry StandInEntry(FlagInstance f, float now, Wind wind)
        {
            // Asked for every frame by hundreds of flags once a crowd is coming: the entry it holds
            // is taken as it is, its share looked at again only now and then.
            int detail = LoopMotion.DetailFor(_finest);
            LoopEntry e = f.LoopWanted;
            bool held = e != null && !e.Gone && e.Detail == detail && e.SelfCollision == _selfCollision;
            if (held && now - f.StandInAt < StandInRecheck)
                return e;
            f.StandInAt = now;

            // The wind on its cloth: as it last flew in it, or where it stands.
            float height = Mathf.Max(f.Anchor.y - f.Ground, 0.5f);
            float at10 = f.WindAt10 >= 0f ? f.WindAt10 : wind.SpeedFor(f.Anchor, f.Ground) * f.Spec.WindShare;
            float speed = FlagWind.ClothSpeed(at10, height, f.Roughness);

            // Its loop's breeze at a full share, as LoopBake takes it.
            float hx, hy, hz, fx, fy, fz, dirX, dirZ, breeze;
            FlagOrientation.Frame(0f, f.Spec.Tilt, f.Spec.Lean, f.Spec.HoistedFrom, out hx, out hy, out hz, out fx, out fy, out fz);
            LoopMotion.Wind(hx, hz, fx, fy, fz, f.Spec.Length, f.Spec.Height, 1f, out dirX, out dirZ, out breeze);

            // The share it holds kept until the wind is clearly past halfway to another (gusts
            // near halfway changed its loop by turns, each a new bake).
            float share = held ? LoopMotion.ShareFor(speed, breeze, f.StandInShare) : LoopMotion.ShareFor(speed, breeze);
            if (held && f.StandInShare == share)
                return e;

            FlagSpec spec = f.Spec;
            spec.WindShare = share;
            string key = LoopMotion.Key(spec, detail, _selfCollision);
            if (!_loops.TryGetValue(key, out e))
            {
                e = new LoopEntry { Key = key, Spec = spec, Detail = detail, SelfCollision = _selfCollision, Since = now, Wanted = now };
                _loops[key] = e;
                _loopList.Add(e);
            }

            f.LoopWanted = e;
            f.StandInShare = share;
            return e;
        }

        /// <summary>
        /// Once a frame, from the flags in view that want a cloth's room (<paramref name="rank"/>,
        /// Plan's count): whether the stand-ins' loops are asked for ahead this frame. Said in the
        /// detailed log each time it begins.
        /// </summary>
        private void StandInsSoon(int rank)
        {
            bool soon = _standIns && rank >= StandInSoon * MaxMoving;
            float now = Time.realtimeSinceStartup;
            if (soon && !_standInsSoon && now - _standInsSoonSaidAt > 10f && Log.Detailed)
            {
                _standInsSoonSaidAt = now;
                Log.Detail("flags: " + rank + " flag(s) in view want a cloth's room (" + MaxMoving + " can move): the stand-ins' loops are asked for ahead");
            }
            _standInsSoon = soon;
        }

        private float _standInsSoonSaidAt = -1e6f;

        /// <summary>Its settled cloth touches the city (a loop knows no walls: it never stands in).</summary>
        private bool Touching(FlagInstance f)
        {
            return f.Cloth != null && f.Settled && _cityCollision && (f.Cloth.SurfaceInUse || f.Cloth.CapsulesInUse > 0);
        }

        /// <summary>The seconds that put the flag's loop at the frame nearest its cloth's pose now (FlagLoop.Nearest, LoopMotion.ShiftTo).</summary>
        private float ShiftToPose(FlagInstance f, FlagLoop loop)
        {
            int frame = loop.Places.Nearest(f.Cloth, f.Angle);
            return LoopMotion.ShiftTo(frame, _loopClock + f.OwnTime, f.Prop, loop.Frames, loop.FrameTime);
        }

        private float[] _poseX, _poseY, _poseZ, _poseVx, _poseVy, _poseVz;

        /// <summary>
        /// A cloth just made for a flag a loop stood in for takes the loop's pose and motion as
        /// drawn now (FlagLoop.Motion, FlagCloth.SetMotion) and counts as settled: it flies on from
        /// there in its own wind, where a cloth settled afresh from a like flag's shape popped in
        /// (the author, 2026-11-11: "the animation 'pops-in' when the camera nears the huge amount
        /// of flags"). Its mesh is refreshed for the next draw, when the loop is let go.
        /// </summary>
        private void TakePose(FlagInstance f, FlagLoop loop)
        {
            int n = loop.Columns * loop.Rows;
            if (_poseX == null || _poseX.Length < n)
            {
                _poseX = new float[n]; _poseY = new float[n]; _poseZ = new float[n];
                _poseVx = new float[n]; _poseVy = new float[n]; _poseVz = new float[n];
            }

            loop.Places.Motion(_loopClock + f.OwnTime + f.LoopShift, f.Prop, _poseX, _poseY, _poseZ, _poseVx, _poseVy, _poseVz);
            f.Cloth.SetMotion(_poseX, _poseY, _poseZ, _poseVx, _poseVy, _poseVz, f.Angle, Step);
            f.Settled = true;
            f.SettleLeft = 0f;
            f.LaidOut = true;
            f.Pending = 0f;
            f.ShownAlpha = 1f;
            f.MeshDirty = true;
            f.Fresh = false;
        }

        /// <summary>For the 5 s line: the loops standing in, those taken and given back since the last, and the flags still frozen past the most that move, by why.</summary>
        private string StandInsText()
        {
            if (_standing == 0 && _standInsTaken == 0 && _standInsBack == 0 && _frozenPastMost == 0)
                return string.Empty;

            return "; " + _standing + " standing in for waving flags (" + _standInsTaken + " taken, " + _standInsBack + " given back since the last line), " +
                   _frozenPastMost + " frozen with no room" +
                   (_frozenPastMost > 0 ? " (" + _frozenTouching + " touching the city, " + _frozenNoLoop + " their loop not made" +
                                          (_standIns ? "" : "; the option is off") + ")" : "");
        }

        /// <summary>
        /// The flag's cloth, mesh and city let go as it takes its loop (its pole stays: it is
        /// drawn as ever), and everything that named them; put back to how a new flag stands, so
        /// a design that waves again makes them afresh.
        /// </summary>
        private void LetClothGo(FlagInstance f)
        {
            // Its mesh was queued to draw this frame, before Plan took the loop: it goes after
            // the frame's renders (LetGoLater), or the flag blinked out for a frame.
            if (f.Mesh != null)
                LetGoLater(f.Mesh);
            f.Mesh = null;
            f.Cloth = null;
            f.Pose = null;
            f.PoseWanted = false;
            f.Surface = null;
            f.Capsules = null;
            f.CapsulesTopFor = null;
            f.SurfaceAt = 0f;
            f.SurfaceStale = false;
            f.CapsulesAt = 0f;
            ForgetSettled(f);
            f.Follow = null;
            f.FollowCloth = null;
            f.FollowShown = float.NaN;
            f.FromX = f.FromY = f.FromZ = null;
            f.Settled = false;
            f.SettleLeft = SettleTime;
            f.LaidOut = false;
            f.WindAt10 = -1f;
            f.Waiting = false;
            f.WaitedLast = false;
            f.Pending = 0f;
            f.Fresh = false;
            f.MeshDirty = true;
            f.PoleApplied = false;
            f.UnseenSince = 0f;
            f.Hold.Clear();
            f.PickAge = 1e6f;
        }

        /// <summary>
        /// The loops, once a frame before the flags are planned: those whose making came back
        /// with the last batch are taken (their texture made) or said to have failed; those being
        /// made get their next job, the ones a flag in hand wants first; new ones begin; the ones
        /// no flag has wanted for a while are let go.
        /// </summary>
        private void PlanLoops(float now, ref double spent)
        {
            // What the loops' folder's thread had to say, every frame (with no loop wanted too).
            if (_loopCache != null)
                _loopCache.Tell();

            // Flags ask for their loops between one call and the next (WantLoop, PlanLoop, ...).
            float lastPlanned = _loopsPlannedAt;
            _loopsPlannedAt = now;

            if (_loopList.Count == 0)
                return;

            int baking = 0, standInBaking = 0, kept = 0, diskTaken = 0;
            for (int i = _loopList.Count - 1; i >= 0; i--)
            {
                LoopEntry e = _loopList[i];
                e.AskedLast = e.Asked;
                e.FrozenLast = e.Frozen;
                e.Asked = 0;
                e.Frozen = 0;
                LoopBake bake = e.Bake;
                if (bake != null && bake.Finished)
                {
                    e.Bake = null;
                    if (bake.Failed)
                    {
                        FailedForGood(e);
                        _loopsFailed++;
                        Log.Warn("flags: a loop could not be made (" + bake.Problem + "); its flags wave instead -- " + e.Spec.Describe());
                    }
                    else if (!TryMakeLoop(e, bake.Result, bake.Raw))
                    {
                        // Its texture could not be made (no float textures, no memory): never again
                        // this session -- left to throw, it was baked afresh every second for good.
                        FailedForGood(e);
                        _loopsFailed++;
                    }
                    else
                    {
                        _loopsMade++;
                        string line = "flags: loop made in " + (now - e.Began).ToString("F1") + " s -- " + e.Loop.Text;
                        if (_loopsMade <= 3)
                            Log.Msg(line + " (" + e.Spec.Describe() + ")" + (_loopsMade == 3 ? " (further ones are in the detailed log)" : ""));
                        else if (Log.Detailed)
                            Log.Detail(line);

                        // Kept for later sessions (written on the folder's own thread).
                        if (_loopCache != null && e.BakeIdentity != null)
                            _loopCache.Store(e.BakeIdentity, bake.Result);
                    }
                }

                // Let go: made, and wanted by no flag for as long as an unseen cloth is kept; being
                // made or never begun, and wanted by none for a moment (a slider passed through it)
                // -- one only stand-ins asked for, its making begun, after StandInKeepBegun.
                // One whose making failed for good goes too once unwanted (it was kept for the rest
                // of the city): FailedForGood keeps its key from being made again. One with no
                // room waits out its retry as ever.
                float unwanted = e.Loop == null && e.Bake != null && OnlyStandIns(e) ? StandInKeepBegun : Unwanted;
                bool idle = e.Loop != null ? now - e.Wanted > ReleaseSeconds
                                           : now - e.Wanted > unwanted && (now >= e.FailedUntil || e.FailedUntil == float.MaxValue);
                if (idle)
                {
                    if (e.Loop == null && OnlyStandIns(e) && Log.Detailed)
                        Log.Detail("flags: a stand-in loop let go unmade, wanted by no flag for " + (now - e.Wanted).ToString("F1") + " s (" +
                                   (e.Bake != null ? "its making " + (e.Bake.Progress * 100f).ToString("F0") + "% done, begun " + (now - e.Began).ToString("F1") + " s ago"
                                                   : "not begun") + "; at " + (e.Spec.WindShare * 100f).ToString("F0") + "% of its breeze) -- " + e.Spec.Describe());
                    DropLoop(i);
                    continue;
                }

                if (e.Bake != null)
                    baking++;
                if (e.Bake != null && now - e.Real > Unwanted)
                    standInBaking++;
                if (e.Loop != null || e.Bake != null)
                    kept++;
            }

            // The next jobs, in hand first; then new ones while there is room for them.
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < _loopList.Count; i++)
                {
                    LoopEntry e = _loopList[i];
                    bool inHand = now - e.InHand < Unwanted;
                    if (e.Loop != null || inHand != (pass == 0) || now < e.FailedUntil)
                        continue;

                    if (e.Bake == null)
                    {
                        // Its making failed for good earlier in this city, under an entry let go
                        // since (FailedForGood): not made again.
                        if (_loopsFailedForGood.Count > 0 && _loopsFailedForGood.Contains(e.Key))
                        {
                            e.FailedUntil = float.MaxValue;
                            continue;
                        }

                        if (now - e.Since < Debounce)
                            continue;

                        // One only stand-ins ask for (no flag whose Motion is Loop): within its
                        // reserve, one stand-in's at a time (a player's own loop being made holds
                        // none back, 2026-11-12), and quietly. The reserve holds for a loop read
                        // from the folder as for one made.
                        bool standIn = now - e.Real > Unwanted;
                        if (standIn && kept >= StandInLoops)
                            continue;

                        // Kept in the loops' folder by an earlier session: read, not made -- no
                        // bake's slot. Until the folder has had its say no bake begins. Asked, and
                        // a loop read taken, only while a flag still asks for it (since the last
                        // call): a key a slider passed through reads nothing and keeps no texture.
                        if (!e.DiskDone)
                        {
                            if (e.Wanted < lastPlanned)
                                continue;

                            LoopData read;
                            double readMs;
                            LoopCache.Answer answer = FromDisk(e, now, diskTaken < DiskTakesPerFrame, out read, out readMs);
                            if (answer == LoopCache.Answer.Pending)
                                continue;

                            if (answer == LoopCache.Answer.Hit)
                            {
                                diskTaken++;
                                if (kept >= MaxLoops && !MakeRoom(now))
                                {
                                    // As a bake with no room: asked of the folder again after the wait.
                                    e.DiskDone = false;
                                    NoRoomForLoop(e, now);
                                    continue;
                                }

                                TookFromDisk(e, read, readMs);
                                if (e.Loop != null)
                                    kept++;
                                continue;
                            }

                            // None there: made, below.
                        }

                        if (baking >= MaxBakes || (standIn && standInBaking >= StandInBakes))
                            continue;

                        if (kept >= MaxLoops && !MakeRoom(now))
                        {
                            NoRoomForLoop(e, now);
                            continue;
                        }

                        bool smoothEdges = FlagMesh.SmoothEdges;
                        e.Bake = new LoopBake(e.Spec, e.Detail, e.SelfCollision, smoothEdges);
                        e.BakeIdentity = LoopFile.Identity(e.Key, smoothEdges);
                        e.Began = now;
                        baking++;
                        kept++;
                        if (standIn)
                        {
                            standInBaking++;
                            if (Log.Detailed)
                                Log.Detail("flags: a stand-in loop begun, at " + (e.Spec.WindShare * 100f).ToString("F0") + "% of its breeze -- " +
                                           e.AskedLast + " waving flag(s) asked for it ahead, " + e.FrozenLast + " standing frozen for it; wanted " +
                                           (now - e.Since).ToString("F1") + " s (" + e.Spec.Describe() + ")");
                        }
                    }

                    // Some steps of it, as a job: what its share of a thread's frame holds.
                    LoopBake bake = e.Bake;
                    double room = (inHand ? BakeMsInHand : BakeMs) * Mathf.Clamp(_frameTime / Step, 1f, 4f);

                    // Waited for (in hand, or its flags undrawn): most of the frame itself.
                    if (inHand || now - e.Waited < Unwanted)
                        room = Math.Max(room, BakeShareWaited * _frameTime * 1000.0);

                    // No cloth threads (they did not start): the job runs on the main thread,
                    // inside the frame, so any share of the frame lengthened the frame by as much,
                    // and the next frame's share with it (frames grew towards 4x). A fixed few
                    // milliseconds a frame instead, whatever the frame takes.
                    if (!_worker.Threaded)
                        room = inHand ? BakeMsInHand : BakeMs;
                    double stepCost = Math.Max(1e-6, (double)bake.SubSteps * bake.Count * _unitCost);
                    bake.StepsNext = (int)Math.Max(bake.FrameSteps, Math.Min(4096.0, room / stepCost));
                    spent += bake.StepsNext * stepCost;
                    var job = new ClothJob { Work = bake };
                    Queue(null, ref job);
                }
            }
        }

        /// <summary>
        /// The keys of loops whose making failed for good in this city (the bake gave up, or the
        /// graphics card would not hold its texture): an entry for one is not made again, even once
        /// the failed entry itself is let go (PlanLoops). One short key for each shape that failed,
        /// in place of the whole entry kept for the rest of the city.
        /// </summary>
        private readonly HashSet<string> _loopsFailedForGood = new HashSet<string>();

        /// <summary>The entry's loop is not to be made again in this city (its flags wave instead).</summary>
        private void FailedForGood(LoopEntry e)
        {
            e.FailedUntil = float.MaxValue;
            _loopsFailedForGood.Add(e.Key);
        }

        /// <summary>No room for one more loop (MaxLoops, none to let go): its flags wave, tried again after RetrySeconds; said once.</summary>
        private void NoRoomForLoop(LoopEntry e, float now)
        {
            e.FailedUntil = now + RetrySeconds;
            if (!_loopsFullSaid)
            {
                _loopsFullSaid = true;
                Log.Warn("flags: " + MaxLoops + " loops are kept and all are in use; flags of further shapes wave instead (said once)");
            }
        }

        /// <summary>
        /// The loops' folder's say on an entry's loop: asked the first time (its identity: the key
        /// and the edges' smoothing a bake would take now); Pending while the read is out -- or read
        /// but not to be taken this frame (<paramref name="mayTake"/>) -- no longer than
        /// <see cref="DiskPatience"/> from the read's start (<see cref="DiskCeiling"/> from the
        /// ask while it has not begun); Hit with the loop; Miss when none is there, the folder is
        /// off, or it took too long (then its late answer is dropped). Hit and Miss settle it
        /// (DiskDone): never asked again.
        /// </summary>
        private LoopCache.Answer FromDisk(LoopEntry e, float now, bool mayTake, out LoopData read, out double ms)
        {
            read = null;
            ms = 0.0;
            if (_loopCache == null)
            {
                e.DiskDone = true;
                return LoopCache.Answer.Miss;
            }

            if (e.Disk == null)
            {
                e.Disk = _loopCache.Ask(LoopFile.Identity(e.Key, FlagMesh.SmoothEdges));
                e.DiskAskedAt = now;
                e.DiskBegunAt = -1f;
            }

            LoopCache.Answer answer = _loopCache.Poll(e.Disk);
            if (answer == LoopCache.Answer.Pending)
            {
                // The patience runs from the read's own start (DiskPatience), within a ceiling
                // from the ask for one that never starts.
                if (e.DiskBegunAt < 0f && e.Disk.Begun)
                    e.DiskBegunAt = now;
                bool late = e.DiskBegunAt >= 0f ? now - e.DiskBegunAt > DiskPatience : now - e.DiskAskedAt > DiskCeiling;
                if (!late)
                    return LoopCache.Answer.Pending;

                if (Log.Detailed)
                    Log.Detail("flags: the loops' folder did not answer within " + (e.DiskBegunAt >= 0f ? DiskPatience.ToString("F0") + " s of beginning the read" :
                                                                                     DiskCeiling.ToString("F0") + " s of the ask (its read not begun)") +
                               "; the loop is made afresh (" + e.Spec.Describe() + ")");
                answer = LoopCache.Answer.Miss;
            }
            else if (answer == LoopCache.Answer.Hit && !mayTake)
            {
                return LoopCache.Answer.Pending;
            }

            if (answer == LoopCache.Answer.Hit)
            {
                read = e.Disk.Data;
                ms = e.Disk.Ms;
            }

            // Done with: whatever comes for it later is dropped.
            _loopCache.Forget(e.Disk);
            e.Disk = null;
            e.DiskDone = true;
            return read != null ? LoopCache.Answer.Hit : LoopCache.Answer.Miss;
        }

        /// <summary>A loop read from the folder as the entry's loop, by the same way a bake's is taken (TryMakeLoop); said as "read from disk".</summary>
        private void TookFromDisk(LoopEntry e, LoopData read, double ms)
        {
            if (!TryMakeLoop(e, read, null))
            {
                FailedForGood(e);
                _loopsFailed++;
                return;
            }

            _loopsRead++;
            string line = "flags: loop read from disk in " + ms.ToString("F0") + " ms -- " + e.Loop.Text;
            if (_loopsRead <= 3)
                Log.Msg(line + " (" + e.Spec.Describe() + ")" + (_loopsRead == 3 ? " (further ones are in the detailed log)" : ""));
            else if (Log.Detailed)
                Log.Detail(line);
        }

        /// <summary>
        /// A made loop's texture -- a finished bake's, or one read from the loops' folder -- as the
        /// entry's loop; false (said, the flags wave instead) when the graphics card will not hold it.
        /// <paramref name="raw"/>: its frames' bytes when there are some already (a bake's), else null.
        /// </summary>
        private static bool TryMakeLoop(LoopEntry e, LoopData loop, byte[] raw)
        {
            try
            {
                if (!SystemInfo.SupportsTextureFormat(TextureFormat.RGBAFloat))
                    throw new NotSupportedException("this graphics card has no float textures");
                e.Loop = new FlagLoop(loop, raw);
                return true;
            }
            catch (Exception x)
            {
                e.Loop = null;
                Log.Warn("flags: a loop's texture could not be made (" + x.Message + "); its flags wave instead -- " + e.Spec.Describe());
                return false;
            }
        }

        /// <summary>Room for one more loop: the made one longest unwanted goes, if none has wanted it for a moment.</summary>
        private bool MakeRoom(float now)
        {
            int oldest = -1;
            for (int i = 0; i < _loopList.Count; i++)
            {
                LoopEntry e = _loopList[i];
                if (e.Loop != null && now - e.Wanted > 10f && (oldest < 0 || e.Wanted < _loopList[oldest].Wanted))
                    oldest = i;
            }

            // None unwanted: one only stand-ins use gives way to a player's own loop (its flags
            // get their cloths back, and stand frozen again if they have no room).
            for (int i = 0; oldest < 0 && i < _loopList.Count; i++)
            {
                LoopEntry e = _loopList[i];
                if (e.Loop != null && now - e.Real > Unwanted)
                    oldest = i;
            }

            if (oldest < 0)
                return false;

            DropLoop(oldest);
            return true;
        }

        private void DropLoop(int i)
        {
            LoopEntry e = _loopList[i];
            if (e.Loop != null)
            {
                // Its flags may have been drawn with it this frame (MakeRoom takes one stand-ins
                // still play): its texture and grids go after the frame's renders (LetGoLater).
                LetGoLater(e.Loop);
                if (Log.Detailed)
                    Log.Detail("flags: a loop let go, wanted by no flag for " + ReleaseSeconds.ToString("F0") + " s or to make room (" + e.Spec.Describe() + ")");
            }

            e.Loop = null;
            e.Bake = null;
            e.Gone = true;
            ForgetDisk(e);
            _loops.Remove(e.Key);
            _loopList.RemoveAt(i);
        }

        /// <summary>An entry's read of the loops' folder no longer waited for (the entry let go): its answer, when it comes, is dropped.</summary>
        private void ForgetDisk(LoopEntry e)
        {
            if (e.Disk != null && _loopCache != null)
                _loopCache.Forget(e.Disk);
            e.Disk = null;
        }

        /// <summary>With the city: every loop's texture and grids.</summary>
        private void DestroyLoops()
        {
            foreach (LoopEntry e in _loopList)
            {
                if (e.Loop != null)
                    e.Loop.Destroy();
                e.Loop = null;
                e.Bake = null;
                e.Gone = true;
                ForgetDisk(e);
            }

            _loopList.Clear();
            _loops.Clear();
        }

        /// <summary>The turn that carries a loop from the flag's own frame (heading 0) to where it heads: the prop's angle runs from x towards z, Unity's turn about y the other way.</summary>
        private static Quaternion LoopTurn(float angle)
        {
            return Quaternion.AngleAxis(-angle * Mathf.Rad2Deg, Vector3.up);
        }

        /// <summary>The box of all the loop's frames where the flag stands and heads (for the camera's test and the list).</summary>
        private static Bounds LoopBox(FlagInstance f)
        {
            Bounds own = f.Loop.Loop.Bounds;
            Vector3 c = own.center, x = own.extents;
            float cos = Mathf.Cos(f.Angle), sin = Mathf.Sin(f.Angle);

            // Turned about the vertical: the box of the turned box.
            var centre = new Vector3(c.x * cos - c.z * sin, c.y, c.x * sin + c.z * cos);
            float ac = Mathf.Abs(cos), asn = Mathf.Abs(sin);
            var half = new Vector3(x.x * ac + x.z * asn, x.y, x.x * asn + x.z * ac);
            return new Bounds(f.Anchor + centre, 2f * half);
        }

        /// <summary>
        /// A flag's loop, drawn: its design in its block, the two frames it is between now (each
        /// flag at its own place in the loop), one of the loop's grids -- as fine as the flag's
        /// size on the screen asks -- turned to its heading at its anchor. A shadow as any flag's.
        /// </summary>
        private void DrawLoop(FlagInstance f)
        {
            FlagLoop loop = f.Loop.Loop;
            PutBlock(f);
            loop.Bind(f.Block, _loopClock + f.OwnTime + f.LoopShift, f.Prop);

            // The grid: cells of about PixelsPerCell on the screen, changed only once the size has
            // moved RefineBand past where another would be chosen (no flicker between two).
            int want = LoopMotion.CellsFor(f.Pixels, PixelsPerCell, loop.FinestCells);
            if (f.LoopCells == 0)
                f.LoopCells = want;
            else if (want > f.LoopCells && LoopMotion.CellsFor(f.Pixels / RefineBand, PixelsPerCell, loop.FinestCells) > f.LoopCells)
                f.LoopCells = want;
            else if (want < f.LoopCells && LoopMotion.CellsFor(f.Pixels * RefineBand, PixelsPerCell, loop.FinestCells) < f.LoopCells)
                f.LoopCells = want;

            Graphics.DrawMesh(loop.MeshFor(f.LoopCells), Matrix4x4.TRS(f.Anchor, LoopTurn(f.Angle), Vector3.one), _material, _layer, EveryCamera, 0,
                              f.Block, f.Pixels >= ShadowPixels, true);

            if (!_loggedFirstLoop)
            {
                _loggedFirstLoop = true;
                Log.Msg("flags: first loop drawn (#" + f.Prop + ", " + f.Spec.Describe() + ", " + f.LoopCells + " cells along, at " + f.Distance.ToString("F0") + " m)");
            }

            f.PickAge += Time.unscaledDeltaTime;
            if (f.Prop != 0 && f.PickAge >= PickInterval)
            {
                float since = f.PickAge;
                f.PickAge = 0f;
                PublishPick(f, since);
            }
        }

        private bool _loggedFirstLoop;

        /// <summary>For the 5 s line: the loops kept, their memory, those being made and being read from the loops' folder, those read from it in this city.</summary>
        private string LoopsText()
        {
            int made = 0, baking = 0, reading = 0;
            long bytes = 0;
            foreach (LoopEntry e in _loopList)
            {
                if (e.Loop != null)
                {
                    made++;
                    bytes += e.Loop.Bytes;
                }
                else if (e.Bake != null)
                {
                    baking++;
                }
                else if (e.Disk != null)
                {
                    reading++;
                }
            }

            return made + " loop(s) kept (" + (bytes / 1048576f).ToString("F1") + " MB)" + (baking > 0 ? ", " + baking + " being made" : "") +
                   (reading > 0 ? ", " + reading + " being read from disk" : "") + (_loopsRead > 0 ? ", " + _loopsRead + " read from disk" : "") +
                   (_loopsFailed > 0 ? ", " + _loopsFailed + " failed" : "");
        }
    }
}
