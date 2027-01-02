using System;
using System.IO;
using System.Reflection;
using HarmonyLib;
using MelonLoader;
using UnityEngine;

namespace sxtg2.Helpers
{
    /// <summary>게임 설치 폴더와 하위 표준 폴더 경로를 한 곳에서 계산한다.</summary>
    internal static class GamePaths
    {
        public static string GetGameRoot()
        {
            return Path.GetDirectoryName(Application.dataPath);
        }

        public static string GetSubFolder(string folderName)
        {
            string root = GetGameRoot();
            return string.IsNullOrEmpty(root) ? null : Path.Combine(root, folderName);
        }
    }

    internal static class SafeReflect
    {
        public static AccessTools.FieldRef<TInstance, TField> FieldRef<TInstance, TField>(string fieldName)
        {
            if (string.IsNullOrEmpty(fieldName))
                return null;

            try
            {
                var field = AccessTools.Field(typeof(TInstance), fieldName);
                if (field == null)
                {
                    MelonLogger.Warning($"[SafeReflect] 필드를 찾지 못했습니다: {typeof(TInstance).FullName}.{fieldName}");
                    return null;
                }
                if (field.IsLiteral)
                {
                    MelonLogger.Warning($"[SafeReflect] 상수(literal) 필드는 FieldRef로 접근할 수 없습니다: {typeof(TInstance).FullName}.{fieldName}");
                    return null;
                }
                if (typeof(TField).IsValueType ? field.FieldType != typeof(TField) : !typeof(TField).IsAssignableFrom(field.FieldType))
                {
                    MelonLogger.Warning($"[SafeReflect] 필드 형식이 맞지 않습니다: {typeof(TInstance).FullName}.{fieldName} (기대 {typeof(TField).Name}, 실제 {field.FieldType.Name})");
                    return null;
                }
                return AccessTools.FieldRefAccess<TInstance, TField>(field);
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[SafeReflect] 필드 접근 실패 ({typeof(TInstance).FullName}.{fieldName}): {ex.Message}");
                return null;
            }
        }

        public static TDelegate MethodDelegate<TDelegate>(MethodInfo method) where TDelegate : Delegate
        {
            if (method == null)
                return null;
            if (method.IsGenericMethodDefinition)
            {
                MelonLogger.Warning($"[SafeReflect] 열린 제네릭 메서드는 델리게이트로 만들 수 없습니다 ({method.DeclaringType?.FullName}.{method.Name})");
                return null;
            }
            try
            {
                return AccessTools.MethodDelegate<TDelegate>(method);
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[SafeReflect] 메서드 델리게이트 생성 실패 ({method.DeclaringType?.FullName}.{method.Name}): {ex.Message}");
                return null;
            }
        }
    }

    /// <summary>판정바·키뷰어·레인 커버 디버그·마라톤 표시가 함께 쓰는 1x1 흰 텍스처(색은 <c>GUI.color</c>로 입힌다).</summary>
    internal static class GuiTextures
    {
        private static Texture2D _white;

        /// <summary>메인 스레드(OnGUI)에서만 부른다. 게임이 지웠으면 다시 만든다.</summary>
        public static Texture2D White
        {
            get
            {
                if (_white == null)
                {
                    _white = new Texture2D(1, 1);
                    _white.SetPixel(0, 0, Color.white);
                    _white.Apply();
                }
                return _white;
            }
        }

        /// <summary>사각형을 한 색으로 채우고 GUI 색을 흰색으로 되돌린다.</summary>
        public static void Fill(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, White);
            GUI.color = Color.white;
        }

        /// <summary>PNG/JPG 바이트에서 Sprite와 Texture2D를 만들고 실패 시 텍스처를 즉시 정리한다.</summary>
        public static Sprite LoadSpriteFromBytes(byte[] bytes, out Texture2D texture)
        {
            texture = null;
            if (bytes == null || bytes.Length == 0)
                return null;

            texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(bytes))
            {
                UnityEngine.Object.Destroy(texture);
                texture = null;
                return null;
            }

            try
            {
                return Sprite.Create(
                    texture,
                    new Rect(0, 0, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f));
            }
            catch
            {
                UnityEngine.Object.Destroy(texture);
                texture = null;
                throw;
            }
        }
    }
}
