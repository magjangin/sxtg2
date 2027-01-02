using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using sxtg2.Helpers;

namespace sxtg2.Features
{
    public static partial class CustomMarathon
    {
        private static GUIStyle _titleStyle;
        private static GUIStyle _bodyStyle;

        public static void Draw()
        {
            if (!IsActive)
                return;

            try
            {
                EnsureStyles();

                if (_result == null)
                {
                    DrawLoadingBanner();
                    return;
                }

                int done = _run.Current + 1;
                int total = _run.Tracks.Count;
                bool isLast = done >= total;
                BuildResultOverlayText(done, total, isLast, out string title, out string body);

                const float width = 680f;
                float height = isLast ? 70f : 94f;
                var box = new Rect((Screen.width - width) / 2f, 18f, width, height);
                Color accent = isLast ? new Color(1f, 0.82f, 0.3f, 1f) : new Color(0.45f, 0.8f, 1f, 1f);
                DrawBannerBox(box, accent);

                GUI.Label(new Rect(box.x, box.y + 8f, box.width, 30f), title, _titleStyle);
                GUI.Label(new Rect(box.x, box.y + 38f, box.width, height - 42f), body, _bodyStyle);
            }
            catch (Exception ex)
            {
                ModLog.WarningOnChange("marathon-draw", "[CustomMarathon] OnGUI 드로우 에러", ex);
            }
        }

        private static void BuildResultOverlayText(int done, int total, bool isLast, out string title, out string body)
        {
            title = isLast
                ? $"커스텀 마라톤 완주!  {done} / {total}"
                : $"커스텀 마라톤  {done} / {total}";

            if (isLast)
            {
                body = "Enter: 곡 목록으로";
                return;
            }

            var nextTrack = _run.Tracks[done];
            body = $"다음 곡: {nextTrack?.DisplayName ?? "(없음)"}{UpcomingAfter(done)}\nEnter: 다음 곡    Esc: 그만하기";
            float delay = SaveCustomKeyConfig.CustomMarathonAutoNext;
            if (delay > 0f)
            {
                float left = Mathf.Max(0f, delay - (Time.unscaledTime - _resultShownAt));
                body += $"    ({left:0}초 뒤 자동 진행)";
            }
        }

        private static void DrawBannerBox(Rect box, Color accentColor)
        {
            GuiTextures.Fill(box, new Color(0.04f, 0.04f, 0.08f, 0.82f));
            GuiTextures.Fill(new Rect(box.x, box.y, box.width, 3f), accentColor);
        }

        // "다음 곡" 뒤에 이어질 곡을 두 개까지 붙여 순서가 보이게 한다. 예: " → press start → rise …"
        private static string UpcomingAfter(int index)
        {
            int first = index + 1;
            if (first >= _run.Tracks.Count)
                return "  (마지막 곡)";

            string firstName = _run.Tracks[first]?.DisplayName ?? "(없음)";
            int second = index + 2;
            if (second >= _run.Tracks.Count)
                return " → " + firstName;

            string secondName = _run.Tracks[second]?.DisplayName ?? "(없음)";
            string tail = " → " + firstName + " → " + secondName;
            return index + 3 < _run.Tracks.Count ? tail + " …" : tail;
        }

        // 결과창에서 넘어온 직후 로딩 화면 위쪽에 지금 시작하는 곡을 띄운다.
        private static void DrawLoadingBanner()
        {
            if (!string.Equals(SceneManager.GetActiveScene().name, "PlayLoading", StringComparison.Ordinal))
                return;

            if (_run.Current < 0 || _run.Current >= _run.Tracks.Count)
                return;

            var track = _run.Tracks[_run.Current];
            if (track == null)
                return;
            string text = $"커스텀 마라톤  {_run.Current + 1} / {_run.Tracks.Count}  ·  {track.DisplayName}";

            const float width = 520f;
            var box = new Rect((Screen.width - width) / 2f, 18f, width, 40f);
            DrawBannerBox(box, new Color(0.45f, 0.8f, 1f, 1f));
            GUI.Label(new Rect(box.x, box.y + 4f, box.width, 36f), text, _titleStyle);
        }

        private static void EnsureStyles()
        {
            if (_titleStyle == null)
            {
                _titleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 20
                };
                _titleStyle.normal.textColor = Color.white;
            }

            if (_bodyStyle == null)
            {
                _bodyStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.UpperCenter,
                    fontSize = 15
                };
                _bodyStyle.normal.textColor = new Color(1f, 1f, 1f, 0.85f);
            }
        }
    }
}
