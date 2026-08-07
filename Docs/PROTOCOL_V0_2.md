# MLE Presentation Protocol v0.2

状態: 実証用。Gate 5合格までは互換性を保証しない。

## 目的

別々のVRChatインスタンスが、同じモーションWindowと同じ絶対表示時刻から、同じ姿勢を復元できるようにする。

## JSON例

```json
{
  "version": 2,
  "streamId": "mle-test-show",
  "generation": 1,
  "sequence": 12,
  "presentationStartUnixMs": 1784376000000,
  "frameTimesMs": [0, 50],
  "targetIds": [1, 2],
  "positions": [
    0, 0, 0,
    0, 0, 0,
    1, 0, 0,
    0, 1, 0
  ],
  "rotations": [
    0, 0, 0, 1,
    0, 0, 0, 1,
    0, 0.7071068, 0, 0.7071068,
    0, 0, 0.7071068, 0.7071068
  ],
  "isFinal": false
}
```

## フィールド

| 名前 | 型 | 意味 |
|---|---|---|
| `version` | integer | Protocol version。v0.2では2のみ |
| `streamId` | string | 配信を識別する不変ID |
| `generation` | integer | 同じstreamの再起動・構成変更を識別 |
| `sequence` | integer | Generation内で単調増加するWindow番号 |
| `presentationStartUnixMs` | integer | Frame 0を表示するUnix UTCミリ秒 |
| `frameTimesMs` | integer array | Frame 0からの相対時刻。厳密な昇順 |
| `targetIds` | integer array | Generation中は順序と内容を固定 |
| `positions` | number array | `frame -> target -> xyz` の平坦配列 |
| `rotations` | number array | `frame -> target -> xyzw` の平坦配列 |
| `isFinal` | boolean | このWindow以降に新Frameがないことを示す |

## 配列レイアウト

`frameCount = frameTimesMs.length`、`targetCount = targetIds.length` とする。

- `positions.length == frameCount * targetCount * 3`
- `rotations.length == frameCount * targetCount * 4`
- Sample順は `frame -> target -> component`

## 時刻と遅延

送信側は、意図的遅延を含めて表示開始時刻を1つだけ決める。

```text
presentationStartUnixMs = captureStartUnixMs + targetDelayMs
```

受信側は遅延値を再計算しない。

```text
playbackTimeMs = networkUtcNowUnixMs - presentationStartUnixMs
```

`playbackTimeMs < 0` なら開始待ちとする。

`presentationStartUnixMs` は現在のUnixミリ秒規模でIEEE 754 Doubleの整数精度範囲内にある。VRCJsonでDoubleとして受信後、整数・範囲を検証してlongへ変換する。

## Window更新規則

- 同じGenerationでは大きいSequenceだけを候補にする。
- 各Windowは自己完結し、単独で姿勢を評価できる。
- 新Windowは全検証後にだけ現在値と交換する。
- 不正Window、重複、古いSequenceは現在の有効Windowを壊さない。
- 新Generationは、新しいTarget構成と時刻契約として扱う。
- 現在時刻をカバーしない場合は最後の有効姿勢を保持する。

## 必須検証

- 必須フィールドが存在し、型が一致する。
- 数値が有限で、許可範囲内にある。
- `streamId` が空でない。
- `generation` と `sequence` が0以上である。
- FrameとTargetが1件以上ある。
- Frame時刻が厳密な昇順である。
- Target IDが0以上で重複しない。
- Position・Rotation配列長が一致する。
- Quaternionがゼロ長でない。
- 実装プロファイルの最大Frame数・Target数・文字列長を超えない。

PoCプロファイルは2 Target、最大800 Frameから始め、実測後に変更する。

## Version 1からの変更

- `showStartMs` と `delayMs` を廃止した。
- `presentationStartUnixMs` を追加した。
- `generation` と `isFinal` を追加した。
- `frameTimes` を整数ミリ秒の `frameTimesMs` に変更した。
- 単一チャンクではなく、自己完結する表示Windowとして定義した。

Version 1はローカル回帰試験専用とし、外部マルチインスタンス配信には使わない。

## 未確定事項

- 継続更新で使う配信元
- 同一URL更新またはEditor設定済みURLプールのどちらを採用するか
- HTTPキャッシュの実測結果
- Window長と最大payload
- 量子化・圧縮

これらはGate 3以降の測定で決める。
