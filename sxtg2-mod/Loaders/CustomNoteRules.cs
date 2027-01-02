using System;
using System.Collections.Generic;

namespace sxtg2.Loaders
{
    /// <summary>
    /// CustomNotes 폴더의 노트 타입 판별과 스프라이트 탐색 우선순위 규칙.
    /// UnityEngine에 의존하지 않는 순수 로직이라 sxtg2.LogicTests가 직접 링크해 검증한다.
    /// </summary>
    public static class CustomNoteRules
    {
        /// <summary>
        /// 노트 GameObject 이름(예: "_Blue(Clone)", "Default_Blue(Clone)")에서 타입을 뽑는다.
        /// 이름 끝에 "(Clone)"이 붙으므로 밑줄 위치로 자르지 않고 "_blue" 같은 표식이 들어 있는지로 판별한다.
        /// </summary>
        public static string ExtractNoteType(string gameObjectName)
        {
            if (string.IsNullOrEmpty(gameObjectName))
                return null;

            if (gameObjectName.IndexOf("_blue", StringComparison.OrdinalIgnoreCase) >= 0)
                return "Blue";
            if (gameObjectName.IndexOf("_red", StringComparison.OrdinalIgnoreCase) >= 0)
                return "Red";
            if (gameObjectName.IndexOf("_gate", StringComparison.OrdinalIgnoreCase) >= 0)
                return "Gate";
            return null;
        }

        /// <summary>메인 노트(shortNote) 탐색 이름. Gate만 Blue로 폴백하고 나머지는 없으면 원본을 유지한다.</summary>
        public static IEnumerable<string> GetNoteSpriteCandidates(string noteType)
        {
            if (string.IsNullOrEmpty(noteType))
                yield break;

            yield return noteType;
            if (string.Equals(noteType, "Gate", StringComparison.Ordinal))
                yield return "Blue";
        }

        /// <summary>끝노트(tailNote)/홀드 몸통(holdTexture) 탐색 순서: [Type][Suffix] → [Suffix][Type] → [Suffix] → [genericName].</summary>
        public static IEnumerable<string> GetPrioritizedSpriteCandidates(string noteType, string suffix, string genericName)
        {
            if (!string.IsNullOrEmpty(noteType))
            {
                yield return noteType + suffix;
                yield return suffix + noteType;
            }

            yield return suffix;
            yield return genericName;
        }
    }
}
