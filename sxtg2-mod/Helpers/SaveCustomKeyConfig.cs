using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace sxtg2.Helpers
{
    public static partial class SaveCustomKeyConfig
    {
        public const float DefaultMaxScore = 1000000f;

        private static bool _initialized = false;
        private static int _reloadCount = 0;

        public static bool AutoPlay { get; set; }
        public static bool AllPerfect { get; set; }
        public static bool BlockSave { get; set; }
        public static bool EnableJudgmentBar { get; set; }
        public static bool JudgmentBarVertical { get; set; }
        public static int JudgmentBarShape { get; set; }
        public static int JudgmentBarRangeShape { get; set; }
        public static bool JudgmentBarCapsule
        {
            get => JudgmentBarShape == 1;
            set => JudgmentBarShape = value ? 1 : (JudgmentBarShape == 1 ? 0 : JudgmentBarShape);
        }
        public static string JudgmentBarSide { get; set; }
        public static bool EnableKeyViewer { get; set; }
        public static Color KeyViewerPressedColor { get; set; }
        public static Color KeyViewerNormalColor { get; set; }
        public static Color KeyViewerGatePressedColor { get; set; }
        public static float MaxScore { get; set; }

        public static bool EnableNoteSway { get; set; }
        public static float NoteSwayAmplitude { get; set; }
        public static float NoteSwaySpeed { get; set; }
        public static bool NoteSwayDamping { get; set; }
        public static float NoteSwayDampingTime { get; set; }

        public static bool EnableNoteSpeedChaos { get; set; }
        public static float NoteSpeedChaosMin { get; set; }
        public static float NoteSpeedChaosMax { get; set; }
        public static bool NoteSpeedChaosPerLane { get; set; }

        public static bool EnableCustomNotes { get; set; }

        public static float SuddenPercent { get; set; }
        public static float HiddenPercent { get; set; }
        public static float LaneCoverSoftness { get; set; }
        public static bool LaneCoverDebug { get; set; }

        /// <summary>무인 점검(<see cref="Features.SmokeTest"/>).</summary>
        public static bool SmokeTest { get; set; }

        // 페이드 인/아웃. 위치와 길이는 판정선 = 0%, 화면 끝 = 100% 기준.
        public static bool EnableFadeIn { get; set; }
        public static float FadeInStart { get; set; }
        public static float FadeInLength { get; set; }
        public static bool EnableFadeOut { get; set; }
        public static float FadeOutStart { get; set; }
        public static float FadeOutLength { get; set; }

        /// <summary>서든/히든과 페이드 인/아웃을 합친 레인 가림 위치(설정 로드 시 캐시).</summary>
        public static LaneCoverBand LaneCover { get; private set; }

        private static void RefreshLaneCoverCache()
        {
            LaneCover = LaneCoverBand.From(
                SuddenPercent, HiddenPercent,
                EnableFadeIn, FadeInStart, FadeInLength,
                EnableFadeOut, FadeOutStart, FadeOutLength);
        }

        public static bool EnableCustomMarathon { get; set; }
        public static float CustomMarathonAutoNext { get; set; }

        // ───────────── 설정 항목 표 ─────────────
        // 파일 읽기(이름/별칭 → 값), 기본 파일 만들기, 구역 형식으로 다시 쓰기, 재로드 전후 비교가 전부 이 표 하나를 쓴다.
        // 새 설정은 여기에 한 줄만 넣으면 된다.

        private sealed class Setting
        {
            public string Key;
            public string[] Aliases = new string[0];
            public string[] Comments = new string[0];
            public Action<string> Parse;
            public Func<string> Format;
            // 예전 이름. 읽기만 하고 파일에는 쓰지 않는다(구역 형식으로 다시 쓸 때 대표 항목으로 옮겨 적힌다).
            public bool Legacy;

            public Setting Alias(params string[] aliases)
            {
                Aliases = aliases;
                return this;
            }
        }

        private sealed class Section
        {
            public string Title;
            public string[] Comments = new string[0];
            public Setting[] Settings;
        }

        private const string SectionMarker = "# ===== [";

        private static Setting Bool(string key, Func<bool> get, Action<bool> set, params string[] comments) => new Setting
        {
            Key = key,
            Comments = comments,
            Parse = val => set(ParseFlexibleBool(val, get())),
            Format = () => get() ? "1" : "0"
        };

        private static Setting Number(string key, Func<float> get, Action<float> set, float min, float max, params string[] comments) => new Setting
        {
            Key = key,
            Comments = comments,
            Parse = val => set(ParseFloatSetting(key, ConfigValueParser.ToHalfWidth(val).TrimEnd('%', ' '), get(), min, max)),
            Format = () => NumText(get(), "0.###")
        };

        private static Setting Shape(string key, Func<int> get, Action<int> set, bool allowFollow, params string[] comments) => new Setting
        {
            Key = key,
            Comments = comments,
            Parse = val => set(ParseShapeSetting(key, val, get(), allowFollow)),
            Format = () => get().ToString(CultureInfo.InvariantCulture)
        };

        private static Setting ColorValue(string key, Func<Color> get, Action<Color> set, params string[] comments) => new Setting
        {
            Key = key,
            Comments = comments,
            Parse = val => set(ParseColorSetting(key, val, get())),
            Format = () => ColorText(get())
        };

        private static readonly Section[] Sections =
        {
            new Section
            {
                Title = "플레이",
                Settings = new[]
                {
                    Bool("AutoPlay", () => AutoPlay, v => AutoPlay = v, "오토 플레이 (1 = 켜짐, 0 = 꺼짐)"),
                    Bool("AllPerfect", () => AllPerfect, v => AllPerfect = v, "올 퍼펙트 판정 조작 - BLUESTAR (1 = 켜짐, 0 = 꺼짐)"),
                    Bool("BlockSave", () => BlockSave, v => BlockSave = v, "베스트 스코어 / 랭킹 저장 차단 (1 = 켜짐, 0 = 꺼짐)"),
                    Number("MaxScore", () => MaxScore, v => MaxScore = v, 0.001f, float.MaxValue,
                        "점수 상한 (만점 기준값). 기본값 1000000 = 원본과 동일",
                        "1000000 이외의 값을 넣으면 판정 점수 계산의 만점이 그 값으로 바뀝니다.").Alias("ScoreLimit"),
                }
            },
            new Section
            {
                Title = "판정바",
                Settings = new[]
                {
                    Bool("EnableJudgmentBar", () => EnableJudgmentBar, v => EnableJudgmentBar = v, "실시간 판정바 표시 (1 = 켜짐, 0 = 꺼짐)").Alias("JudgmentBar"),
                    Bool("JudgmentBarVertical", () => JudgmentBarVertical, v => JudgmentBarVertical = v, "판정바 방향 (1 = 세로, 0 = 가로)"),
                    Shape("JudgmentBarShape", () => JudgmentBarShape, v => JudgmentBarShape = v, allowFollow: false,
                        "판정바 모양 (0 = 사각 바, 1 = 알약 캡슐, 2 = 삼각/다이아몬드)"),
                    Shape("JudgmentBarRangeShape", () => JudgmentBarRangeShape, v => JudgmentBarRangeShape = v, allowFollow: true,
                        "판정바 안쪽 범위 박스 모양 (-1 = 판정바 모양 따라감, 0 = 사각, 1 = 알약, 2 = 삼각)"),
                    new Setting
                    {
                        Key = "JudgmentBarSide",
                        Comments = new[] { "판정바 위치 (Left = 화면 왼쪽, Right = 화면 오른쪽, Center = 기본 위치)",
                            "기본 위치는 세로 판정바는 왼쪽, 가로 판정바는 화면 정중앙입니다." },
                        Parse = val => JudgmentBarSide = ParseSideSetting("JudgmentBarSide", val, JudgmentBarSide),
                        Format = () => JudgmentBarSide
                    }.Alias("JudgmentBarPosition"),
                    new Setting
                    {
                        Key = "JudgmentBarCapsule",
                        Legacy = true,
                        Parse = val => JudgmentBarCapsule = ParseFlexibleBool(val, JudgmentBarCapsule),
                        Format = () => JudgmentBarCapsule ? "1" : "0"
                    },
                }
            },
            new Section
            {
                Title = "키뷰어",
                Settings = new[]
                {
                    Bool("EnableKeyViewer", () => EnableKeyViewer, v => EnableKeyViewer = v, "실시간 키뷰어 표시 (1 = 켜짐, 0 = 꺼짐)").Alias("KeyViewer"),
                    ColorValue("KeyViewerPressedColor", () => KeyViewerPressedColor, v => KeyViewerPressedColor = v,
                        "키를 눌렀을 때 색 (일반 노트 키)",
                        "형식: #RRGGBB, #RRGGBBAA, R,G,B,A, 색 이름 (시안, 마젠타, 노랑, 빨강, 파랑, 초록, 흰색, 검정, 주황, 보라, 분홍, 하늘, 민트)"),
                    ColorValue("KeyViewerNormalColor", () => KeyViewerNormalColor, v => KeyViewerNormalColor = v, "누르지 않았을 때 색"),
                    ColorValue("KeyViewerGatePressedColor", () => KeyViewerGatePressedColor, v => KeyViewerGatePressedColor = v, "GATE 키(가운데 4번)를 눌렀을 때 색"),
                }
            },
            new Section
            {
                Title = "노트 흔들림",
                Comments = new[] { "노트가 눈송이처럼 좌우로 흔들리며 내려오는 연출. 판정에는 영향이 없습니다." },
                Settings = new[]
                {
                    Bool("NoteSway", () => EnableNoteSway, v => EnableNoteSway = v, "흔들림 연출 (1 = 켜짐, 0 = 꺼짐)").Alias("EnableNoteSway"),
                    Number("NoteSwayAmplitude", () => NoteSwayAmplitude, v => NoteSwayAmplitude = v, 0f, 1000f, "흔들림 폭 (픽셀). 너무 크면 레인 밖으로 나가 잘릴 수 있습니다."),
                    Number("NoteSwaySpeed", () => NoteSwaySpeed, v => NoteSwaySpeed = v, 0f, 50f, "흔들림 속도 (초당 왕복 횟수)"),
                    Bool("NoteSwayDamping", () => NoteSwayDamping, v => NoteSwayDamping = v,
                        "판정선에 가까워지면 흔들림을 잦아들게 함 (1 = 켜짐, 0 = 꺼짐). 끄면 판정선에 닿을 때까지 흔들립니다."),
                    Number("NoteSwayDampingTime", () => NoteSwayDampingTime, v => NoteSwayDampingTime = v, 0.01f, 30f, "판정선 도달 몇 초 전부터 잦아들지"),
                }
            },
            new Section
            {
                Title = "노트 속도 카오스",
                Comments = new[] { "[챌린지] 노트마다 낙하 속도가 제각각이라 서로 추월합니다. 판정에는 영향이 없습니다." },
                Settings = new[]
                {
                    Bool("NoteSpeedChaos", () => EnableNoteSpeedChaos, v => EnableNoteSpeedChaos = v, "속도 카오스 (1 = 켜짐, 0 = 꺼짐)").Alias("EnableNoteSpeedChaos"),
                    Number("NoteSpeedChaosMin", () => NoteSpeedChaosMin, v => NoteSpeedChaosMin = v, 0.05f, 10f, "속도 배율 최솟값 (1 = 원래 속도)"),
                    Number("NoteSpeedChaosMax", () => NoteSpeedChaosMax, v => NoteSpeedChaosMax = v, 0.05f, 10f, "속도 배율 최댓값"),
                    Bool("NoteSpeedChaosPerLane", () => NoteSpeedChaosPerLane, v => NoteSpeedChaosPerLane = v,
                        "1 = 레인마다 속도가 다름(같은 레인 안에서는 순서 유지), 0 = 노트마다 다름(완전 카오스)"),
                }
            },
            new Section
            {
                Title = "커스텀 노트 스킨",
                Settings = new[]
                {
                    Bool("CustomNotes", () => EnableCustomNotes, v => EnableCustomNotes = v,
                        "게임 폴더 CustomNotes 폴더의 PNG(Blue.png, Red.png 등)로 노트 모양을 바꿈 (1 = 켜짐, 0 = 꺼짐)",
                        "게임 인벤토리의 노트 스킨 목록에서 \"커스텀 노트\"를 고르거나 다른 스킨으로 옮기면 자동으로 바뀝니다.").Alias("EnableCustomNotes"),
                }
            },
            new Section
            {
                Title = "서든 / 히든",
                Comments = new[]
                {
                    "[챌린지] 레인 일부를 칼같이 가립니다. 판정선 = 0%, 노트가 나오는 화면 끝 = 100%로 잽니다.",
                    "Sudden/Hidden은 게임을 켤 때마다 0(끔)으로 돌아갑니다. 켠 뒤 여기서 올리면 다음 곡부터 적용됩니다."
                },
                Settings = new[]
                {
                    Number("Sudden", () => SuddenPercent, v => SuddenPercent = v, 0f, 90f,
                        "서든: 위쪽을 가릴 비율 (%, 0 = 끔). 예: 30 = 위쪽 30%를 가려 노트가 늦게 보임").Alias("SuddenPlus"),
                    Number("Hidden", () => HiddenPercent, v => HiddenPercent = v, 0f, 90f,
                        "히든: 판정선 쪽을 가릴 비율 (%, 0 = 끔). 서든과 합쳐 90%를 넘으면 히든이 줄어듭니다.").Alias("HiddenPlus"),
                    Number("LaneCoverSoftness", () => LaneCoverSoftness, v => LaneCoverSoftness = v, 0f, 500f,
                        "칼같이 가린 경계를 살짝 흐리는 폭 (픽셀, 0 = 칼같이 자름)"),
                }
            },
            new Section
            {
                Title = "페이드 인 / 페이드 아웃",
                Comments = new[]
                {
                    "[챌린지] 노트가 서서히 나타나거나(페이드 인) 서서히 사라집니다(페이드 아웃).",
                    "위치·길이는 판정선 = 0%, 노트가 나오는 화면 끝 = 100% 기준입니다.",
                    "같은 쪽에 서든(히든)도 켜면 더 많이 가리는 쪽 경계가 쓰입니다.",
                    "FadeIn/FadeOut은 게임을 켤 때마다 0(끔)으로 돌아갑니다. 위치와 길이는 그대로 남습니다."
                },
                Settings = new[]
                {
                    Bool("FadeIn", () => EnableFadeIn, v => EnableFadeIn = v, "페이드 인: 내려오는 노트가 서서히 나타남 (1 = 켜짐, 0 = 꺼짐)"),
                    Number("FadeInStart", () => FadeInStart, v => FadeInStart = v, 0f, 100f,
                        "나타나기 시작하는 위치 (%). 100 = 화면 끝에서부터, 60 = 레인 60% 높이에서부터"),
                    Number("FadeInLength", () => FadeInLength, v => FadeInLength = v, 0f, 100f,
                        "이 길이(%)만큼 내려오는 동안 투명 → 불투명. 예: 시작 100, 길이 20 → 80% 높이부터 완전히 보임"),
                    Bool("FadeOut", () => EnableFadeOut, v => EnableFadeOut = v, "페이드 아웃: 판정선에 다가가는 노트가 서서히 사라짐 (1 = 켜짐, 0 = 꺼짐)"),
                    Number("FadeOutStart", () => FadeOutStart, v => FadeOutStart = v, 0f, 100f,
                        "사라지기 시작하는 위치 (%). 예: 40 = 레인 40% 높이부터 흐려지기 시작"),
                    Number("FadeOutLength", () => FadeOutLength, v => FadeOutLength = v, 0f, 100f,
                        "이 길이(%)만큼 내려오는 동안 불투명 → 투명. 예: 시작 20, 길이 20 → 판정선에서 완전히 사라짐"),
                }
            },
            new Section
            {
                Title = "커스텀 곡 마라톤",
                Settings = new[]
                {
                    Bool("CustomMarathon", () => EnableCustomMarathon, v => EnableCustomMarathon = v,
                        "마라톤 (1 = 켜짐, 0 = 꺼짐). 커스텀 곡 하나를 시작하면 결과창 Enter로 아직 안 친 다음 커스텀 곡이 바로 시작됩니다.",
                        "모든 커스텀 곡을 한 번씩 돌면 목록으로 돌아갑니다. 고른 곡이 1번, 나머지는 매번 무작위(같은 곡은 다시 안 나옴).",
                        "결과창에서 Esc = 마라톤 그만하고 목록으로").Alias("EnableCustomMarathon"),
                    Number("CustomMarathonAutoNext", () => CustomMarathonAutoNext, v => CustomMarathonAutoNext = v, 0f, 600f,
                        "결과창에서 몇 초 뒤 자동으로 다음 곡으로 넘어갈지 (0 = Enter를 누를 때만)"),
                }
            },
            new Section
            {
                Title = "진단",
                Settings = new[]
                {
                    Bool("LaneCoverDebug", () => LaneCoverDebug, v => LaneCoverDebug = v,
                        "서든/히든/페이드 계산선을 화면에 그림 (빨강 = 판정선, 하늘색 = 가림 경계, 연두 = 페이드가 끝나는 곳). 확인이 끝나면 0으로"),
                    Bool("SmokeTest", () => SmokeTest, v => SmokeTest = v,
                        "무인 점검: 1로 두고 게임을 켜면 소리 없이 커스텀 곡 하나를 스스로 플레이하고 로그에 [SmokeTest] PASS/FAIL을 남김. 기록은 저장되지 않음",
                        "모드가 잘 도는지 볼 때만 켜고, 다 보았으면 0으로. 다른 설정과 달리 게임을 켤 때만 읽습니다."),
                }
            },
        };

        // 대표 이름과 별칭(대소문자 무시) → 항목. Sections 다음에 선언해야 초기화 순서가 맞는다.
        private static readonly Dictionary<string, Setting> SettingsByName = BuildSettingsLookup();

        private static Dictionary<string, Setting> BuildSettingsLookup()
        {
            var lookup = new Dictionary<string, Setting>(StringComparer.OrdinalIgnoreCase);
            foreach (var section in Sections)
            {
                foreach (var setting in section.Settings)
                {
                    lookup[setting.Key] = setting;
                    foreach (var alias in setting.Aliases)
                        lookup[alias] = setting;
                }
            }
            return lookup;
        }

        static SaveCustomKeyConfig()
        {
            ResetToDefaults();
        }

        /// <summary>
        /// 모든 값을 기본값으로 되돌린다. 재로드 때 이걸 먼저 하지 않으면, 사용자가 설정 줄을
        /// 지우거나 주석 처리해도 파서가 폴백으로 "현재 값"을 쓰기 때문에 직전 값이 그대로 살아남는다.
        /// </summary>
        public static void ResetToDefaults()
        {
            AutoPlay = false;
            AllPerfect = false;
            BlockSave = true;
            MaxScore = DefaultMaxScore;
            EnableCustomNotes = true;
            SmokeTest = false;
            EnableCustomMarathon = false;
            CustomMarathonAutoNext = 0f;

            ResetOverlayDefaults();
            ResetNoteEffectDefaults();
            ResetLaneCoverDefaults();
            RefreshLaneCoverCache();
        }

        private static void ResetOverlayDefaults()
        {
            EnableJudgmentBar = true;
            JudgmentBarVertical = true;
            JudgmentBarShape = 0;
            JudgmentBarRangeShape = -1;
            JudgmentBarSide = "Center";
            EnableKeyViewer = true;
            KeyViewerPressedColor = new Color(0.15f, 0.75f, 0.85f, 0.85f);
            KeyViewerNormalColor = new Color(0.08f, 0.08f, 0.08f, 0.65f);
            KeyViewerGatePressedColor = new Color(1.0f, 0.25f, 0.5f, 0.9f);
        }

        private static void ResetNoteEffectDefaults()
        {
            EnableNoteSway = false;
            NoteSwayAmplitude = 12f;
            NoteSwaySpeed = 0.8f;
            NoteSwayDamping = true;
            NoteSwayDampingTime = 0.4f;

            EnableNoteSpeedChaos = false;
            NoteSpeedChaosMin = 0.6f;
            NoteSpeedChaosMax = 1.8f;
            NoteSpeedChaosPerLane = false;
        }

        private static void ResetLaneCoverDefaults()
        {
            SuddenPercent = 0f;
            HiddenPercent = 0f;
            LaneCoverSoftness = 24f;
            LaneCoverDebug = false;

            EnableFadeIn = false;
            FadeInStart = 100f;
            FadeInLength = 20f;
            EnableFadeOut = false;
            FadeOutStart = 20f;
            FadeOutLength = 20f;
        }
    }
}
