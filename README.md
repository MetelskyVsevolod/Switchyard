# Switchyard / 港の操車場

A Unity 6.7 rail puzzle about routing cargo through a working harbor. The first playable scene and content tools are planned. This snapshot contains the tested C# rules.

Set the switches before departure. The dispatch returns every stop in order, including the repeated stop if the train loops. In the sample yard, the default track ends at the shed. Divert at the fork to reach the pier.

Run `./Tests/run.sh` with Mono and mcs installed. See [the sample yard and assertions](Tests/Check.cs).

## 日本語

Unity 6.7 向けの貨物列車パズルです。現在は C# のルールとテストを実装しています。プレイ画面とステージ編集ツールは今後追加する予定です。

発車前に分岐器を切り替えて、貨物を指定の駅まで届けます。サンプルでは、そのまま進むと車庫に到着します。分岐器を切り替えると、目的地の埠頭に到着します。列車が同じ駅に戻った場合はループを検出し、経路の記録を終了します。

Mono と mcs をインストールした環境で `./Tests/run.sh` を実行してください。
