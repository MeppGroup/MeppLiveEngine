# MLE-014 Performer Playback Engine

## 目的

位置と回転を別々の時計で動かさず、1つの再生時刻で演者の状態として評価する。

## 構成

```text
TimelineClock
  ├─ PositionTrack[] -> PositionTargetBinder
  └─ RotationTrack[] -> RotationTargetBinder
```

`PerformerPlaybackEngine` が時計を1回だけ進め、位置と回転の全トラックを同じ時刻で適用する。

## 現在保証すること

- 位置トラックと回転トラックを同じ時刻で評価する。
- 各トラックはTarget ID経由で対象へ適用される。
- 実際に適用できたトラック数を返す。

## 対象外

- Humanoidリグ
- IK
- VRChatのUdonSharp統合
- ネットワーク同期と遅延補正
