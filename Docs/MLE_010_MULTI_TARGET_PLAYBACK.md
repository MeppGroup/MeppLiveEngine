# MLE-010 複数ターゲット再生

## 目的

1つの再生時刻から、複数のワールド内オブジェクトへ位置・回転を適用できることを検証する。

## 今回の検証対象

- 3つの独立したテスト用オブジェクト
- 同じ再生時刻
- オブジェクトごとに異なる位置タイムライン
- 必要なオブジェクトだけに回転タイムライン
- ローカル再生のみ

## 実装方針

既存の `MleUdonPositionPlaybackController` に追加する配列は、同じ添字の要素を1つの再生対象として扱う。

```text
Additional Position Targets[0]   -> Additional Position Timelines[0]   -> Additional Rotation Timelines[0]
Additional Position Targets[1]   -> Additional Position Timelines[1]   -> Additional Rotation Timelines[1]
Additional Position Targets[2]   -> Additional Position Timelines[2]   -> Additional Rotation Timelines[2]
```

回転が不要な場合は、`Additional Rotation Timelines` を空配列にしてよい。

## 明確に対象外のもの

- Humanoidアバターのボーン制御
- IK
- 足・手・頭のトラッキング入力
- 外部通信
- VRChatのネットワーク同期
- 複数インスタンス

複数のCubeやPoleが動くことは、アバター再生・マルチインスタンス配信の実証ではない。この検証では、複数ターゲットを同じ時刻で扱う再生基盤だけを確認する。
