# Switchyard / 港の操車場

A Unity 6.7 rail puzzle about routing cargo through a working harbor. The first playable scene and content tools are planned. This snapshot contains the tested C# rules.

![Harbor board / 港の配線図](Docs/harbor.svg)

Gold rails show the default route. The green ring marks the cargo destination. [Board.cs](Assets/Switchyard/Core/Board.cs) maps each track to a unique grid cell. Regenerate this diagram with `./Tests/preview.sh > Docs/harbor.svg`.

Set the switches before departure. The dispatch returns every stop in order, including the repeated stop if the train loops. In the sample yard, the default track ends at the shed. Divert at the fork to reach the pier.

Run `./Tests/run.sh` with Mono and mcs installed. See [the sample yard and assertions](Tests/Check.cs).

## 日本語

Unity 6.7 向けの貨物列車パズルです。現在は C# のルールとテストを実装しています。プレイ画面とステージ編集ツールは今後追加する予定です。

図の金色の線は初期経路、緑の輪は目的地です。各線路の位置は [Board.cs](Assets/Switchyard/Core/Board.cs) で管理しています。配線図は `./Tests/preview.sh > Docs/harbor.svg` で再生成できます。

発車前に分岐器を切り替えて、貨物を指定の駅まで届けます。サンプルでは、そのまま進むと車庫に到着します。分岐器を切り替えると、目的地の埠頭に到着します。列車が同じ駅に戻った場合はループを検出し、経路の記録を終了します。

Mono と mcs をインストールした環境で `./Tests/run.sh` を実行してください。
