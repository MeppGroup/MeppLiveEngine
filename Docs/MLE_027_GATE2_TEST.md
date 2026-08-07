# MLE-027：外部JSONと2インスタンス開始時刻

## 目的

同じ外部JSONを、別々のVRChatインスタンスが1回ずつ取得し、JSON内の同じ絶対UTC時刻から再生できるか確認する。

## 実装する範囲

- `VRCStringDownloader`による1回だけのJSON取得
- Protocol v2だけを外部入力として許可
- `Networking.GetNetworkDateTime()`をUnixミリ秒へ変換
- 取得が遅れても共通現在時刻の位置へ追いつく
- 実際の開始時刻と予定時刻との差をログ出力

継続取得、再試行、キャッシュ対策、ライブキャプチャはGate 3以降とする。

## 配信元

Gate 2ではVRChatの信頼済みURLに含まれるGitHub Pagesを使う。

```text
https://meppgroup.github.io/MeppAIWorkspace/mle/gate2-<試験ID>.json
```

同じURLを上書きせず、試験ごとに新しいファイル名を作る。

## 試験JSONの作成

`Scripts/New-Gate2TestFixture.ps1`を実行すると、現在時刻より15分先を開始時刻にしたJSONが次へ作成される。

```text
F:\MeppAIWorkspace\MeppAIWorkspace\docs\mle
```

必要なら`-LeadMinutes 30`のように待ち時間を変更できる。

## UnityへのURL設定

1. 生成ツールが表示した`URL=`の後ろをコピーする。
2. Unityで対象シーンを開く。
3. `Tools` → `MLE` → `Configure Gate 2 URL From Clipboard`を1回押す。

これで`Load Remote On Start`、URL、シーン保存が自動設定される。Inspectorへ手入力する必要はない。

## 暫定合格条件

- 両方が同じ`streamId`、`generation`、`sequence`を受信する。
- 別インスタンスで2回連続して開始できる。
- 開始差が250ms以内である。
- 赤いエラーが0件である。

別インスタンス間の時計精度はVRChat公式には保証されていない。Gate 2はGo / No-Go実測であり、不合格なら継続配信を実装する前に時計方式を見直す。
