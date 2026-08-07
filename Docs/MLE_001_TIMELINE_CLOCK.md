# MLE-001 TimelineClock

## Purpose

`TimelineClock` is the single source of replay time for the local MLE prototype.

## Constraints

- No Unity API.
- No UdonSharp API.
- No `MonoBehaviour`.
- No global state.
- The caller provides elapsed time through `Update(float deltaTime)`.

## Behavior

- `Play()` starts or resumes playback.
- `Pause()` and `Stop()` halt playback without changing the current time.
- `Reset()` moves the replay position to zero without changing playback state.
- `Seek()` clamps negative values to zero.
- Negative `PlaybackSpeed` values are clamped to zero.

## Verification

Run `dotnet run --project Tests/TimelineClockTests/TimelineClockTests.csproj` from the repository root.
