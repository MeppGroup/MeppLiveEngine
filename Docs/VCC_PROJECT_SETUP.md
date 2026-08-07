# MLE VRChat Test Project Setup

## Purpose

Create an isolated VCC project for the first MLE world-local playback proof.

## Required location

```text
F:\MeppAIWorkspace\Projects\MeppLiveEngine\MLE-VRChat-Test
```

## VCC settings

- Project type: World project
- Template: Empty World
- Project name: `MLE-VRChat-Test`
- Location: the required location above

## Safety rule

Do not reuse `MeppAudioEngine` or any other existing Unity project. MLE must keep its packages, scenes, and test data isolated until the local replay proof is complete.

## Completion check

The created directory must contain at least:

- `Assets`
- `Packages`
- `ProjectSettings`
- `Packages/vpm-manifest.json`

## Next implementation step

Add a UdonSharp adapter that receives a `PositionValue` equivalent and writes it to one world-local Transform. No network transport is added at this stage.
