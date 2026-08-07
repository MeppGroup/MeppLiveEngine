# MLE Architecture v0.1

> Historical local-playback baseline. The current critical-path design is [ARCHITECTURE_V0_2.md](ARCHITECTURE_V0_2.md), and the current execution order is [ROADMAP_V0_2.md](ROADMAP_V0_2.md).

## Objective

Prove delayed timeline playback of one world-local performer object in a VRChat World.

## In scope

1. A local `TimelineClock` advances a replay time.
2. A `PlaybackController` supplies time from UdonSharp's frame loop.
3. A `PositionTrack` evaluates position keyframes for one target ID.
4. A `WorldObjectBinder` maps that target ID to a Transform in the world.
5. The test scene replays the same motion deterministically from inspector-authored data.

## Not in scope

- External transport or server implementation.
- Direct sockets, WebSockets, client modification, or player duplication.
- Avatar bone, face, lighting, camera, audience, or audio synchronization.
- Capacity claims for 300, 3,000, or more viewers.

## Runtime direction

The project has two layers:

```text
UdonSharp wrapper
  -> Playback controller
    -> Timeline clock and keyframe evaluation
      -> World object binder
        -> Transform of the performer object
```

The pure timeline model should avoid Unity dependencies where possible. The UdonSharp wrapper is responsible for Unity and VRChat interaction.

## Validation order

1. Inspector-authored local playback.
2. Buffered chunk parsing from a controlled local data source, if VRChat's supported APIs allow it.
3. Two-instance consistency test.
4. Measure CPU, memory, payload size, and observed delay.

No later phase starts until the preceding phase is demonstrated and documented.
