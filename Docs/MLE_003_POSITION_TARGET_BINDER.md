# MLE-003 PositionTargetBinder

## Purpose

Connect a `PositionTrack` to one object without introducing Unity dependencies into the core timeline model.

## Contract

- Every receiving object implements `IPositionTarget`.
- Every target has one unique, non-negative `TargetId`.
- `PositionTargetBinder` evaluates a track and applies its value to the matching target.

## Failure handling

- Duplicate or null targets are rejected during construction.
- An unknown target ID returns `false` and performs no update.

## Next adapter

The VRChat/UdonSharp layer will implement `IPositionTarget` by applying `PositionValue` to a world-local Transform. That adapter is intentionally outside this core step.
