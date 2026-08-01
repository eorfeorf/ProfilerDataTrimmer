# Profiler Data Trimmer

[English](README.md)

Profiler Data Trimmerは、Unity Profilerで対話的に選択したフレーム範囲だけを
現在のキャプチャーに残す、Editor専用のUnity Package Manager（UPM）パッケージです。

## デモ

![Trimによる範囲選択とApplyを示すProfiler Data Trimmerの操作デモ](Documentation~/media/profiler-data-trimmer-demo.gif)

**Trim**を選択し、開始・終了境界をドラッグして**Apply**を選択するまでの操作を
確認できます。

> [!IMPORTANT]
> v1.0.0はUnity 6000.3.20f1で検証済みです。本パッケージはReflectionを介して、
> 文書化されていないUnity EditorおよびProfilerの非公開APIへアクセスします。
> UnityはこれらのAPIを保証しておらず、パッチリリースを含むEditorの更新によって、
> パッケージが動作しなくなったり挙動が変わったりする可能性があります。
> 本パッケージは独立したサードパーティープロジェクトであり、Unity Technologiesとの
> 提携、同社による推奨、または同社によるサポートを受けていません。使用前に自身へ
> 適用されるUnityの規約を確認し、重要なデータを扱う場合は元の`.data`キャプチャーを
> 必ず保存してください。

## 機能

- Unity Profilerのツールバーへ編集用の切り替えボタンを追加します。
- Profilerチャート上にドラッグ可能な開始・終了境界を表示します。
- 連続した1つのフレーム範囲だけを残し、Profilerへ再読み込みします。
- すべての処理はEditor内で実行され、Playerビルドには何も追加しません。

## 動作要件

- Unity 6000.3.20f1、またはそれ以降の6000.3系パッチリリース
- Unity Editorで記録または読み込んだProfilerキャプチャー

## インストール

`main`ブランチの最新スクリプトを取得するには、Unity Package Managerで
**Add package from git URL**を選択し、次のURLを入力します。

```text
https://github.com/eorfeorf/ProfilerDataTrimmer.git?path=Packages/com.eorfeorf.profiler-data-trimmer#main
```

`path`には、リポジトリルートからの相対パスで、パッケージの`package.json`
マニフェストを含むフォルダーを指定します。

対応する`Packages/manifest.json`の記述は次のとおりです。

```json
"com.eorfeorf.profiler-data-trimmer": "https://github.com/eorfeorf/ProfilerDataTrimmer.git?path=Packages/com.eorfeorf.profiler-data-trimmer#main"
```

公開済みの`v1.0.0`は以前のパッケージIDを使用しています。Unity 6000.3.20f1向けの
この旧リリースを再現性のために固定する場合は、次のURLを使用します。

```text
https://github.com/eorfeorf/ProfilerDataTrimmer.git?path=Packages/com.github.eorfeorf.profiler-data-trimmer#v1.0.0
```

`main` URLはブランチ指定のため、コミットされた最新スクリプトを取得します。
再現性を優先する場合は、旧IDのタグ付きURLを使用してください。
既存プロジェクトが古いコミットをロックしている場合は、Package Managerで同じ`main`
URLを再入力すると、Git依存関係を更新できます。

Unityは`com.github.eorfeorf.profiler-data-trimmer`と
`com.eorfeorf.profiler-data-trimmer`を別のパッケージとして扱います。`v1.0.0`から
移行する場合は、先に旧依存関係を削除してから新しい`main` URLを追加してください。
これにより、両方のパッケージIDと重複するEditorアセンブリが同時に読み込まれるのを
防止できます。

## 使用方法

1. **Window > Analysis > Profiler**を開き、キャプチャーを記録または読み込みます。
2. Profilerツールバーの**Trim**を選択します。
3. チャート上の2つの範囲境界をドラッグします。
4. **Apply**を選択し、選択したフレームだけを残します。

編集中は**Trim**の横に**Apply**が表示されます。適用前に**Trim**をオフにすると、
選択を破棄して編集前の録画状態を復元します。実装の詳細、データの取り扱い、
安全設計については、
[技術解説](Packages/com.eorfeorf.profiler-data-trimmer/Documentation~/technical-explanation-ja.html)
を参照してください。

## 互換性

| パッケージ | Unity Editor | 状態 |
| --- | --- | --- |
| 1.0.0 | 6000.3.20f1 | 検証済み |
| 1.0.0 | それ以降の6000.3系パッチ | 未検証 |
| 0.1.0 | 6000.0.31f1 | 旧版（検証済み） |
| すべて | その他のバージョン | 非対応 |

非公開のProfiler APIを使用しているため、サポート対象は明示的に検証したUnity
バージョンに限定されます。

## 開発

このリポジトリはUnity開発プロジェクトです。配布対象のパッケージは
`Packages/com.eorfeorf.profiler-data-trimmer`にあり、上記のGit URLから
このサブディレクトリを指定してインストールできます。

不具合や機能要望は[GitHub Issues](https://github.com/eorfeorf/ProfilerDataTrimmer/issues)で
受け付けています。

## 免責事項

本パッケージは、互換性、信頼性、データの完全性、正確性、特定目的への適合性を
保証しません。使用は自己責任で行い、トリミングしたすべてのキャプチャーを利用前に
確認してください。

適用法令で認められる最大限の範囲において、作者およびコントリビューターは、
Profilerデータまたはプロジェクトデータの消失・破損、不正確なプロファイリング結果、
作業の中断、互換性の問題、ならびに本パッケージの使用から生じる直接的、間接的、
付随的、特別、または結果的な損害について責任を負いません。バックアップの作成、
ならびに自身の利用が適用されるUnityライセンス条項、その他の法的要件または契約上の
要件に準拠しているかの判断は、利用者のみの責任です。本リポジトリの内容は法的助言を
構成するものではなく、非公開APIとの統合についてUnityが許可したことを表明するもの
でもありません。

## ライセンス

Profiler Data Trimmerは[MIT License](LICENSE)のもとで提供されます。
