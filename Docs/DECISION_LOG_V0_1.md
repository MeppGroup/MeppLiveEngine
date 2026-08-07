# MLE Decision Log v0.1

## ADR-001: World-local performer object

**Decision:** Reproduce a performer with an object included in the VRChat world.

**Reason:** This stays within the world-authoring model and avoids attempting to duplicate or control a VRChat player.

## ADR-002: Delayed playback is acceptable

**Decision:** Optimize for consistent replay across instances, not performer-to-audience interaction latency.

**Reason:** The target event format accepts a delay, while every audience instance should view the same buffered timeline.

## ADR-003: Start with local playback

**Decision:** Build the playback and binding path before choosing external transport.

**Reason:** VRChat world networking and external loading impose constraints. Local playback is independently testable and remains useful regardless of the final transport.

## ADR-004: No scale claims without measurement

**Decision:** Do not target a viewer count as a verified capability before load testing.

**Reason:** Network payload, cache behavior, Udon execution cost, world complexity, and the selected transport all affect scale.

## ADR-005: Two-instance proof is the critical path

**Decision:** Freeze the validated local playback path and prioritize direct JSON pose playback, one-time remote loading, shared-time measurement, and a two-instance proof.

**Reason:** Additional local features do not reduce the main project risk: whether separate VRChat instances can obtain and replay the same external performance on a sufficiently consistent clock.

## ADR-006: Manual Sync is not a cross-instance transport

**Decision:** Remove Manual Sync from the required multi-instance path. It may be used only as an optional same-instance diagnostic.

**Reason:** Udon synchronized variables distribute data to players in one instance and cannot connect separate instances.

## ADR-007: Use one absolute presentation start

**Decision:** Protocol Version 2 uses `presentationStartUnixMs` instead of `showStartMs + delayMs`.

**Reason:** The producer can include the intentional delay in one absolute start value, while every receiver performs the same playback-time calculation. The cross-instance accuracy of `Networking.GetNetworkDateTime()` remains a measurement gate, not an assumed guarantee.

## ADR-008: One self-contained window per download

**Decision:** The initial continuous transport fetches one self-contained rolling Presentation Window per allowed download interval instead of fetching a manifest and chunks separately.

**Reason:** String Loading permits only one string download every five seconds. Spending two requests per update adds delay and queue risk before the transport is proven.

## ADR-009: Preserve valid data on receiver failure

**Decision:** Parse remote data transactionally and replace the active window only after every validation succeeds.

**Reason:** A malformed or partial update must not destroy a window that can still be played.
