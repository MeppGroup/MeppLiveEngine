# MLE-013 Core複数ターゲット再生エンジン

## 目的

UnityやVRChatに依存しない層で、1つの再生時刻から複数の位置トラックを評価する。

## 設計

`MultiPositionPlaybackEngine` は次を受け取る。

- `TimelineClock`
- 複数の `PositionTrack`
- `PositionTargetBinder`

各 `PositionTrack` は一意の `TargetId` を持ち、Binderが対応する対象へ評価結果を渡す。

## 保証

- 空のトラック一覧は拒否する。
- nullトラックは拒否する。
- 同じTarget IDのトラックを2つ渡すことは拒否する。
- 適用できた対象数を返す。

## 対象外

- Unity Transformへの直接適用
- UdonSharpラッパーへの統合
- 回転トラックの複数再生
- ネットワーク同期
