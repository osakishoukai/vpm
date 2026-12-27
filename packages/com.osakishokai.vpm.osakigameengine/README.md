# Osaki Game Engine

OGE で作ったゲームの筐体を VRChat のワールドで動かすためのプログラム。**これだけを入れても、何も起きない。** OGE のゲーム(作品の商品)を入れると、付いている導入の道具が自動で入れる。自分で選んで入れる物ではない。

**1.x の間は壊さない。** OGE で作って売った作品は、新しい 1.x の OGE を入れても動き続ける。約束する物の一覧は、この包みの中の `YAKUSOKU.md`。自分のプログラムから直に呼ぶ口までは約束しない(次の版で変わることがある)。

## 入っている物

- U# スクリプト(筐体・観戦タブレット・記念撮影の録画)
- エディタ拡張
- シェーダー

## 入っていない物

筐体のモデル・prefab・マテリアル・画像・音・フォント・モーション。これらは各作品の商品(unitypackage)に入っている。

## 自動でする通信

`VRCSDK3A.dll` がプロジェクトに無い時、VRChat 公式の配布元(packages.vrchat.com)から World SDK と同じ版の Avatars SDK を取り、`VRCSDK3A.dll` とその付属のエディタ拡張 1 つを `Assets/AvatarRecSDK` に置く。VCC の控えに在ればそれを使い、通信しない。体を隠す Animator がこの DLL を使う。

## 「Could not retrieve C# class」と出て Play できない時

「Could not retrieve C# class」という赤い字が出て Play できない時は、次の手順で直ります。

1. Unity を閉じ、プロジェクトの Library フォルダの中の「Bee」と「ScriptAssemblies」の 2 つのフォルダを消します(Unity が作り直すので、消して大丈夫です)。
2. Unity を開き、赤い字に名前が出ている .cs ファイルを Project で右クリックして「Reimport」を選びます。

## ライセンス

MIT(`LICENSE`)。作品の商品に入っているモデル・画像・音などは、このライセンスの対象ではない。
