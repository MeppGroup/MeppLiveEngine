# MLE-020 遅延表示時計

## 目的

複数のVRChatインスタンスで、同じ演出時刻を再生するためのコア時計を定義する。

各インスタンスは、同じ `showStartMilliseconds` と同じ `presentationDelayMilliseconds` を受け取る。各端末が共通の同期時刻を使えば、次の式で同じタイムライン時刻を得られる。

```text
timelineTime = synchronizedNow - showStart - presentationDelay
```

表示開始前は再生しない。

## 例

```text
showStart = 1,000,000 ms
delay = 20,000 ms

1,019,999 ms -> まだ開始しない
1,020,000 ms -> タイムライン 0 ms
1,021,500 ms -> タイムライン 1,500 ms
```

## 重要な分離

この時計は**再生時刻の決定だけ**を担当する。

- CompactMotionChunk の配信経路
- 各インスタンスへの到着保証
- 受信データのバッファリング
- VRChat 内でのネットワーク同期

は別レイヤーである。20秒の遅延は到着ゆらぎを吸収しやすくするが、インスタンス間へデータを届ける機能そのものではない。

## VRChatでの利用方針

VRChatの同期時刻アダプターは後続のUdon層で実装する。VRChatは `Networking.GetServerTimeInMilliseconds` を同期・オフセット用の時刻として提供しているが、値は周回するため、MLEのコアへ渡す前に単調増加の時刻へ正規化する。

公式資料:

- https://creators.vrchat.com/worlds/udon/vrc-graphics/vrchat-shader-globals/
- https://creators.vrchat.com/worlds/udon/networking/network-components/

## 次の検証

1. Udon層で同一インスタンス内の同期時刻を取得する。
2. 20秒遅延でローカル再生を開始する。
3. 2インスタンスで、同じ開始基準時刻を与えた場合の開始ずれを測定する。
4. その後で各インスタンスへの外部配信・受信経路を検討する。
