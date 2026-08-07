# Mepp Live Engine Project Rules

Read the MAW rules in `F:\MeppAIWorkspace\MeppAIWorkspace\AI` before work.

Canonical project documents:

- `Docs/ROADMAP_V0_2.md`
- `Docs/ARCHITECTURE_V0_2.md`
- `Docs/PROTOCOL_V0_2.md`
- `Docs/DECISION_LOG_V0_1.md`
- `Docs/VERIFICATION_LOG.md`

## Technical rules

- Target VRChat Worlds only for the current prototype.
- Use supported VRChat SDK and Udon/UdonSharp features only.
- Do not add packages, change Unity or VRC SDK versions, or create network transport without approval.
- Keep the critical prototype limited to two rigid world targets driven directly by presentation JSON.
- Preserve the validated inspector-authored playback path as a regression fixture; do not extend it into the remote runtime.
- Optimize for the two-instance proof before adding performer rig, IK, face, audio, or scale features.
- Do not replace project architecture with generic engine abstractions before a working prototype exists.

## Verification rules

- Report what is measured separately from what is hypothesized.
- Record Unity and VRChat SDK versions before each test phase.
- Run pure Core tests automatically after relevant changes.
- Reserve manual Unity and VRChat checks for roadmap Gate acceptance unless a compile error requires earlier inspection.
- Never represent unpublished third-party internals as facts.
- Public-facing MLE materials must describe the project as independently designed and implemented from public technical research and official VRChat specifications.
- Do not name third-party systems used during research in public-facing materials unless attribution is legally required. If attribution may be required, stop and ask the user before publication.
