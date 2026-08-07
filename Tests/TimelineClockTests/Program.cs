using MeppLiveEngine.Core;
using MeppLiveEngine.Serialization;

var clock = new TimelineClock();

AssertEqual(0.0f, clock.CurrentTime, "初期時刻");
AssertFalse(clock.IsPlaying, "初期状態");

clock.Play();
clock.Update(1.5f);
AssertEqual(1.5f, clock.CurrentTime, "通常再生");

clock.Pause();
clock.Update(1.0f);
AssertEqual(1.5f, clock.CurrentTime, "一時停止");

clock.PlaybackSpeed = 2.0f;
clock.Play();
clock.Update(0.5f);
AssertEqual(2.5f, clock.CurrentTime, "再生速度");

clock.Seek(-10.0f);
AssertEqual(0.0f, clock.CurrentTime, "負のシーク");

clock.Seek(4.0f);
clock.Stop();
AssertEqual(4.0f, clock.CurrentTime, "停止時の位置保持");
AssertFalse(clock.IsPlaying, "停止状態");

clock.Play();
clock.Reset();
AssertEqual(0.0f, clock.CurrentTime, "リセット");
AssertTrue(clock.IsPlaying, "リセット時の再生状態保持");

var track = new PositionTrack(
    7,
    new[]
    {
        new PositionKeyframe(1.0f, new PositionValue(0.0f, 2.0f, 0.0f)),
        new PositionKeyframe(3.0f, new PositionValue(4.0f, 6.0f, 8.0f)),
        new PositionKeyframe(5.0f, new PositionValue(10.0f, 6.0f, 8.0f))
    });

AssertIntegerEqual(7, track.TargetId, "Target ID");
AssertPosition(new PositionValue(0.0f, 2.0f, 0.0f), track.Evaluate(0.0f), "Value before first keyframe");
AssertPosition(new PositionValue(2.0f, 4.0f, 4.0f), track.Evaluate(2.0f), "Linear interpolation");
AssertPosition(new PositionValue(10.0f, 6.0f, 8.0f), track.Evaluate(10.0f), "Value after final keyframe");
AssertThrows(
    () => new PositionTrack(
        7,
        new[]
        {
            new PositionKeyframe(1.0f, new PositionValue(0.0f, 0.0f, 0.0f)),
            new PositionKeyframe(1.0f, new PositionValue(1.0f, 0.0f, 0.0f))
        }),
    "Duplicate keyframe time");

var target = new TestPositionTarget(7);
var binder = new PositionTargetBinder(new IPositionTarget[] { target });
AssertTrue(binder.TryApply(track, 2.0f), "Known target is applied");
AssertPosition(new PositionValue(2.0f, 4.0f, 4.0f), target.LastPosition, "Target receives evaluated position");

var unknownTrack = new PositionTrack(
    99,
    new[] { new PositionKeyframe(0.0f, new PositionValue(9.0f, 9.0f, 9.0f)) });
AssertFalse(binder.TryApply(unknownTrack, 0.0f), "Unknown target is ignored");
AssertPosition(new PositionValue(2.0f, 4.0f, 4.0f), target.LastPosition, "Unknown target does not change another target");

var playbackClock = new TimelineClock();
var playbackTarget = new TestPositionTarget(7);
var playbackBinder = new PositionTargetBinder(new IPositionTarget[] { playbackTarget });
var playbackEngine = new PositionPlaybackEngine(playbackClock, track, playbackBinder);

AssertTrue(playbackEngine.ApplyCurrentPosition(), "Initial position is applied");
AssertPosition(new PositionValue(0.0f, 2.0f, 0.0f), playbackTarget.LastPosition, "Initial playback position");

playbackClock.Play();
AssertTrue(playbackEngine.Update(2.0f), "Advanced position is applied");
AssertEqual(2.0f, playbackEngine.CurrentTime, "Playback engine current time");
AssertPosition(new PositionValue(2.0f, 4.0f, 4.0f), playbackTarget.LastPosition, "Advanced playback position");

var secondTrack = new PositionTrack(
    8,
    new[]
    {
        new PositionKeyframe(0.0f, new PositionValue(1.0f, 0.0f, 0.0f)),
        new PositionKeyframe(2.0f, new PositionValue(1.0f, 4.0f, 0.0f))
    });
var firstMultiTarget = new TestPositionTarget(7);
var secondMultiTarget = new TestPositionTarget(8);
var multiBinder = new PositionTargetBinder(new IPositionTarget[] { firstMultiTarget, secondMultiTarget });
var multiClock = new TimelineClock();
var multiPlaybackEngine = new MultiPositionPlaybackEngine(
    multiClock,
    new[] { track, secondTrack },
    multiBinder);

AssertIntegerEqual(2, multiPlaybackEngine.ApplyCurrentPositions(), "All initial multi-target positions are applied");
AssertPosition(new PositionValue(0.0f, 2.0f, 0.0f), firstMultiTarget.LastPosition, "First multi-target initial position");
AssertPosition(new PositionValue(1.0f, 0.0f, 0.0f), secondMultiTarget.LastPosition, "Second multi-target initial position");

multiClock.Play();
AssertIntegerEqual(2, multiPlaybackEngine.Update(1.0f), "All advanced multi-target positions are applied");
AssertPosition(new PositionValue(0.0f, 2.0f, 0.0f), firstMultiTarget.LastPosition, "First multi-target advanced position");
AssertPosition(new PositionValue(1.0f, 2.0f, 0.0f), secondMultiTarget.LastPosition, "Second multi-target advanced position");

AssertThrows(
    () => new MultiPositionPlaybackEngine(
        new TimelineClock(),
        new[] { track, track },
        multiBinder),
    "Duplicate multi-target track ID");

var rotationTrack = new RotationTrack(
    7,
    new[]
    {
        new RotationKeyframe(0.0f, RotationValue.Identity),
        new RotationKeyframe(2.0f, new RotationValue(0.0f, 1.0f, 0.0f, 0.0f))
    });

AssertRotation(RotationValue.Identity, rotationTrack.Evaluate(0.0f), "Initial rotation");
AssertRotation(new RotationValue(0.0f, 0.7071067f, 0.0f, 0.7071067f), rotationTrack.Evaluate(1.0f), "Midpoint rotation");
AssertRotation(new RotationValue(0.0f, 1.0f, 0.0f, 0.0f), rotationTrack.Evaluate(5.0f), "Final rotation");

var performerPositionTarget = new TestPositionTarget(7);
var performerRotationTarget = new TestRotationTarget(7);
var performerClock = new TimelineClock();
var performerEngine = new PerformerPlaybackEngine(
    performerClock,
    new[] { track },
    new[] { rotationTrack },
    new PositionTargetBinder(new IPositionTarget[] { performerPositionTarget }),
    new RotationTargetBinder(new IRotationTarget[] { performerRotationTarget }));

AssertIntegerEqual(2, performerEngine.ApplyCurrentState(), "Initial performer state is applied");
AssertPosition(new PositionValue(0.0f, 2.0f, 0.0f), performerPositionTarget.LastPosition, "Initial performer position");
AssertRotation(RotationValue.Identity, performerRotationTarget.LastRotation, "Initial performer rotation");

performerClock.Play();
AssertIntegerEqual(2, performerEngine.Update(1.0f), "Advanced performer state is applied");
AssertPosition(new PositionValue(0.0f, 2.0f, 0.0f), performerPositionTarget.LastPosition, "Advanced performer position");
AssertRotation(new RotationValue(0.0f, 0.7071067f, 0.0f, 0.7071067f), performerRotationTarget.LastRotation, "Advanced performer rotation");

var timelineDocument = new PerformerTimeline(new[] { track }, new[] { rotationTrack });
AssertEqual(5.0f, timelineDocument.Duration, "Timeline document duration");

string timelineJson = PerformerTimelineJsonSerializer.Serialize(timelineDocument);
var restoredTimelineDocument = PerformerTimelineJsonSerializer.Deserialize(timelineJson);
PositionTrack[] restoredPositionTracks = restoredTimelineDocument.GetPositionTracks();
RotationTrack[] restoredRotationTracks = restoredTimelineDocument.GetRotationTracks();
AssertIntegerEqual(1, restoredPositionTracks.Length, "Restored position track count");
AssertIntegerEqual(1, restoredRotationTracks.Length, "Restored rotation track count");
AssertIntegerEqual(7, restoredPositionTracks[0].TargetId, "Restored position target ID");
AssertPosition(new PositionValue(2.0f, 4.0f, 4.0f), restoredPositionTracks[0].Evaluate(2.0f), "Restored position track value");
AssertRotation(new RotationValue(0.0f, 0.7071067f, 0.0f, 0.7071067f), restoredRotationTracks[0].Evaluate(1.0f), "Restored rotation track value");

AssertThrows(
    () => PerformerTimelineJsonSerializer.Deserialize("{\"version\": 2, \"positionTracks\": [], \"rotationTracks\": []}"),
    "Unsupported timeline JSON version");

var compactChunk = new CompactMotionChunk(
    4,
    new[] { 0.0f, 0.5f },
    new[] { 1, 2 },
    new[]
    {
        new PositionValue(0.0f, 0.0f, 0.0f),
        new PositionValue(1.0f, 0.0f, 0.0f),
        new PositionValue(0.0f, 1.0f, 0.0f),
        new PositionValue(1.0f, 1.0f, 0.0f)
    },
    new[]
    {
        RotationValue.Identity,
        RotationValue.Identity,
        new RotationValue(0.0f, 0.7071067f, 0.0f, 0.7071067f),
        new RotationValue(0.0f, 0.7071067f, 0.0f, 0.7071067f)
    });

AssertIntegerEqual(4, compactChunk.Sequence, "Compact chunk sequence");
AssertIntegerEqual(2, compactChunk.FrameCount, "Compact chunk frame count");
AssertIntegerEqual(2, compactChunk.TargetCount, "Compact chunk target count");
AssertIntegerEqual(1, compactChunk.GetTargetId(0), "Compact chunk first target ID");
AssertPosition(new PositionValue(0.0f, 1.0f, 0.0f), compactChunk.GetPosition(1, 0), "Compact chunk frame-major position");
AssertRotation(new RotationValue(0.0f, 0.7071067f, 0.0f, 0.7071067f), compactChunk.GetRotation(1, 1), "Compact chunk frame-major rotation");
AssertIntegerEqual(132, compactChunk.EstimatedValueBytes, "Compact chunk estimated value bytes");
AssertEqual(0.0f, compactChunk.StartTime, "Compact chunk start time");
AssertEqual(0.5f, compactChunk.EndTime, "Compact chunk end time");

AssertThrows(
    () => new CompactMotionChunk(
        0,
        new[] { 0.0f },
        new[] { 1, 1 },
        new[] { new PositionValue(0.0f, 0.0f, 0.0f), new PositionValue(0.0f, 0.0f, 0.0f) },
        new[] { RotationValue.Identity, RotationValue.Identity }),
    "Duplicate compact chunk target ID");

var delayedPresentationClock = new DelayedPresentationClock(1_000_000L, 20_000L);
AssertFalse(
    delayedPresentationClock.TryGetPlaybackMilliseconds(1_019_999L, out long beforeStartPlaybackMilliseconds),
    "Delayed presentation does not start early");
AssertLongEqual(0L, beforeStartPlaybackMilliseconds, "Delayed presentation early playback value");
AssertTrue(
    delayedPresentationClock.TryGetPlaybackMilliseconds(1_020_000L, out long firstPlaybackMilliseconds),
    "Delayed presentation starts at the shared time");
AssertLongEqual(0L, firstPlaybackMilliseconds, "Delayed presentation starts at timeline zero");
AssertTrue(
    delayedPresentationClock.TryGetPlaybackMilliseconds(1_021_500L, out long advancedPlaybackMilliseconds),
    "Delayed presentation advances after the shared start");
AssertLongEqual(1_500L, advancedPlaybackMilliseconds, "Delayed presentation elapsed timeline time");
AssertThrows(
    () => new DelayedPresentationClock(0L, -1L),
    "Negative delayed presentation duration");

var secondCompactChunk = new CompactMotionChunk(
    5,
    new[] { 0.5f, 1.0f },
    new[] { 1, 2 },
    new[]
    {
        new PositionValue(0.0f, 1.0f, 0.0f),
        new PositionValue(1.0f, 1.0f, 0.0f),
        new PositionValue(0.0f, 2.0f, 0.0f),
        new PositionValue(1.0f, 2.0f, 0.0f)
    },
    new[]
    {
        RotationValue.Identity,
        RotationValue.Identity,
        RotationValue.Identity,
        RotationValue.Identity
    });
var motionBuffer = new MotionChunkSequenceBuffer(3, 4);
AssertTrue(motionBuffer.TryAppend(compactChunk), "First compact chunk is buffered");
AssertTrue(motionBuffer.TryAppend(secondCompactChunk), "Continuous compact chunk is buffered");
AssertIntegerEqual(2, motionBuffer.Count, "Buffered compact chunk count");
AssertIntegerEqual(6, motionBuffer.NextExpectedSequence, "Next compact chunk sequence");
AssertTrue(motionBuffer.HasCoverage(0.75f), "Buffered timeline coverage");
AssertFalse(motionBuffer.HasCoverage(1.01f), "Unbuffered timeline coverage");

var gapCompactChunk = new CompactMotionChunk(
    6,
    new[] { 1.5f, 2.0f },
    new[] { 1 },
    new[]
    {
        new PositionValue(0.0f, 0.0f, 0.0f),
        new PositionValue(0.0f, 0.0f, 0.0f)
    },
    new[] { RotationValue.Identity, RotationValue.Identity });
AssertFalse(motionBuffer.TryAppend(gapCompactChunk), "Timeline gap is rejected");

var bufferedScheduler = new BufferedPresentationScheduler(
    delayedPresentationClock,
    motionBuffer);
AssertFalse(
    bufferedScheduler.TryGetPlaybackTimeSeconds(1_019_999L, out float waitingPlaybackTime),
    "Buffered presentation waits for delayed start");
AssertEqual(0.0f, waitingPlaybackTime, "Waiting buffered presentation time");
AssertTrue(
    bufferedScheduler.TryGetPlaybackTimeSeconds(1_020_750L, out float bufferedPlaybackTime),
    "Buffered presentation plays received motion");
AssertEqual(0.75f, bufferedPlaybackTime, "Buffered presentation received motion time");
AssertFalse(
    bufferedScheduler.TryGetPlaybackTimeSeconds(1_021_250L, out float missingPlaybackTime),
    "Buffered presentation blocks missing motion");
AssertEqual(0.0f, missingPlaybackTime, "Missing buffered presentation time");

var presentationChunk = new PresentationMotionChunk(
    "mle-test-show",
    1_000_000,
    20_000,
    compactChunk);
string presentationChunkJson = PresentationMotionChunkJsonSerializer.Serialize(presentationChunk);
PresentationMotionChunk restoredPresentationChunk =
    PresentationMotionChunkJsonSerializer.Deserialize(presentationChunkJson);
AssertStringEqual("mle-test-show", restoredPresentationChunk.StreamId, "Presentation stream ID");
AssertIntegerEqual(1_000_000, restoredPresentationChunk.ShowStartMilliseconds, "Presentation show start");
AssertIntegerEqual(20_000, restoredPresentationChunk.PresentationDelayMilliseconds, "Presentation delay");
AssertIntegerEqual(4, restoredPresentationChunk.MotionChunk.Sequence, "Restored presentation sequence");
AssertPosition(
    new PositionValue(1.0f, 1.0f, 0.0f),
    restoredPresentationChunk.MotionChunk.GetPosition(1, 1),
    "Restored presentation position");

var instanceABuffer = new MotionChunkSequenceBuffer(2, 4);
var instanceBBuffer = new MotionChunkSequenceBuffer(2, 4);
AssertTrue(instanceABuffer.TryAppend(restoredPresentationChunk.MotionChunk), "Instance A receives first JSON chunk");
AssertTrue(instanceABuffer.TryAppend(secondCompactChunk), "Instance A receives second chunk early");
AssertTrue(instanceBBuffer.TryAppend(restoredPresentationChunk.MotionChunk), "Instance B receives first JSON chunk later");
AssertTrue(instanceBBuffer.TryAppend(secondCompactChunk), "Instance B receives second chunk later");
var instanceAScheduler = new BufferedPresentationScheduler(
    new DelayedPresentationClock(
        restoredPresentationChunk.ShowStartMilliseconds,
        restoredPresentationChunk.PresentationDelayMilliseconds),
    instanceABuffer);
var instanceBScheduler = new BufferedPresentationScheduler(
    new DelayedPresentationClock(
        restoredPresentationChunk.ShowStartMilliseconds,
        restoredPresentationChunk.PresentationDelayMilliseconds),
    instanceBBuffer);
AssertTrue(
    instanceAScheduler.TryGetPlaybackTimeSeconds(1_020_750L, out float instanceAPlaybackTime),
    "Instance A presentation time is available");
AssertTrue(
    instanceBScheduler.TryGetPlaybackTimeSeconds(1_020_750L, out float instanceBPlaybackTime),
    "Instance B presentation time is available");
AssertEqual(instanceAPlaybackTime, instanceBPlaybackTime, "Instances select the same presentation time");

AssertThrows(
    () => PresentationMotionChunkJsonSerializer.Deserialize(
        "{\"version\":2,\"streamId\":\"test\",\"showStartMs\":0,\"delayMs\":0,\"sequence\":0," +
        "\"frameTimes\":[0],\"targetIds\":[1],\"positions\":[0,0,0],\"rotations\":[0,0,0,1]}"),
    "Unsupported presentation chunk JSON version");

var presentationWindow = new PresentationMotionWindow(
    "mle-gate1-show",
    1,
    12,
    1_784_376_000_000L,
    new[] { 0, 1_000 },
    new[] { 1, 2 },
    new[]
    {
        new PositionValue(0.0f, 0.0f, 0.0f),
        new PositionValue(10.0f, 0.0f, 0.0f),
        new PositionValue(4.0f, 0.0f, 0.0f),
        new PositionValue(10.0f, 4.0f, 0.0f)
    },
    new[]
    {
        RotationValue.Identity,
        RotationValue.Identity,
        new RotationValue(0.0f, 1.0f, 0.0f, 0.0f),
        new RotationValue(0.0f, 0.0f, 1.0f, 0.0f)
    },
    true);

AssertIntegerEqual(2, presentationWindow.FrameCount, "Version 2 presentation frame count");
AssertIntegerEqual(2, presentationWindow.TargetCount, "Version 2 presentation target count");
AssertLongEqual(
    1_784_376_000_000L,
    presentationWindow.PresentationStartUnixMilliseconds,
    "Version 2 presentation absolute start");
AssertPosition(
    new PositionValue(1.0f, 0.0f, 0.0f),
    presentationWindow.EvaluatePosition(0, 250L),
    "Version 2 position at 25 percent");
AssertRotation(
    new RotationValue(0.0f, 0.3826834f, 0.0f, 0.9238795f),
    presentationWindow.EvaluateRotation(0, 250L),
    "Version 2 spherical rotation at 25 percent");
AssertRotation(
    new RotationValue(0.0f, 0.1950903f, 0.0f, 0.9807853f),
    RotationValue.Slerp(
        RotationValue.Identity,
        new RotationValue(0.0f, -0.7071067f, 0.0f, -0.7071067f),
        0.25f),
    "Shortest path spherical rotation");

string presentationWindowJson = PresentationMotionWindowJsonSerializer.Serialize(presentationWindow);
PresentationMotionWindow restoredPresentationWindow =
    PresentationMotionWindowJsonSerializer.Deserialize(presentationWindowJson);
AssertStringEqual("mle-gate1-show", restoredPresentationWindow.StreamId, "Version 2 restored stream ID");
AssertIntegerEqual(1, restoredPresentationWindow.Generation, "Version 2 restored generation");
AssertIntegerEqual(12, restoredPresentationWindow.Sequence, "Version 2 restored sequence");
AssertTrue(restoredPresentationWindow.IsFinal, "Version 2 restored final flag");
AssertRotation(
    new RotationValue(0.0f, 0.3826834f, 0.0f, 0.9238795f),
    restoredPresentationWindow.EvaluateRotation(0, 250L),
    "Version 2 restored spherical rotation at 25 percent");

AssertThrows(
    () => PresentationMotionWindowJsonSerializer.Deserialize(
        presentationWindowJson.Replace("\"version\":2", "\"version\":1", StringComparison.Ordinal)),
    "Unsupported presentation window JSON version");
AssertThrows(
    () => PresentationMotionWindowJsonSerializer.Deserialize(
        presentationWindowJson.Replace("\"isFinal\"", "\"final\"", StringComparison.Ordinal)),
    "Missing presentation window field");
AssertThrows(
    () => new PresentationMotionWindow(
        "invalid-target-count",
        0,
        0,
        0L,
        new[] { 0 },
        new[] { 1 },
        new[] { new PositionValue(0.0f, 0.0f, 0.0f) },
        new[] { RotationValue.Identity },
        false),
    "Version 2 requires exactly two targets");
AssertThrows(
    () => new PresentationMotionWindow(
        "duplicate-targets",
        0,
        0,
        0L,
        new[] { 0 },
        new[] { 1, 1 },
        CreatePositions(2),
        CreateRotations(2),
        false),
    "Version 2 rejects duplicate targets");
AssertThrows(
    () => new PresentationMotionWindow(
        "invalid-frame-order",
        0,
        0,
        0L,
        new[] { 0, 0 },
        new[] { 1, 2 },
        CreatePositions(4),
        CreateRotations(4),
        false),
    "Version 2 rejects non-increasing frame times");
AssertThrows(
    () => new PresentationMotionWindow(
        "non-zero-first-frame",
        0,
        0,
        0L,
        new[] { 1 },
        new[] { 1, 2 },
        CreatePositions(2),
        CreateRotations(2),
        false),
    "Version 2 requires frame zero to start at zero milliseconds");
AssertThrows(
    () => new PresentationMotionWindow(
        "unsafe-json-integer",
        0,
        0,
        PresentationMotionWindow.MaximumSafeJsonInteger + 1L,
        new[] { 0 },
        new[] { 1, 2 },
        CreatePositions(2),
        CreateRotations(2),
        false),
    "Version 2 rejects Unix milliseconds outside the JSON safe integer range");
AssertThrows(
    () => new PresentationMotionWindow(
        "too-many-frames",
        0,
        0,
        0L,
        CreateFrameTimes(PresentationMotionWindow.MaximumFrameCount + 1),
        new[] { 1, 2 },
        CreatePositions((PresentationMotionWindow.MaximumFrameCount + 1) * 2),
        CreateRotations((PresentationMotionWindow.MaximumFrameCount + 1) * 2),
        false),
    "Version 2 rejects more than 800 frames");
AssertThrows(
    () => new PresentationMotionWindow(
        "zero-rotation",
        0,
        0,
        0L,
        new[] { 0 },
        new[] { 1, 2 },
        CreatePositions(2),
        new[] { new RotationValue(0.0f, 0.0f, 0.0f, 0.0f), RotationValue.Identity },
        false),
    "Version 2 rejects zero-length rotation");
AssertThrows(
    () => new PresentationMotionWindow(
        "non-finite-position",
        0,
        0,
        0L,
        new[] { 0 },
        new[] { 1, 2 },
        new[] { new PositionValue(float.NaN, 0.0f, 0.0f), new PositionValue(0.0f, 0.0f, 0.0f) },
        CreateRotations(2),
        false),
    "Version 2 rejects non-finite position");

Console.WriteLine("Timeline playback, compact motion buffering, and Version 2 presentation tests passed.");

static void AssertEqual(float expected, float actual, string name)
{
    if (MathF.Abs(expected - actual) > 0.0001f)
    {
        throw new InvalidOperationException($"{name}: expected {expected}, actual {actual}");
    }
}

static void AssertIntegerEqual(int expected, int actual, string name)
{
    if (expected != actual)
    {
        throw new InvalidOperationException($"{name}: expected {expected}, actual {actual}");
    }
}

static void AssertLongEqual(long expected, long actual, string name)
{
    if (expected != actual)
    {
        throw new InvalidOperationException($"{name}: expected {expected}, actual {actual}");
    }
}

static void AssertStringEqual(string expected, string actual, string name)
{
    if (!string.Equals(expected, actual, StringComparison.Ordinal))
    {
        throw new InvalidOperationException($"{name}: expected {expected}, actual {actual}");
    }
}

static void AssertPosition(PositionValue expected, PositionValue actual, string name)
{
    AssertEqual(expected.X, actual.X, $"{name}.X");
    AssertEqual(expected.Y, actual.Y, $"{name}.Y");
    AssertEqual(expected.Z, actual.Z, $"{name}.Z");
}

static void AssertRotation(RotationValue expected, RotationValue actual, string name)
{
    AssertEqual(expected.X, actual.X, $"{name}.X");
    AssertEqual(expected.Y, actual.Y, $"{name}.Y");
    AssertEqual(expected.Z, actual.Z, $"{name}.Z");
    AssertEqual(expected.W, actual.W, $"{name}.W");
}

static void AssertThrows(Action action, string name)
{
    try
    {
        action();
    }
    catch (ArgumentException)
    {
        return;
    }

    throw new InvalidOperationException($"{name}: expected ArgumentException");
}

static void AssertTrue(bool value, string name)
{
    if (!value)
    {
        throw new InvalidOperationException($"{name}: expected true");
    }
}

static void AssertFalse(bool value, string name)
{
    if (value)
    {
        throw new InvalidOperationException($"{name}: expected false");
    }
}

static int[] CreateFrameTimes(int count)
{
    int[] values = new int[count];
    for (int index = 0; index < count; index++)
    {
        values[index] = index;
    }

    return values;
}

static PositionValue[] CreatePositions(int count)
{
    return new PositionValue[count];
}

static RotationValue[] CreateRotations(int count)
{
    RotationValue[] values = new RotationValue[count];
    for (int index = 0; index < count; index++)
    {
        values[index] = RotationValue.Identity;
    }

    return values;
}

sealed class TestPositionTarget : IPositionTarget
{
    public TestPositionTarget(int targetId)
    {
        TargetId = targetId;
    }

    public int TargetId { get; }

    public PositionValue LastPosition { get; private set; }

    public void ApplyPosition(PositionValue position)
    {
        LastPosition = position;
    }
}

sealed class TestRotationTarget : IRotationTarget
{
    public TestRotationTarget(int targetId)
    {
        TargetId = targetId;
    }

    public int TargetId { get; }

    public RotationValue LastRotation { get; private set; }

    public void ApplyRotation(RotationValue rotation)
    {
        LastRotation = rotation;
    }
}
