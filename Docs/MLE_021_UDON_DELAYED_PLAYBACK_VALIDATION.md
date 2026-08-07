# MLE-021 Udon遅延再生の検証

## 目的

VRChatの同期ネットワーク時刻を使い、ワールド内のMLEタイムラインを設定時間だけ遅らせて再生する。

## 追加設定

`MleUdonPositionPlaybackController` に次の設定を追加した。

- `Use Synchronized Delayed Playback`
- `Schedule Delay From World Load`
- `Presentation Delay Seconds`（初期値20秒）
- `Synchronized Show Start Milliseconds`

## 動作モード

### 単一インスタンス検証

`Use Synchronized Delayed Playback` と `Schedule Delay From World Load` を有効にする。ワールド開始時のVRChat同期時刻を記録し、20秒後にタイムライン0秒から再生する。

これは遅延再生の動作確認用であり、別々の時刻に作られたインスタンスを同期するものではない。

### マルチインスタンス運用

`Schedule Delay From World Load` を無効にし、全インスタンスへ同じ `showStartMilliseconds` を渡して `ScheduleDelayedPlaybackAt` を呼ぶ。

各インスタンスは毎フレーム、次の式で表示時刻を再計算する。

```text
replayTime = (networkNow - showStart - presentationDelay) * playbackSpeed
```

遅延によって転送の揺らぎを吸収できるが、同じ `showStartMilliseconds` とモーションデータを各インスタンスへ配信する経路は別途必要である。

## 注意

`Networking.GetServerTimeInMilliseconds` は同期・オフセット用途の値で、周回する。差分計算は短期間のライブを前提とする。長時間運用と周回境界は別の検証項目とする。

公式資料:

- https://creators.vrchat.com/worlds/udon/vrc-graphics/vrchat-shader-globals/

## 今回の手動確認

1. `MLE Playback Controller` を選ぶ。
2. `Use Synchronized Delayed Playback` を有効にする。
3. `Schedule Delay From World Load` を有効にする。
4. 最初の確認だけ `Presentation Delay Seconds` を `3` にする。
5. Playを押す。
6. 3秒間停止し、その後に既存タイムラインが動くことを確認する。
