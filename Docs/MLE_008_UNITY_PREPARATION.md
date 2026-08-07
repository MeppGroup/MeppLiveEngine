# MLE-008：回転タイムラインのUnity準備

## Unityで必要な操作

Unityを開いた時に、Projectウィンドウの `Assets > MeppLiveEngine > Runtime` で右クリックし、次を作成します。

`Create > U# script > MleUdonRotationTimeline`

## その後にCodexが行う作業

- 生成されたU#スクリプトへ回転タイムラインのコードを設定
- `MleUdonPositionTarget` へローカル回転の適用機能を追加
- `MleUdonPositionPlaybackController` が位置と回転を同じ再生時刻で評価するよう変更
- UnityとVRChatでのテスト手順を作成

## 今回のテスト内容

Cubeが `0秒: 0度` → `2秒: 180度` → `4秒: 0度` とY軸回転しながら、位置再生も維持することを確認します。
