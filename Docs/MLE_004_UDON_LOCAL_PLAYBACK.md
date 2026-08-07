# MLE-004：Udonによるローカル再生

## 目的

VRChatワールド内に置いた1つのオブジェクトが、Inspectorで設定した位置キーフレームどおりに動くことを確認します。

## 追加したスクリプト

- `MlePositionTarget`：オブジェクトの位置を受け取って反映します。
- `MlePositionPlaybackController`：キーフレームを毎フレーム評価して、対象へ渡します。

## 今回はまだやらないこと

- 複数インスタンスへの同期
- サーバー、OSC、外部API、外部通信
- プレイヤーアバターの操作
- ボーン、表情、音声の同期

## 先に必要なこと

UdonSharpは、C#ファイルに対応する **UdonSharp Program Asset** が必要です。今回のC#ファイルは外部から追加したため、この資産がまだありません。

まずUnityのProjectウィンドウで `Assets > MeppLiveEngine > Runtime` を開き、右クリックして **Create > U# script** を選びます。次の2つを作成してください。

- `MleUdonPositionTarget`
- `MleUdonPositionPlaybackController`

作成直後の中身は、まだ変更しません。2つのファイルと、同名のUdonSharp Program Assetが並んだ状態をスクリーンショットで送ってください。こちらで、その資産に対応した安全なコードへ切り替えます。

## その後のUnity設定手順

上の資産作成とコード差し替えが済んだ後に、次を実施します。

1. UnityのProjectウィンドウで `Assets > Scenes > VRCDefaultWorldScene.unity` をダブルクリックします。
2. Hierarchyウィンドウで右クリックし、**Create Empty** を選びます。名前を `MLE Performer` にします。
3. `MLE Performer` を選択し、Inspectorの **Add Component** から `MleUdonPositionTarget` を追加します。
4. Hierarchyで再度 **Create Empty** を選び、名前を `MLE Playback Controller` にします。
5. `MLE Playback Controller` を選択し、**Add Component** から `MleUdonPositionPlaybackController` を追加します。
6. Inspectorの **Position Target** 欄へ、Hierarchyの `MLE Performer` をドラッグ＆ドロップします。
7. **Keyframe Times** のサイズを `3` にし、順に `0`、`2`、`4` を入力します。
8. **Keyframe Positions** のサイズを `3` にし、順に `(0, 0, 0)`、`(2, 0, 0)`、`(0, 0, 0)` を入力します。
9. Unity上部の再生ボタン（▶）を押します。`MLE Performer` が右へ移動し、元へ戻れば成功です。

## 成功条件

毎回同じ動きで再生され、Unity Consoleにエラーが出ないこと。

## 次に進む条件

このローカル再生が成功してから、再利用可能なタイムライン形式や、規約内で可能なバッファ入力方式を検討します。
