# MLE-007：Udon位置タイムライン

## 目的

現在は再生コントローラーが、再生時間と位置キーフレームの両方を持っています。

この段階では位置キーフレームを `MleUdonPositionTimeline` へ移し、コントローラーは「時間を進めて再生する」ことだけを担当する形に分離します。

## 役割分担

- `MleUdonPositionTimeline`
  - キーフレーム時刻と位置を保持する
  - 指定時刻の位置を評価する
- `MleUdonPositionPlaybackController`
  - 再生時刻を進める
  - タイムラインから評価結果を受け取る
  - `MleUdonPositionTarget` へ適用する
- `MleUdonPositionTarget`
  - 実際のワールド内Transformへ位置を反映する

## 今回はやらないこと

- サーバー通信
- HTTP、OSC、外部API
- 複数インスタンス同期
- タイムラインの保存形式や圧縮

## 成功条件

既存と同じ `0秒 → 2秒 → 4秒` の位置データをタイムラインコンポーネントへ移しても、VRChat内でCubeが同じ動きをすること。
