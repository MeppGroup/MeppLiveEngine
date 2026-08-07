# MLE-008 回転タイムラインのUnity設定

## 目的

位置タイムラインと同じ再生時刻を使い、ワールド内オブジェクトのローカル回転を再生する。

## 設定

1. Hierarchyで空のGameObjectを作成し、`MLE Rotation Timeline` と命名する。
2. `Mle Udon Rotation Timeline` を追加する。
3. 同期方式は `None` にする。
4. `Keyframe Times` の要素数を3にし、`0`、`2`、`4` を設定する。
5. `Keyframe Euler Angles` の要素数を3にする。
6. 回転テストとして、各要素に次を設定する。

| 要素 | X | Y | Z |
| --- | ---: | ---: | ---: |
| 0 | 0 | 0 | 0 |
| 1 | 0 | 0 | 90 |
| 2 | 0 | 0 | 0 |

7. `MLE Playback Controller` の `Rotation Timeline` 欄へ、`MLE Rotation Timeline` をドラッグする。
8. シーンを保存してPlayを実行する。

## 注意

標準Cubeや、X/Z方向が対称なポールはY軸の180度回転では見た目が変わらない。最初の動作確認は、Z軸90度のように形状の変化が見える回転を使う。
