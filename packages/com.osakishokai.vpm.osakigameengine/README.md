# Osaki Game Engine

OGE で作ったゲームの筐体を VRChat のワールドで動かすためのプログラム。単体では何も置けない。作品の商品と一緒に使う。

## 入っている物

- U# スクリプト(筐体・観戦タブレット・記念撮影の録画)
- エディタ拡張
- シェーダー

## 入っていない物

筐体のモデル・prefab・マテリアル・画像・音・フォント・モーション。これらは各作品の商品(unitypackage)に入っている。

## 自動でする通信

`VRCSDK3A.dll` がプロジェクトに無い時、VRChat 公式の配布元(packages.vrchat.com)から World SDK と同じ版の Avatars SDK を取り、`VRCSDK3A.dll` とその付属のエディタ拡張 1 つを `Assets/AvatarRecSDK` に置く。VCC の控えに在ればそれを使い、通信しない。体を隠す Animator がこの DLL を使う。

## ライセンス

MIT(`LICENSE`)。作品の商品に入っているモデル・画像・音などは、このライセンスの対象ではない。
