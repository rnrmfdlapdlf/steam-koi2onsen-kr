using System;
using System.Collections.Generic;
using sv08;
using UnityEngine;
using UnityEngine.UI;

namespace KoiKoiKR
{
    /// <summary>
    /// 패처가 Assembly-CSharp 안에 호출을 심는 진입점.
    /// ★ 이 클래스의 이름·메서드 이름·시그니처는 패처(HookSpec)와 짝을 이루므로 바꾸지 않는다.
    ///   (바꾸면 게임 DLL을 다시 패치해야 함) 내부 동작은 자유롭게 바꿔도 된다.
    /// ★ 모든 메서드는 예외를 밖으로 던지지 않고, 실패하면 원래 값을 돌려준다.
    /// </summary>
    public static class Hooks
    {
        public const int ApiVersion = 5;

        private static bool _initDone;
        private static readonly HashSet<string> SeenHooks = new HashSet<string>();

        private static void EnsureInit()
        {
            if (_initDone) return;
            _initDone = true;
            try
            {
                Log.Init();
                Log.Info("KoiKoiKR 시작 · API v" + ApiVersion + " · " + typeof(Hooks).Assembly.GetName().Version
                         + " · dataPath=" + Application.dataPath + " · Unity " + Application.unityVersion);
                Mod.Init();
            }
            catch (Exception e) { Log.Error("초기화 실패", e); }
        }

        private static void Seen(string name)
        {
            if (SeenHooks.Add(name)) Log.Info("hook 호출 확인: " + name);
        }

        /// <summary>UtilText.GetScenarioTextList() 반환 직전.</summary>
        public static Dictionary<string, ScenarioTextList.ParamFromLang> OnScenario(Dictionary<string, ScenarioTextList.ParamFromLang> result)
        {
            try { EnsureInit(); Seen("OnScenario"); return Mod.OnScenario(result) ?? result; }
            catch (Exception e) { Log.Error("OnScenario", e); return result; }
        }

        /// <summary>UtilText.GetNameTextList() 반환 직전.</summary>
        public static NameTextList OnNames(NameTextList result)
        {
            try { EnsureInit(); Seen("OnNames"); return Mod.OnNames(result) ?? result; }
            catch (Exception e) { Log.Error("OnNames", e); return result; }
        }

        /// <summary>UtilText.GetFont() 반환 직전.</summary>
        public static Font OnFont(Font result)
        {
            try { EnsureInit(); Seen("OnFont"); return Mod.OnFont(result) ?? result; }
            catch (Exception e) { Log.Error("OnFont", e); return result; }
        }

        /// <summary>UtilText.SetTextStyle(Text) 끝.</summary>
        public static void OnTextStyle(Text text)
        {
            try { EnsureInit(); Seen("OnTextStyle"); Mod.OnTextStyle(text); }
            catch (Exception e) { Log.Error("OnTextStyle", e); }
        }

        /// <summary>TextMover.Update() 끝 (매 프레임).</summary>
        public static void OnTextMover(TextMover mover)
        {
            try { EnsureInit(); Seen("OnTextMover"); Mod.OnTextMover(mover); }
            catch (Exception e) { Log.Error("OnTextMover", e); }
        }

        /// <summary>UtilText.GetInstructionText(id) / InstructionManager.GetInstructionText(id) 반환 직전 (v2).</summary>
        public static string OnInstructionText(string result, string id)
        {
            try { EnsureInit(); Seen("OnInstructionText"); return Mod.OnTableText("InstructionText", id, result); }
            catch (Exception e) { Log.Error("OnInstructionText", e); return result; }
        }

        /// <summary>LoadingTips.GetText(id) 반환 직전 (v2).</summary>
        public static string OnLoadingText(string result, string id)
        {
            try { EnsureInit(); Seen("OnLoadingText"); return Mod.OnTableText("LoadingText", id, result); }
            catch (Exception e) { Log.Error("OnLoadingText", e); return result; }
        }

        /// <summary>CharacterManager.NeedsMosaic(id) 반환 직전 (v3). ini의 CensorMark=false면 가림 마크를 숨긴다.</summary>
        public static bool OnNeedsMosaic(bool result, ID_Character id)
        {
            try { EnsureInit(); Seen("OnNeedsMosaic"); return Mod.OnNeedsMosaic(result, id); }
            catch (Exception e) { Log.Error("OnNeedsMosaic", e); return result; }
        }

        /// <summary>ChoiceTextController.SetPosition(...) 끝 (v4).</summary>
        public static void OnChoicePosition(ChoiceTextController controller)
        {
            try { EnsureInit(); Seen("OnChoicePosition"); Mod.OnChoicePosition(controller); }
            catch (Exception e) { Log.Error("OnChoicePosition", e); }
        }

        /// <summary>TitleScript.Start() 끝 (v5).</summary>
        public static void OnTitleStart(TitleScript title)
        {
            try { EnsureInit(); Seen("OnTitleStart"); TitleScreen.Apply(title); }
            catch (Exception e) { Log.Error("OnTitleStart", e); }
        }

        /// <summary>TalkTextController.Start() 끝.</summary>
        public static void OnTalkStart(TalkTextController controller)
        {
            try { EnsureInit(); Seen("OnTalkStart"); Mod.OnTalkStart(controller); }
            catch (Exception e) { Log.Error("OnTalkStart", e); }
        }
    }
}
