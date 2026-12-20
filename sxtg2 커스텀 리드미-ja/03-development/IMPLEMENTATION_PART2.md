# 実装詳細 (Part 2)

> [メインドキュメントへ戻る](IMPLEMENTATION.md)

## BGA/BGM 差し替え実装

### プレイ開始オーケストレーション

**場所:** `CustomPlayStartupFlow.cs`

`ManagerPlayHook.PlayStart.cs` の `OnPlaySceneStart(...)` は、カスタムプレイ開始フローを直接長く処理するのではなく `CustomPlayStartupFlow.Run(managerPlayInstance, sourceMethodName)` に委譲します。

**過程:**
1. `CustomPlayContext.TryResolveCurrentCustomTrack(...)` で現在選択されているカスタムトラックとアルバムフォルダを確定します。
2. 通常トラックなら選択状態と待機中の `SXGTData` を整理して終了します。
3. カスタムトラックなら `CustomTrackHelper.SetSelectedTrack(...)` で現在のトラック状態を更新します。
4. `TextHook.LoadAndInjectBmsForTrack(trackId, displayName)` でプレイ直前に BMS を再ロードします。
5. BGA/BGM 差し替えフラグをリセットし、`ManagerPlay.bgm` フィールドがあれば `BGMPlayerHook` に渡します。
6. `BGAPlayerHook.ReplacePlaySceneBGA(albumFolder)` / `BGMPlayerHook.ReplacePlaySceneBGM(albumFolder)` を呼び出します。
7. `SXGTDataHook.ProcessPendingNoteRemovalAndInjection()` を実行します。この過程で `CustomChartInjector` がカスタムノーツ数を基準に `totalNotes` と `totalNoteWithTicks` を更新します。

### BGA 差し替え

**場所:** `BGAPlayerHook.cs`

**過程:**
1. 初期化時に `InitialMediaFileScanner.FindFirstBga(...)` で hwa ルートの最初の BGA をスキャンします。
2. プレイ開始フロー (`CustomPlayStartupFlow`) で `ResetReplacementFlag()` 呼び出しにより状態をリセットします。
3. `BgaFileResolver.FindForAlbum(customAlbumFolder, allowRootFallback: false)` で現在のカスタムアルバムフォルダの `*.mp4` を選択します。
4. `BgaVideoPlayerFinder.Find()` で差し替え対象の `VideoPlayer` を探し、以下の値を設定します。
   - `videoPlayer.url = "file://..."`  
   - `videoPlayer.source = VideoSource.Url`  
   - `videoPlayer.clip = null` (URL ストリーミング使用)
5. 差し替え成功時に内部フラグを立てて重複差し替えを防ぎます。

**同期(重要):**
- 差し替え以降は `Main.OnUpdate()` で `BGABGMSyncHook.CheckAndSync()` が**短い内部間隔(基準値)**で BGA/BGM 再生時間を比較します。
- **誤差補正ロジック (Soft/Hard Sync)**:
  - **小〜中誤差区間**: `playbackSpeed` を調整して滑らかに合わせる **Soft Sync** を使用（画面の飛びを防止）。
  - **大誤差区間**: `time` を強制的に合わせる **Hard Sync** を使用（即時同期）。

### BGM 差し替え

**場所:** `BGMPlayerHook.cs`

**過程:**
1. 初期化時に `InitialMediaFileScanner.FindFirstBgm(...)` で hwa ルートの最初の BGM をスキャンします。
2. プレイ開始フロー (`CustomPlayStartupFlow`) で `ResetReplacementFlag()` により状態をリセットします。
3. `BgmFileResolver.FindForAlbum(customAlbumFolder, allowRootFallback: false)` で現在のカスタムアルバムフォルダのオーディオファイルを選択します。
   - 優先順位: `*.ogg` → `*.mp3` → `*.wav`
4. `BgmAudioSourceFinder.Find(_managerPlayBGM)` で対象の `AudioSource` を選択します。
   - 可能であれば `ManagerPlay` の `bgm` フィールドを優先使用
   - なければシーン内の `AudioSource` を探索（再生中/クリップ保有優先）
5. `BGMPlayerHook.Playback.cs` のコルーチンで非同期ロードおよび差し替えを実行します。
   - `UnityWebRequest` + `DownloadHandlerAudioClip(streamAudio=true)` でストリーミングロード
   - 成功すれば `audioSource.clip` を差し替え、`loop=true`、`Play()`
6. ロード中は `_isLoading` フラグで重複差し替えを防ぎます。

## テキストフック実装

### テキスト設定検知

**場所:** `TextHook.cs`

**過程:**
1. 初期化時に `UnityEngine.UI.Text` と `TMPro.TextMeshProUGUI` の `text` プロパティ setter をフック
2. テキスト設定時に現在のシーンを確認
3. プレイローディングシーンでのみ処理（シーン名に "Play" または "Loading" を含む）
4. 「커스텀 차트」テキスト検知
5. `FindCurrentTrackId()` で現在選択されている Track ID を取得
   - `ManagerMusicSelect` インスタンスを探索
   - `currentSelectedTrack` プロパティ/フィールドから TrackData を取得
   - TrackData の `ID` フィールド/プロパティを取得
6. `LoadAndInjectBmsForTrack()` 呼び出し
   - DisplayName ベースでアルバムフォルダを探索
   - BMS ファイル探索（アルバムフォルダ優先、Track ID ベース）
   - `BmsParser.ParseBmsFile()` 呼び出し
   - `CustomChartInjector.SetParsedBmsNotes()` 設定

**コード例:**
```csharp
public static bool TextSetterPrefix(ref object __instance, ref string __0)
{
    string currentScene = SceneManager.GetActiveScene().name;
    bool isPlayLoadingScene = currentScene.Contains("Play") || 
                             currentScene.Contains("Loading");
    
    if (isPlayLoadingScene && __0.Contains("커스텀 차트"))
    {
        string trackId = FindCurrentTrackId();
        LoadAndInjectBmsForTrack(trackId);
    }
    
    return true;
}
```

## シーン検知実装

### シーン変更検知

**場所:** `sxtg2-mod/Features/SceneDetector/`

**過程:**
1. 初期化時に `SceneManager.sceneLoaded` イベントを購読
2. シーンロード時に `OnSceneLoaded()` 呼び出し
3. MusicSelect シーン検知時に `MusicSelectAnalyzer.AnalyzeMusicSelectScene()` 呼び出し（短い遅延）
4. 定期的にシーンチェック（短い間隔、イベントが動作しない場合に備える）

**コード例:**
```csharp
private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
{
    _currentSceneName = scene.name;
    
    if (scene.name.Contains("MusicSelect"))
    {
        _musicSelectAnalysisDelay = SceneDetectionDefaults.AnalysisDelaySeconds; // 基準遅延後に分析
    }
}
```

## Steam 更新ブロック実装

### Steam マニフェストロック

**場所:** `SteamManifestLock.cs`

**目的:**
- Steam がゲームを自動アップデートすることを防止
- ゲームバージョンが変更されると MOD 互換性問題が発生し得るためアップデートを遮断

**過程:**
1. ゲームインストールパスから `steamapps` フォルダを探索
   - `Application.dataPath` の親フォルダが `common` フォルダか確認
   - `common` フォルダの親フォルダが `steamapps` フォルダ
2. Steam マニフェストファイルパスを構成
   - ファイル名: `appmanifest_1802720.acf` (App ID: 1802720)
   - パス: `{steamapps フォルダ}\appmanifest_1802720.acf`
3. ファイル属性を読み取り専用に設定
   - ファイルが存在する場合のみ処理
   - すでに読み取り専用ならログのみ出力
   - 読み取り専用でなければ `FileAttributes.ReadOnly` を追加

**コード例:**
```csharp
public static void Lock()
{
    // ゲームインストールパスを取得
    string gamePath = Path.GetDirectoryName(Application.dataPath);
    
    // steamapps フォルダを探索
    DirectoryInfo commonDir = Directory.GetParent(gamePath);
    if (commonDir == null || commonDir.Name != "common") return;
    
    DirectoryInfo steamappsDir = commonDir.Parent;
    if (steamappsDir == null) return;
    
    string manifestPath = Path.Combine(steamappsDir.FullName, ManifestFileName);
    
    if (File.Exists(manifestPath))
    {
        FileAttributes attributes = File.GetAttributes(manifestPath);
        if ((attributes & FileAttributes.ReadOnly) != FileAttributes.ReadOnly)
        {
            File.SetAttributes(manifestPath, attributes | FileAttributes.ReadOnly);
            MelonLogger.Msg($"[SteamManifestLock] マニフェストファイルを読み取り専用でロックしました: {manifestPath}");
        }
    }
}
```

**呼び出し時点:**
- `Main.OnInitializeMelon()` で初期化時点に呼び出し
- TextHook 初期化直後、他 Hook 初期化前に実行

**参考:**
- マニフェストファイルを読み取り専用に設定すると Steam がゲームをアップデートしません
- 手動でアップデートするにはファイル属性から読み取り専用を解除する必要があります

## TrackData 注入実装

### TrackData コピーおよび注入

**場所:** `TrackDataAnalyzer.cs` 系

**過程:**
1. MusicSelect シーンで最初の TrackData をコピー
2. 基本コンストラクタで新規インスタンスを生成
3. すべてのフィールドをコピー（配列、Dictionary 含む）
4. `TrackInfoParser.ParseTrackInfo()` で txt ファイルをパース
5. DisplayName, Artist, 難易度フィールドを設定
6. `trackDatas` リストに追加

**分離されたファイル:**
- `TrackDataAnalyzer.AlbumFolders.cs`: アルバムフォルダ列挙および選択
- `TrackDataAnalyzer.TrackInfo.cs`: `track_info.txt` パース結果を TrackData に適用
- `TrackDataAnalyzer.TrackList.cs`: TrackList/trackDatas 反映
- `TrackDataAnalyzer.Difficulty.cs`: 難易度配列変換および設定
- `TrackDataAnalyzer.Inject.cs`: TrackData 複製および注入フロー

### TrackData.DisplayName (フィールド・読取)

- **注入(書込):** `sxtg2-mod/Features/TrackDataAnalyzer.Inject.cs` の `ApplyTrackInfo()` はインスタンス**フィールド** `DisplayName` のみを `GetField` で探して `SetValue` する。プロパティ setter は使用しない。Sixtar Gate STARTRAIL 対象ビルドで実行時にフィールド存在・設定が確認済み。
- **読取:** `ReflectionHelper.GetFirstMemberValueSafe` 等は候補名 (`DisplayName`, `displayName`, `Title`) ごとに**フィールドを先に**、無ければ**同名プロパティ getter** を試行する。例: `ManagerMusicSelectHook.Preview.cs` の `PlayPreviewPrefix` もフィールド優先・無ければプロパティ。

**txt ファイル形式:**
```
제목: 曲タイトル
아티스트: 作曲者名
난이도: 1,2,3
```

## サムネイルおよびデモ注入実装

### サムネイル注入

**場所:** `ManagerMusicSelectHook.Thumbnail.cs`

**過程:**
1. トラック選択変更時に `ChangeTrackCursorPostfix()` 呼び出し
2. カスタムトラック確認 (`CustomTrackHelper.IsCustomTrack()`)
3. `ThumbnailLoader.LoadThumbnail()` 呼び出し
   - アルバムフォルダを優先検索
   - ファイル名パターン: `thumb.png`, `thumbnail.png`, `jacket.png`, `{trackId}_thumb.png` 等
   - `Texture2D.LoadImage()` で画像をロード
   - `Sprite.Create()` で Sprite を生成
4. `FindFullsizeJacketImages()` でターゲット画像を探索
   - "Jacket Image" という名前を持つ画像のうち
   - パスに "Fullsize Jacket" が含まれる場合のみ選択
5. `ApplyThumbnailToImages()` でサムネイルを設定
   - `targetImage.sprite = sprite`（サイズ調整なし、元のサイズそのまま）

### デモ音楽注入

**場所:** `ManagerMusicSelectHook.Demo.cs` 系

**過程:**
1. `ManagerMusicSelectHook.Demo.FileResolver.cs` がカスタムアルバムフォルダから `demo.*` ファイルを探します。
2. `ManagerMusicSelectHook.Demo.AudioSource.cs` が再生対象の `AudioSource` を探します。
3. `ManagerMusicSelectHook.Demo.cs` がコルーチンでファイルをロードし、`AudioSource.clip` 設定および再生を実行します。
4. preview 側は `ManagerMusicSelectHook.Preview.FileResolver.cs`、`.Preview.AudioSources.cs`、`.Preview.Audio.cs` でそれぞれファイル選択、AudioSource 探索/ミュート、非同期ロード/再生を分けて処理します。

---

## 主なコード位置

### 型抽出
- `SXGTDataHook.ClearAllNotes()`: laneData から実際の型を抽出
- `SXGTDataHook.GetShortNoteType()`: ShortNote 型返却
- `SXGTDataHook.GetHoldNoteType()`: HoldNote 型返却
- `SXGTDataHook.ExtractNoteDataTypeFromLaneData()`: laneData から Note 型抽出

### ノーツ生成
- `CustomChartInjector.CreateGameNote()`: ゲームノーツ生成の高水準フロー
- `CustomChartInjector.NoteConstructors.cs`: Short/Hold コンストラクタ選択および呼び出し
- `CustomChartInjector.NoteEnums.cs`: ゲーム enum 型/値キャッシュ
- `CustomChartInjector.FindFieldCaseInsensitive()`: 大文字小文字無視のフィールド探索
- `CustomChartInjector.SetNoteField()`: フィールド設定
- `CustomChartInjector.GenerateTickTimeArray()`: tickTime 配列生成

### フック
- `SXGTDataHook.SXGTDataConstructorPostfix`: SXGTData コンストラクタフック
- `SXGTDataHook.ProcessPendingNoteRemovalAndInjection()`: 元ノーツ削除および注入実行
- `ManagerPlayHook.SetBmsPostfix`: set_bms メソッドフック
- `ManagerPlayHook.FetchBMSToModulesPostfix`: FetchBMSToModules メソッドフック
- `ManagerPlayHook.GetPatternFromDirPostfix`: GetPatternFromDir メソッドフック

### 主なファイル情報

- **SXGTDataHook.cs 系** - コアフックファイル
  - SXGTData コンストラクタフック
  - カスタム譜面注入トリガー
  - 型抽出は `SXGTDataHook.NoteTypeExtraction.cs`、ノーツ数更新は `CustomChartInjector` が処理

- **TrackDataAnalyzer.cs 系**
  - TrackData 分析および注入
  - 複数アルバム対応
  - 難易度フィールド設定

- **BGMPlayerHook.cs 系**
  - BGM ファイル探索および差し替え
  - アルバムフォルダベースの BGM 検索
  - UnityWebRequest による非同期ロード

- **PauseMethodHelper.cs 系**
  - 元の `ManagerPlay.PauseGame()` Postfix で `RG_PS_Pause.jacketImage` にカスタムサムネイルを設定します。
  - ESC を直接検知したり一時停止メニューを強制的に呼び出したりしません。
    - `RG_PS_Pause.Show()` を呼び出して一時停止メニュー表示
  - `SetEyecatchImage()`: Eyecatch 画像設定
    - ManagerPlay から TrackData 探索 (playTrack → trackData → bms 順)
    - Track ID と DisplayName 抽出
    - "Eyecatch Image" という名前の Image コンポーネント探索
    - アルバムフォルダからサムネイルをロード（ThumbnailLoader 使用、DisplayName ベース）
    - アルバムフォルダで見つからなければ hwa ルートフォルダを検索
    - Eyecatch Image に sprite 設定

- **ManagerMusicSelectHook.Preview.cs 系**
  - カスタムトラック Preview 再生
  - demo/music ファイル探索および再生

- **SteamManifestLock.cs**
  - Steam マニフェストファイルの読み取り専用設定
  - ゲームアップデート自動遮断
  - steamapps フォルダ自動探索

---

## アセンブリ属性

MOD は次のアセンブリ属性を使用します:

```csharp
[assembly: MelonInfo(typeof(sxtg2.Main), "sxtg2", "1.0.0", "Meowzter")]
[assembly: MelonGame("Lyrebird Studio", "Sixtar Gate STARTRAIL")]
[assembly: MelonColor(128, 0, 255, 255)] // Purple (R, G, B, A)
```

**場所**: `sxtg2-mod/Main/` (エントリ: `Main.cs`)

## DLL 参照

プロジェクトは次の DLL を参照します:

### MelonLoader 関連
- **MelonLoader.dll**: MelonLoader フレームワーク
  - パス: `{ゲームインストールフォルダ}\MelonLoader\net35\MelonLoader.dll`
- **0Harmony.dll**: Harmony パッチライブラリ
  - パス: `{ゲームインストールフォルダ}\MelonLoader\net35\0Harmony.dll`

### Unity Engine 関連
- **UnityEngine.dll**: Unity エンジンコア
- **UnityEngine.CoreModule.dll**: Unity コアモジュール
- **UnityEngine.AudioModule.dll**: オーディオモジュール（BGM 差し替えに使用）
- **UnityEngine.VideoModule.dll**: ビデオモジュール（BGA 差し替えに使用）
- **UnityEngine.UnityWebRequestModule.dll**: Web リクエストモジュール
- **UnityEngine.UnityWebRequestAudioModule.dll**: オーディオ Web リクエストモジュール（BGM ストリーミングに使用）
- **UnityEngine.UnityWebRequestTextureModule.dll**: テクスチャ Web リクエストモジュール（サムネイルロードに使用）
- **UnityEngine.InputLegacyModule.dll**: 入力モジュール（ESC キー検知に使用）
- **UnityEngine.ImageConversionModule.dll**: 画像変換モジュール（サムネイルロードに使用）
- **UnityEngine.UI.dll**: Unity UI モジュール（テキストフックに使用）

**参考**: すべての Unity DLL は `{ゲームインストールフォルダ}\Sixtar Gate STARTRAIL_Data\Managed\` パスにあります。

**プロジェクトファイル**: `sxtg2-mod/sxtg2.csproj`

---

## 関連ドキュメント

- [GAME_LOGIC.md](../02-systems/GAME_LOGIC.md): ゲームロジック分析およびノーツ生成過程
- [BMS_PARSING.md](../02-systems/BMS_PARSING.md): BMS ファイルパース詳細
- [DOCUMENTATION.md](../00-overview/DOCUMENTATION.md): 総合参照ドキュメント
