# Unity Generic Palette

`Unity Generic Palette` は、`Color` や `TextStyle` のような共通設定を `EntryId` でひも付け、複数の UI や表示要素から再利用できるようにするライブラリです。

UI テーマの切り替えだけでなく、言語差し替え、イベント状態差し替え、Addressables を使った遅延ロードまで、同じ `EntryId` ベースの流れで扱えるように設計しています。

<p align="center">
  <img src="docs/img/unity-generic-palette-tool-image.gif" alt="Palette Editor で Palette と Profile を作成し、値を切り替える手順" width="860">
</p>

`PaletteAsset` で共通化したい設定項目を定義し、各 `Applier` に `EntryId` を指定してその値を参照します。結果として、同じ `EntryId` を参照している複数の UI や表示要素に対して、色や文字スタイルのような共通設定を一か所の定義でそろえられます。

## 特長

- `Applier` に `EntryId` を指定するだけで、色や文字スタイルのような設定を共通化できる
- 同じ `EntryId` を参照する複数の UI や表示要素を、一か所の定義でまとめて管理できる
- `Profile` を切り替えることで、共通化した設定をテーマや言語ごとにまとめて差し替えられる
- `ProfileAsset` を独立したアセットとして扱えるため、Addressables での分割管理や遅延ロードと相性がよい
- 組み込みの `Color` / `TMP TextStyle` / `Legacy TextStyle` / `Gradient` パレット型をすぐ使い始められる
- 独自の `PaletteAsset` / `Applier` / `Loader` を追加しやすく、プロジェクトに合わせて拡張しやすい

## 基本の流れ

1. `PaletteAsset` に `EntryId` を定義する
2. `PaletteProfileAsset` に `Profile` ごとの実値を入れる
3. `PaletteEngine` で現在の `Profile` を切り替える
4. 各 `Applier` が対応する `EntryId` の値を受け取り、対象へ反映する

## パッケージ

- Package name: `com.daitokuamy.unitygenericpalette`
- Unity: `6000.0` 以降

## 組み込みパレット型

| パレット型 | 値の型 | 組み込み Applier |
| --- | --- | --- |
| `ColorPaletteAsset` | `UnityEngine.Color` | `GraphicColorPaletteApplier` |
| `TextStylePaletteAsset` | `TextStylePaletteValue` | `TmpTextStylePaletteApplier` |
| `LegacyTextStylePaletteAsset` | `LegacyTextStylePaletteValue` | `LegacyTextStylePaletteApplier` |
| `GradientPaletteAsset` | `UnityEngine.Gradient` | なし |

`Gradient` はパレット化できますが、現時点では組み込み `Applier` は提供していません。

## インストール

### Package Manager からインストール

Unity の `Window > Package Manager` を開き、`Add package from git URL...` から次を指定します。

```text
https://github.com/DaitokuAmy/unity-generic-palette.git?path=/Packages/com.daitokuamy.unitygenericpalette
```

タグを固定したい場合は末尾にバージョンを付けます。

```text
https://github.com/DaitokuAmy/unity-generic-palette.git?path=/Packages/com.daitokuamy.unitygenericpalette#0.9.1
```

### manifest.json からインストール

```json
{
  "dependencies": {
    "com.daitokuamy.unitygenericpalette": "https://github.com/DaitokuAmy/unity-generic-palette.git?path=/Packages/com.daitokuamy.unitygenericpalette"
  }
}
```

## クイックスタート

### 1. `PaletteEditorWindow` を開いて `PaletteAssetStorage` を作成する

まず `PaletteEditorWindow` を開きます。ここが `PaletteAsset`、`Entry`、`PaletteProfileAsset` をまとめて編集する起点です。

<p align="center">
  <img src="docs/img/unity-generic-palette-open-window.png" alt="PaletteEditorWindow を開く" width="420">
</p>

初回は `PaletteAssetStorage` が未設定なので、ウィンドウ上部に `Create Storage` ボタンが表示されます。まずはここから作成するのが一番分かりやすい導線です。

<p align="center">
  <img src="docs/img/unity-generic-palette-create-storage.png" alt="Palette Editor の Create Storage ボタンから PaletteAssetStorage を作成する" width="720">
</p>

作成されるルートアセット:

- `PaletteAssetStorage`

このアセットは利用する `PaletteAsset` 一覧を保持します。必要ならあとから Project Settings の `Project/Unity Generic Palette` でも同じアセットを確認、差し替えできます。

### 2. `PaletteEditorWindow` で Palette と Profile を作成する

`PaletteEditorWindow` から次を行います。

- `PaletteAsset` の追加
- `Entry` の追加
- `PaletteProfileAsset` の追加
- `Profile Value` の編集
- `Default` の設定

次に `PaletteAsset` を追加します。パレット種別ごとに「どの値のまとまりを管理するか」をここで分けます。

<p align="center">
  <img src="docs/img/unity-generic-palette-add-palette.png" alt="PaletteAsset を追加する" width="420">
</p>

`PaletteAsset` を作ったら `Entry` を追加します。`EntryId` は実際に `Applier` 側から参照される識別子なので、後から見ても役割が分かる名前にしておくと運用しやすくなります。

<p align="center">
  <img src="docs/img/unity-generic-palette-add-entry.png" alt="Entry を追加する" width="420">
</p>

`Entry` を選ぶと Inspector で `EntryId`、表示名、説明を編集できます。README やチーム内運用で意味が伝わりやすいように、ここで最低限の説明を入れておくと便利です。

<p align="center">
  <img src="docs/img/unity-generic-palette-input-entry-inspector.png" alt="Entry の Inspector で EntryId や説明を編集する" width="420">
</p>

続いて `PaletteProfileAsset` を追加します。たとえば `Default`、`Light`、`Green` のように、切り替え単位ごとに Profile を分けます。

<p align="center">
  <img src="docs/img/unity-generic-palette-edit-profile-add-profile.png" alt="Profile を追加する" width="420">
</p>

Profile を作成したら `Profile Value` を編集し、必要なら `Default` を設定します。値を書き換えることで、同じ `EntryId` に対して Profile ごとの差し替え内容を定義できます。

<p align="center">
  <img src="docs/img/unity-generic-palette-edit-profile.png" alt="Profile Value を編集して Default を設定する" width="420">
</p>

既存 Profile をベースに差分だけ作りたい場合は `Copy From...` が便利です。似たテーマや言語バリエーションを増やすときに、編集開始地点をそろえられます。

<p align="center">
  <img src="docs/img/unity-generic-palette-copy-from-value.png" alt="既存 Profile の値をコピーして別 Profile を編集する" width="420">
</p>

重要なエディター仕様:

- Profile リストを選択しただけではプレビューは切り替わりません
- Profile ポップアップを選択しただけでもプレビューは切り替わりません
- `Default` を設定したときだけ、プレビュー用の現在の Profile が更新されます

### 3. シーンに `PaletteEngine` を配置する

シーンに `PaletteEngine` を 1 つ配置し、次を設定します。

- Project Settings に `PaletteAssetStorage` が設定済みなら、`Palette Asset Storage` は追加時に自動設定されます
- `Palette Asset Storage`
- 必要なら `Dont Destroy On Load`
- 必要なら `Included ProfileAssets`

`PaletteEngine` の Inspector 表示例です。

<p align="center">
  <img src="docs/img/unity-generic-palette-engine-inspector.png" alt="PaletteEngine の Inspector 設定例" width="472">
</p>

`Included ProfileAssets` は、あらかじめ使う `ProfileAsset` を `PaletteEngine` に直接持たせておくための設定です。動的な Load / Unload が不要な場合は、生成した `ProfileAsset` をここへまとめて登録しておくのが一番シンプルです。

この運用では、初期化後の `ChangeProfileAsync(...)` でも登録済み `ProfileAsset` がそのまま使われるため、別途 `Loader` を用意する必要はありません。

`Included ProfileAssets` に入れた Profile は `Loader` より優先されます。つまり、一部の Profile だけは常駐させたい、残りだけを動的ロードしたい、という混在運用もできます。

### 4. ランタイムで初期化する

最小構成では、`Start` などから `PaletteEngine.InitializeAsync()` を呼びます。動的ロードを使う構成では、`Loader` を引数に渡して初期化します。

動的ロードを使う基本形:

```csharp
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityGenericPalette;

namespace App {
    public sealed class PaletteBootstrap : MonoBehaviour {
        private void Start() {
            InitializeAsync().Forget();
        }

        private async UniTask InitializeAsync() {
            await PaletteEngine.InitializeAsync(new GuidBaseAddressablesLoader());
        }
    }
}
```

`DefaultProfileId` が設定された Palette は、この初期化時に反映されます。

`Loader` を使う設計なのに、引数なしの `InitializeAsync()` を先に呼ぶと、後続の Profile 切り替えで必要なロード処理を行えません。なお、`Included ProfileAssets` だけで完結する構成なら、引数なしの `InitializeAsync()` でも動作します。

### 5. Applier を追加する

対象コンポーネントに組み込み `Applier` を追加し、`EntryId` を設定します。

- `GraphicColorPaletteApplier`
- `TmpTextStylePaletteApplier`
- `LegacyTextStylePaletteApplier`

`PaletteApplierBase` は現在の `Profile` を購読し、対応する `EntryId` の値を受け取ると `ApplyValue` を呼びます。

<table>
  <tr>
    <td align="center">
      <img src="docs/img/unity-generic-palette-graphic-color-applier.png" alt="Graphic Color Palette Applier の設定例" width="360"><br>
      <sub>`Graphic.color` に色を反映する `GraphicColorPaletteApplier`</sub>
    </td>
    <td align="center">
      <img src="docs/img/unity-generic-palette-tmp-text-style-applier.png" alt="TMP Text Style Palette Applier の設定例" width="360"><br>
      <sub>`TMP_Text` に書式を反映する `TmpTextStylePaletteApplier`</sub>
    </td>
  </tr>
</table>

`LegacyTextStylePaletteApplier` も同じ考え方で使えます。対象コンポーネントに `Applier` を追加し、監視したい `EntryId` を指定してください。

## ランタイム API

主な API は次のとおりです。

- `PaletteEngine.InitializeAsync()`
- `PaletteEngine.InitializeAsync(IPaletteProfileLoader loader)`
- `PaletteEngine.SetLoader(IPaletteProfileLoader loader)`
- `PaletteEngine.ChangeProfileAsync<TProfileAsset>(string profileId)`
- `PaletteEngine.TryGetCurrentProfileId<TProfileAsset>(out string profileId)`
- `PaletteEngine.TryGetCurrentValue<TPaletteAsset, TProfileAsset, TValue>(string entryId, out TValue value)`

例:

```csharp
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityGenericPalette;

public sealed class LocaleSwitcher : MonoBehaviour {
    public async UniTask SwitchToJapaneseAsync() {
        await PaletteEngine.ChangeProfileAsync<TextStylePaletteProfileAsset>("Japanese");
    }
}
```

現在の `ProfileId` を確認したい場合:

```csharp
using UnityEngine;
using UnityGenericPalette;

public sealed class CurrentLocaleReporter : MonoBehaviour {
    private void Start() {
        if (PaletteEngine.TryGetCurrentProfileId<TextStylePaletteProfileAsset>(out var currentProfileId)) {
            Debug.Log(currentProfileId);
        }
    }
}
```

現在の `Profile` から `EntryId` に対応する値を取得したい場合:

```csharp
using UnityEngine;
using UnityGenericPalette;

public sealed class CurrentColorReporter : MonoBehaviour {
    private void Start() {
        if (PaletteEngine.TryGetCurrentValue<ColorPaletteAsset, ColorPaletteProfileAsset, Color>("Main01", out var color)) {
            Debug.Log(color);
        }
    }
}
```

## Addressables 連携

Addressables を使う場合は、`GuidBaseAddressablesLoader` を利用できます。

前提:

- `com.unity.addressables` が入っていること
- Addressables Catalog から GUID で引けること

<p align="center">
  <img src="docs/img/unity-generic-palette-addressables_set.png" alt="PaletteProfileAsset を Addressables に登録した例" width="820">
</p>

`PaletteProfileAsset` を Addressable にしたうえで、`PaletteAssetBase` に自動同期される `ProfileId -> GUID` 対応表を使って読み込みます。動的ロードを前提にする場合は、`Loader` を渡した `InitializeAsync(...)` のあとで `ChangeProfileAsync(...)` を呼んでください。

サンプル:

```csharp
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityGenericPalette;

namespace App {
    public sealed class PaletteBootstrap : MonoBehaviour {
        private void Start() {
            InitializeAsync().Forget();
        }

        private async UniTask InitializeAsync() {
            await PaletteEngine.InitializeAsync(new GuidBaseAddressablesLoader());
        }
    }
}
```

`GuidBaseAddressablesLoader` は `PaletteAssetBase` にシリアライズされた `ProfileId -> GUID` 対応表を使って `Addressables.LoadAssetAsync<TProfileAsset>(guid)` を呼びます。

## Loader と GUID の自動同期

エディターは `PaletteProfileAsset` の作成・リネーム・削除・Project 変更時に `ProfileId -> GUID` 対応表を自動同期します。

同期対象:

- 欠損した参照
- 重複 `ProfileId`
- 古い GUID
- 空 `GUID`
- 孤立した `DefaultProfileId`

この対応表は、ランタイムが `AssetDatabase` なしで Loader に GUID を渡すために使われます。

## 独自パレットへの拡張

独自パレットを追加するときは、次の 3 つをそろえると流れが分かりやすくなります。

1. 値型を決める
2. `PaletteAsset` / `PaletteProfileAsset` を作る
3. 値を反映する `Applier` を作る

### 1. 値型を決める

まず「Profile ごとに何を切り替えたいか」を値型として決めます。`Color` や `float` のような単純な型でもよいですし、複数の値をまとめたい場合は `[System.Serializable]` な独自 struct でも構いません。

たとえば `Image.sprite` を差し替えたいなら、値型は `Sprite` です。

### 2. `PaletteAsset` と `PaletteProfileAsset` を作成する

`PaletteAsset` は `EntryId` の一覧を持つ定義アセット、`PaletteProfileAsset` は各 `EntryId` に対応する実値を持つアセットです。`PaletteAsset` 側には、対応する Profile 型を示す `[PaletteProfileAsset(...)]` 属性を付けます。

ファイルは分けて作ると管理しやすくなります。たとえば `Sprite` を切り替える独自パレットなら、次の 2 ファイルから始められます。

`SpritePaletteAsset.cs`

```csharp
using UnityGenericPalette;

namespace App.Palette {
    [PaletteProfileAsset(typeof(SpritePaletteProfileAsset))]
    public sealed class SpritePaletteAsset : PaletteAssetBase {
    }
}
```

`SpritePaletteProfileAsset.cs`

```csharp
using UnityEngine;
using UnityGenericPalette;

namespace App.Palette {
    public sealed class SpritePaletteProfileAsset : PaletteProfileAssetBase<SpritePaletteAsset, Sprite> {
    }
}
```

これだけで、`PaletteEditorWindow` から `SpritePaletteAsset` を追加し、`Entry` や `Profile` を編集できるようになります。

### 3. `Applier` を作成する

ランタイムで値を実際のコンポーネントへ反映するには、`PaletteApplierBase<TPaletteAsset, TPaletteProfileAsset, TValue>` を継承した `Applier` を作ります。やることは基本的に `ApplyValue` の実装だけです。

`ImageSpritePaletteApplier.cs`

```csharp
using UnityEngine;
using UnityEngine.UI;
using UnityGenericPalette;

namespace App.Palette {
    [AddComponentMenu("App/Palette/Image Sprite Palette Applier")]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Image))]
    public sealed class ImageSpritePaletteApplier : PaletteApplierBase<SpritePaletteAsset, SpritePaletteProfileAsset, Sprite> {
        [SerializeField, Tooltip("Sprite を反映する Image コンポーネント")]
        private Image _targetImage;

        protected override void ApplyValue(Sprite value) {
            if (_targetImage == null) {
                return;
            }

            _targetImage.sprite = value;
        }

        protected override void OnValidateInternal() {
            AssignTargetImageIfNeeded();
        }

        private void Reset() {
            AssignTargetImageIfNeeded();
        }

        private void AssignTargetImageIfNeeded() {
            if (_targetImage != null) {
                return;
            }

            _targetImage = GetComponent<Image>();
        }
    }
}
```

`PaletteApplierBase` は現在の Profile 変更を購読し、設定された `EntryId` に対して `TryGetValueById` で値を取り出してくれます。独自 `Applier` 側では、受け取った値をどのコンポーネントへどう反映するかだけ考えれば十分です。

### 4. エディターで使う

実装ができたら、使い方は組み込みパレットとほぼ同じです。

1. `PaletteEditorWindow` で新しい `PaletteAsset` を追加する
2. `EntryId` を定義する
3. その `PaletteAsset` に対応する `PaletteProfileAsset` を作る
4. Profile ごとに値を設定する
5. 対象 GameObject に独自 `Applier` を追加して `EntryId` を指定する

### 5. 追加のエディター実装が必要になる場合

単純な `Color`、`float`、`Sprite`、`Gradient` のように Unity がそのまま表示できる型なら、上の 3 ステップだけで始められることが多いです。

次のような場合は追加実装を検討してください。

- 値型が複雑で Inspector 表示を整えたい場合: `PropertyDrawer`
- ランタイムで独自の取得元から Profile を読みたい場合: 独自 `Loader`
- 1 つの値を複数コンポーネントへまとめて適用したい場合: 専用 `Applier`

### 6. 独自 `Loader` を作成する

`ProfileAsset` を Addressables 以外の取得元から読みたい場合は、`IPaletteProfileLoader` を実装します。たとえば `Resources/PaletteProfiles/{profileId}` という配置ルールでロードするなら、次のような最小実装にできます。

`ResourcesPaletteProfileLoader.cs`

```csharp
using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityGenericPalette;

namespace App.Palette {
    public sealed class ResourcesPaletteProfileLoader : IPaletteProfileLoader {
        public UniTask<TProfileAsset> LoadAsync<TProfileAsset>(
            string profileId,
            string profileGuid,
            string assetName,
            CancellationToken cancellationToken)
            where TProfileAsset : PaletteProfileAssetBase {
            if (string.IsNullOrEmpty(profileId)) {
                throw new ArgumentException("Profile ID must not be null or empty.", nameof(profileId));
            }

            cancellationToken.ThrowIfCancellationRequested();

            var resourcePath = $"PaletteProfiles/{assetName}";
            var profileAsset = Resources.Load<TProfileAsset>(resourcePath);
            if (profileAsset == null) {
                throw new InvalidOperationException(
                    $"Resources could not load {typeof(TProfileAsset).Name} from '{resourcePath}'.");
            }

            return UniTask.FromResult(profileAsset);
        }

        public void Unload(string profileId, string profileGuid, string assetName, PaletteProfileAssetBase profileAsset) {
            if (profileAsset == null) {
                return;
            }

            Resources.UnloadAsset(profileAsset);
        }
    }
}
```

この例では `profileGuid` は使っていません。`assetName` はライブラリ側で生成されるので、`Loader` 実装側は内部の命名規則を意識せず、そのままロード先の解決に使えます。

使う側では、`Loader` を引数に渡して初期化します。動的ロード前提の構成で、引数なしの `InitializeAsync()` を先に呼ぶのは避けてください。既に別の場所で `SetLoader(...)` を設定済みなら、そのまま引数なしの `InitializeAsync()` を呼ぶこともできます。

`PaletteBootstrap.cs`

```csharp
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityGenericPalette;

namespace App {
    public sealed class PaletteBootstrap : MonoBehaviour {
        private void Start() {
            InitializeAsync().Forget();
        }

        private async UniTask InitializeAsync() {
            await PaletteEngine.InitializeAsync(new ResourcesPaletteProfileLoader());
        }
    }
}
```

`PaletteEngine.ChangeProfileAsync<TProfileAsset>(profileId)` が呼ばれると、未ロードの Profile はこの `Loader` 経由で取得され、差し替え前に `Loader` 管理下の旧 Profile があれば `Unload` も呼ばれます。

## サンプル

サンプルアセットは次にあります。

- シーン: `Assets/Sample/Scenes/SampleScene.unity`
- スクリプト: `Assets/Sample/Scripts/Sample.cs`
- パレットアセット: `Assets/Sample/UnityGenericPalette`

サンプルでは `PaletteEngine.InitializeAsync(new GuidBaseAddressablesLoader())` で初期化し、Profile を切り替えたときに複数の UI 要素へ変更が連動する様子を確認できます。

<p align="center">
  <img src="docs/img/unity-generic-palette-sample-scene-image.gif" alt="サンプルシーンで Profile を切り替えたときに複数の UI 要素が同時に変わる様子" width="360">
</p>

<p align="center">
  <img src="docs/img/unity-generic-palette-sample-scene.png" alt="サンプルシーンと Palette Editor を並べたサンプル構成の全体像" width="860">
</p>

この画面を見ると、README のクイックスタートとサンプル同梱アセットの対応を一度に追えます。`PaletteEditor` で `Profile` を切り替えながら、Game View 側で色や文字スタイルがどう変わるかを確認できます。

## リポジトリ構成

```text
Packages/com.daitokuamy.unitygenericpalette/
  Editor/
  Runtime/
Assets/Sample/
docs/specs/
```

- `Packages/com.daitokuamy.unitygenericpalette`
  - 配布対象の UPM パッケージ本体
- `Assets/Sample`
  - 動作確認用のサンプルアセット
- `docs/specs`
  - 実装寄りの仕様整理ドキュメント

## 制限事項

- `Gradient` 用の組み込み `Applier` はデフォルトではありません
- Addressables Group の自動構成は行いません
- `Profile` の表示名や説明を別定義で持つ仕組みはまだありません

## ライセンス

MIT License
