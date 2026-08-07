# Mepp Live Engine アーキテクチャ v0.2

## 目的

外部で生成されたモーションを意図的に遅延させ、別々のVRChatインスタンスで同じ時刻にワールド内3Dオブジェクトとして再生する。

v0.2は2ターゲットのPoCに限定する。人体リグは、通信・共通時計・継続再生を証明した後に載せる。

## 全体構成

```text
テストデータ / 将来の演者モーション
  -> 20Hzへ整形
  -> Presentation Window JSON
  -> 許可済みHTTP配信元
  -> VRCStringDownloader
  -> 検証・原子的なWindow交換
  -> 共通UTC時計から再生時刻を算出
  -> 位置Lerp / 回転Slerp
  -> Target ID Binder
  -> ワールド内3Dオブジェクト
```

## PoCで持つ責務

### 1. Producer

- モーションを20Hzへ整形する。
- Frame 0の表示予定時刻 `presentationStartUnixMs` を決める。
- 意図的遅延は `captureStartUnixMs + targetDelayMs` で算出する。
- 自己完結型のPresentation Window JSONを原子的に公開する。

ProducerはGate 2までは固定テストJSONで代用する。ライブキャプチャは作らない。

### 2. Feed Transport

- VRChatの `VRCStringDownloader` だけを使う。
- 取得要求は5秒以上空ける。
- URLはEditor時に設定済みの `VRCUrl` を使う。
- Gate 2は不変JSONを1回だけ取得する。
- 継続取得のURL・キャッシュ方式はGate 3で実測してから固定する。

実行時に任意の `VRCUrl` を生成できず、同一URLのキャッシュ挙動も公式には保証されていない。したがって、無限の連番URLや同一URLの常時更新を設計上の既成事実にしない。

### 3. Presentation Receiver / Runtime

Gate 5までは、既存 `MleUdonPresentationChunkReceiver` をPoC用Runtimeとして拡張し、Program Assetやシーン配線を増やさない。

責務:

- JSONを候補領域へ解析する。
- Version、Stream、Generation、Sequence、配列長、数値範囲を検証する。
- 完全に有効な場合だけ、現在のWindowを置き換える。
- Target IDをTransformへ一度だけ解決する。
- 共通フレームカーソルを進め、全Targetへ姿勢を適用する。

JSON受信前に現在の有効データを無効化してはならない。

### 4. Clock

Version 2では `showStartMs` と `delayMs` を廃止し、Frame 0の絶対表示時刻 `presentationStartUnixMs` を使う。

```text
playbackTimeMs = networkUtcNowUnixMs - presentationStartUnixMs
```

VRChat側の候補時計は `Networking.GetNetworkDateTime()` とする。ただし、公式API一覧はメソッドの存在を示すだけで、別インスタンス間の精度を保証していない。Gate 2で実測し、成立しなければ時刻設計を変更する。

既存の `Networking.GetServerTimeInMilliseconds()` はローカル回帰試験には残せるが、32bit値で絶対時刻としての意味がなく周回するため、外部配信の時刻契約には使わない。

### 5. Pose Sampler

- `frameTimesMs` は厳密な昇順とする。
- 全Targetで共通のフレームカーソルを使う。
- 位置は `Vector3.Lerp`、回転は `Quaternion.Slerp` で補間する。
- 再生時刻がWindow外なら、最後の有効姿勢を保持する。
- 新Windowが現在時刻を再びカバーしたら、古い続きではなく共通現在時刻へ復帰する。

### 6. Target ID Binder

- JSONのTarget IDとワールド内Transformの対応は受信時にキャッシュする。
- 毎フレームのHierarchy検索は禁止する。
- Generation中のTarget配列変更は拒否する。構成変更は新Generationで行う。

## Presentation Window

初期の継続配信では、Manifestと小チャンクを別々に取得せず、1回のレスポンスに現在の再生に必要な範囲を含める。

20秒遅延、5秒取得周期、1回の取得失敗を想定する場合、25〜30秒分を初期値とする。Window長は固定仕様ではなく、payloadサイズ・Udon解析時間・欠落率を測って調整する。

各Windowは次を満たす。

- 自己完結している。
- `generation` と単調増加する `sequence` を持つ。
- Frame時刻はストリーム先頭からの相対ミリ秒である。
- 新しいWindowが不正でも、古い有効Windowを保持できる。
- 終了Windowを明示できる。

## 状態機械

```text
Empty
  -> WaitingStart   有効Windowを受信、開始時刻前
  -> Playing        開始時刻到達かつ現在時刻をカバー
  -> Starved        現在時刻をカバーするデータなし
  -> Playing        新Windowで共通現在時刻を再びカバー
  -> Completed      終了Windowを再生完了

設定またはProtocolが致命的に不正な場合だけ Error
```

複数のboolの組み合わせで状態を表現せず、1つの状態値で管理する。

## 障害時の方針

| 状況 | 動作 |
|---|---|
| 不正JSON | 拒否し、直前の有効Windowを保持 |
| 重複Sequence | 無視 |
| 古いGeneration | 無視 |
| 新Generation | 状態とTarget構成を安全に初期化 |
| 一時的な取得失敗 | 現在のWindowで継続 |
| データ枯渇 | 最後の姿勢で停止 |
| 復帰 | 共通現在時刻へSeekして再開 |
| 終了 | 最終姿勢を保持 |

PoCでは勝手な再スタート、先頭からの再生、姿勢非表示を行わない。

## 既存コードの扱い

- `MleUdonPositionPlaybackController` はローカル回帰試験用として凍結する。
- Inspectorタイムラインは回帰試験用に残すが、配信経路では使わない。
- Coreの `CompactMotionChunk`、`MotionChunkSequenceBuffer`、`BufferedPresentationScheduler` は参考実装と自動テスト資産として残す。
- Gate 5まではCore抽象化を増やさず、Udonの端から端までの挙動を先に完成させる。
- Gate 5合格後にのみ、Receiver、Buffer、Samplerの分割が本当に必要か判断する。

## 性能方針

- 数値配列は平坦な配列のまま扱う。
- 毎フレームの配列生成、文字列処理、Target検索をしない。
- Window交換時だけ検証・バインドする。
- 量子化、差分圧縮、バイナリ風パッキングは、JSONサイズとUdon解析時間を測った後に行う。
- 2ターゲットで失敗する問題を、人体用最適化で隠さない。

## 手動検証を行う地点

1. Gate 1完了時: Unity + VRChat Build & Test
2. Gate 2完了時: 2クライアント・2インスタンス
3. Gate 4完了時: 1インスタンス15分
4. Gate 5完了時: 2インスタンス10分

それ以外はCore自動テスト、JSON fixture、Editor検証を優先する。
