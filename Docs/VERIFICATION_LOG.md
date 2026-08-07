# MLE Verification Log

## MLE-004 Local Udon Playback

- Date: 2026-07-16
- Result: Passed
- Evidence: The user confirmed that the visible Cube child of `MLE Performer` moved right and returned in Unity Play mode.
- Scope: One world-local object, inspector-authored position keyframes, local playback only.
- Udon synchronization: `None` on both MLE Udon behaviours.
- Excluded: Network synchronization, external input, server transport, player avatar control, and multi-instance validation.

## Observed warning

Unity reported that more than one Event System was active. This warning was not treated as the cause of the local transform playback result. It must be investigated before an event-ready scene is built.

## MLE-006 VRChat Build & Test

- Date: 2026-07-16
- Result: Passed
- Evidence: The user confirmed that the Cube child of `MLE Performer` moved right and returned inside the VRChat Build & Test client.
- Scope: One world-local object, inspector-authored position keyframes, UdonSharp playback, and no MLE network synchronization.
- Excluded: Multi-instance consistency, external input, server transport, player avatar control, and scale validation.

## MLE-007 Separated Udon Position Timeline

- Date: 2026-07-16
- Result: Passed
- Evidence: The user confirmed that the Cube repeated the expected right-and-return motion after keyframe data was moved from the playback controller into `MleUdonPositionTimeline`.
- Scope: One world-local object, one Udon timeline component, local UdonSharp playback, and no MLE network synchronization.
- Excluded: External input, transport, multi-instance consistency, player avatar control, and scale validation.

## MLE-008 Local Position and Rotation Playback

- Date: 2026-07-16
- Result: Passed
- Evidence: The user confirmed that `MLE_TestPole` moved according to the position timeline and visibly rotated during Unity Play mode when the middle rotation keyframe was set to Z = 90 degrees.
- Scope: One world-local object, inspector-authored position and Euler-angle rotation keyframes, and local UdonSharp playback.
- Udon synchronization: No MLE network synchronization was added.
- Excluded: VRChat Build & Test rotation verification, multi-instance consistency, external input, transport, player avatar control, bone-level motion, and scale validation.

## MLE-009 VRChat Position and Rotation Playback

- Date: 2026-07-16
- Result: Passed
- Evidence: The user confirmed in VRChat Build & Test that `MLE_TestPole` moved according to the position timeline, visibly rotated during playback, and returned to its initial state.
- Scope: One world-local object, inspector-authored position and Euler-angle rotation keyframes, and UdonSharp playback in the VRChat client.
- Udon synchronization: No MLE network synchronization was added.
- Excluded: Multi-instance consistency, external input, transport, server use, player avatar control, bone-level motion, and scale validation.

## MLE-010 Local Additional Target Playback

- Date: 2026-07-18
- Result: Passed
- Evidence: The user confirmed in Unity Play mode that the existing pole continued its position-and-rotation playback while `MLE Marker A` followed its additional position timeline.
- Scope: One primary world-local target plus one additional world-local target, evaluated from the same local replay time.
- Udon synchronization: No MLE network synchronization was added.
- Excluded: VRChat Build & Test verification for the additional target, multiple additional targets, multi-instance consistency, IK, avatar bones, external input, and transport.

## MLE-011 VRChat Additional Target Playback

- Date: 2026-07-18
- Result: Passed
- Evidence: The user confirmed in VRChat Build & Test that the pole completed its position-and-rotation playback while `MLE Marker A` completed its additional upward-and-return position playback.
- Scope: One primary world-local target plus one additional world-local target, evaluated from the same local replay time in the VRChat client.
- Udon synchronization: No MLE network synchronization was added.
- Excluded: Multiple additional targets, multi-instance consistency, IK, avatar bones, external input, transport, and server use.

## MLE-015 Local Udon Target ID Binding

- Date: 2026-07-18
- Result: Passed
- Evidence: The user confirmed in Unity Play mode that both the pole and `MLE Marker A` moved after the controller was switched to Target ID binding.
- Scope: Two world-local targets, position and rotation timelines resolved through Target ID, and local UdonSharp playback.
- Udon synchronization: No MLE network synchronization was added.
- Excluded: VRChat Build & Test verification for Target ID binding, multi-instance consistency, IK, avatar bones, external input, transport, and server use.

## MLE-016 VRChat Udon Target ID Binding

- Date: 2026-07-18
- Result: Passed
- Evidence: The user confirmed in VRChat Build & Test that the pole and `MLE Marker A` both played correctly while `Use Target Id Binding` was enabled.
- Scope: Two world-local targets, position and rotation timelines resolved through Target ID, and UdonSharp playback in the VRChat client.
- Udon synchronization: No MLE network synchronization was added.
- Excluded: Multi-instance consistency, IK, avatar bones, external input, transport, server use, and dynamic remote data loading.

## MLE-021 Local Udon Delayed Presentation

- Date: 2026-07-18
- Result: Passed
- Evidence: The user confirmed in Unity Play mode that playback waited for the configured delay and then both existing targets moved.
- Scope: One local Unity instance, VRChat synchronized network time API, delayed timeline start, and the existing Target ID playback configuration.
- Presentation delay: Verified with a shortened 3-second test value; the intended live default remains 20 seconds.
- Excluded: VRChat Build & Test verification, two-instance start-offset measurement, remote JSON loading, chunk buffering in Udon, and external multi-instance transport.

## MLE-025 Local Udon Presentation JSON Receiver

- Date: 2026-07-18
- Result: Passed
- Evidence: Unity Editor logged `MLE presentation chunk loaded: mle-local-test sequence=0 frames=2 targets=2`, and the user confirmed the Play-mode test completed with the existing two targets starting after the configured delay.
- Scope: Built-in Version 1 presentation JSON, VRCJson validation, automatic playback-controller binding, a 3-second synchronized-time delay, and the existing Target ID timelines.
- Udon synchronization: `NoVariableSync`; the receiver does not distribute presentation data through Udon synchronization.
- Excluded: Applying the received position and rotation arrays directly, remote string loading, repeated chunk polling, two-instance validation, VRChat Build & Test, and production transport.

## MLE-026 Protocol v2 Direct Presentation Playback

- Date: 2026-07-18
- Result: Passed. Automated checks, Unity Play-mode acceptance, and VRChat Build & Test acceptance all succeeded.
- Core evidence: Protocol v1 regression tests and Protocol v2 window, validation, position interpolation, and shortest-path quaternion Slerp tests passed.
- Unity evidence: Unity 2022.3.22f1 compiled the project without C# errors. UdonSharp compiled all 13 scripts successfully three times during the batch preparation run. The user then confirmed that both Protocol v2 targets moved in Unity Play mode.
- VRChat evidence: The user confirmed that both Protocol v2 targets moved in VRChat Build & Test with no reported red errors.
- Scene preparation: The known legacy test fixture was upgraded to a Protocol v2, two-target, three-frame fixture without overwriting custom JSON.
- Runtime scope: Protocol v2 JSON is validated transactionally, Target IDs are resolved once per load, and positions/rotations are applied directly without reading Inspector timelines during playback.
- Compatibility: Protocol v1 remains available only as a local regression path.
- Acceptance: Gate 1 is complete. Protocol v2 direct playback produced the same two-target motion in Unity and VRChat Build & Test.
- Excluded: Shared UTC playback across two instances, remote string loading, rolling windows, performer rig, IK, face, audio, and production transport.

## MLE-027 One-shot Remote Fetch and Shared UTC Playback

- Date: 2026-07-18
- Result: Implementation and automated compilation passed; remote and two-instance acceptance are pending.
- Implementation: The existing receiver can request one Inspector-configured `VRCUrl`, accepts only Protocol v2 for remote input, and preserves the transactional JSON validation path.
- Clock: Remote windows use `Networking.GetNetworkDateTime()` converted to Unix milliseconds. Late receivers evaluate the shared current playback position instead of restarting from local time.
- Evidence: Unity 2022.3.22f1 compiled the project, and UdonSharp compiled all 13 scripts after the Gate 2 receiver changes.
- Logging: Scheduled Unix time, actual first evaluated Unix time, and start offset are logged when playback begins.
- Pending acceptance: Host one immutable fixture on a trusted URL, verify the download in VRChat, then measure two separate instances twice with no red errors and no more than 250 ms start difference.
- Excluded: Repeated downloads, retry policy, mutable-URL cache behavior, rolling windows, production transport, and scale testing.
