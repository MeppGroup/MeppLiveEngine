# MLE-007：タイムライン分離後のUnity設定

## 目的

位置キーフレームを再生コントローラーから `MleUdonPositionTimeline` へ移します。

## 操作手順

1. Hierarchyで右クリックし、**Create Empty** を選びます。名前を `MLE Position Timeline` にします。
2. `MLE Position Timeline` に **Mle Udon Position Timeline** を追加します。
3. 同コンポーネントの **Synchronization Method** を `None` にします。
4. **Keyframe Times** のSizeを `3` にし、`0`、`2`、`4` を入力します。
5. **Keyframe Positions** のSizeを `3` にし、`(0, 0, 0)`、`(2, 0, 0)`、`(0, 0, 0)` を入力します。
6. `MLE Playback Controller` を選びます。
7. **Position Target** は `MLE Performer` のままにします。
8. 新しい **Position Timeline** 欄へ、`MLE Position Timeline` をドラッグ＆ドロップします。
9. コントローラーの同期方式が `None` であることを確認します。
10. 保存してからUnityの▶で確認します。Cubeが以前と同じく右へ移動して戻れば成功です。

## 注意

再生コントローラーからはキーフレーム配列を削除しました。数値は必ず `MLE Position Timeline` 側へ入力します。
