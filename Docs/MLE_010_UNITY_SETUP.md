# MLE-010 複数ターゲット再生のUnity設定

## 目的

既存のポールに加え、2つのテスト用オブジェクトを同じ再生時刻で動かす。

## 作成するもの

- `MLE Marker A`：上下に移動するCube
- `MLE Marker B`：前後に移動するCube
- それぞれの位置タイムライン

## 手順

1. Unityを開き、スクリプトのコンパイルが終わるまで待つ。
2. Hierarchyで **3D Object > Cube** を2回作成し、名前を `MLE Marker A` と `MLE Marker B` にする。
3. 両方のMarkerに `Mle Udon Position Target` を追加する。`Target Transform` は空欄のままでよい。
4. 空のGameObjectを2つ作り、`MLE Marker A Timeline` と `MLE Marker B Timeline` にする。
5. 両方のTimelineに `Mle Udon Position Timeline` を追加する。
6. 両方のTimelineで `Keyframe Times` を3個にし、`0`、`2`、`4` を設定する。
7. `MLE Marker A Timeline` の `Keyframe Positions` を3個にし、次を設定する。

| 要素 | X | Y | Z |
| --- | ---: | ---: | ---: |
| 0 | -2 | 1 | 0 |
| 1 | -2 | 3 | 0 |
| 2 | -2 | 1 | 0 |

8. `MLE Marker B Timeline` の `Keyframe Positions` を3個にし、次を設定する。

| 要素 | X | Y | Z |
| --- | ---: | ---: | ---: |
| 0 | 2 | 1 | 0 |
| 1 | 2 | 1 | 2 |
| 2 | 2 | 1 | 0 |

9. `MLE Playback Controller` を選択する。
10. `Additional Position Targets` の要素数を `2` にして、順番に `MLE Marker A`、`MLE Marker B` をドラッグする。
11. `Additional Position Timelines` の要素数を `2` にして、順番に `MLE Marker A Timeline`、`MLE Marker B Timeline` をドラッグする。
12. `Additional Rotation Timelines` の要素数は `0` のままにする。
13. 保存してPlayを実行する。

## 成功条件

- 既存のポールが従来どおり移動・回転する。
- Marker Aが上下へ移動する。
- Marker Bが前後へ移動する。
- 3つの動作が同じ再生開始時刻から繰り返される。

## 注意

これは複数の独立オブジェクトの再生検証であり、アバターの骨格制御やIKの検証ではない。
