# MLE-017 再生データ形式

## 目的

Inspectorで入力したタイムラインと、将来外部から受け取るタイムラインを同じデータ構造として扱えるようにする。

## JSON形式 v1

```json
{
  "version": 1,
  "positionTracks": [
    {
      "targetId": 1,
      "keyframes": [
        { "time": 0, "x": 0, "y": 0, "z": 0 }
      ]
    }
  ],
  "rotationTracks": [
    {
      "targetId": 1,
      "keyframes": [
        { "time": 0, "x": 0, "y": 0, "z": 0, "w": 1 }
      ]
    }
  ]
}
```

## 境界

このJSONの変換処理は制作ツール・将来の中継層向けであり、UdonSharpへ直接入れない。VRChatワールドへデータをどう届けるかは別工程である。

## 不変条件

- versionは1
- Target IDはトラック種別ごとに一意
- キーフレーム時刻は昇順
- 空のタイムラインは無効
