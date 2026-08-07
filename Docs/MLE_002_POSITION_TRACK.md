# MLE-002 PositionTrack

## Purpose

Evaluate deterministic position data from inspector-authored keyframes.

## Scope

- `PositionValue` represents an engine-independent 3D position.
- `PositionKeyframe` stores a non-negative replay time and a position.
- `PositionTrack` has one non-negative target ID and one or more keyframes.
- Keyframe times must be strictly increasing.

## Evaluation

- Before the first keyframe, return the first value.
- After the last keyframe, return the last value.
- Between two keyframes, use linear interpolation.

## Non-goals

- Unity Transform access.
- UdonSharp behaviour.
- Rotation, IK, avatar bones, or network transport.

## Verification

Run the console tests in `Tests/TimelineClockTests`.
