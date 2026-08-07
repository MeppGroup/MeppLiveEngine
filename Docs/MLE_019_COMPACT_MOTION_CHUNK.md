# MLE-019 Compact Motion Chunk

## 目的

JSONの制作データを、そのままUdonへ渡さず、Udonの同期配列に写しやすい固定レイアウトへ変換する。

## レイアウト

```text
Sequence: int
FrameTimes: float[frameCount]
TargetIds: int[targetCount]
Positions: PositionValue[frameCount * targetCount]
Rotations: RotationValue[frameCount * targetCount]
```

サンプル配列の添字は次で求める。

```text
sampleIndex = frameIndex * targetCount + targetIndex
```

## 不変条件

- Sequenceは0以上
- FrameTimesは0以上かつ厳密な昇順
- TargetIdsは0以上かつ一意
- PositionとRotationの要素数は `frameCount * targetCount`

## バイト数の目安

値本体だけなら、1対象・1フレームあたり位置12バイト＋回転16バイトで約28バイトとなる。実際のVRChat送信サイズには配列・同期のオーバーヘッドが加わるため、この値だけで帯域可否を判断しない。

## 対象外

- Udon同期コード
- 圧縮アルゴリズム
- 外部サーバー
- 複数インスタンス配信
