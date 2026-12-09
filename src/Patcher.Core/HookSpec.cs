using System.Collections.Generic;

namespace KoiKoiKR.Patcher
{
    public enum HookKind
    {
        /// <summary>반환값을 훅에 넘기고 훅의 반환값을 대신 돌려준다: return Hook(result);</summary>
        ReturnFilter,
        /// <summary>메서드 끝(모든 ret 직전)에 Hook(arg0) 호출. 인스턴스 메서드면 arg0 = this.</summary>
        AtExitWithArg0,
        /// <summary>반환값과 첫 번째 매개변수(this 제외)를 넘기고 훅의 반환값을 돌려준다: return Hook(result, param0);</summary>
        ReturnFilterWithParam0,
    }

    /// <summary>게임 메서드 ↔ KoiKoiKR.Hooks 메서드 짝. 런타임 DLL(Hooks.cs)과 반드시 일치해야 한다.</summary>
    public sealed class HookSpec
    {
        public string TargetType;
        public string TargetMethod;
        public int TargetParamCount;
        public HookKind Kind;
        public string HookMethod;

        public override string ToString() { return TargetType + "::" + TargetMethod + " -> Hooks." + HookMethod; }

        public const string HooksAssembly = "KoiKoiKR";
        public const string HooksNamespace = "KoiKoiKR";
        public const string HooksType = "Hooks";
        public const int ApiVersion = 5;

        public static readonly IReadOnlyList<HookSpec> All = new[]
        {
            new HookSpec { TargetType = "sv08.UtilText", TargetMethod = "GetScenarioTextList", TargetParamCount = 0, Kind = HookKind.ReturnFilter, HookMethod = "OnScenario" },
            new HookSpec { TargetType = "sv08.UtilText", TargetMethod = "GetNameTextList", TargetParamCount = 0, Kind = HookKind.ReturnFilter, HookMethod = "OnNames" },
            new HookSpec { TargetType = "sv08.UtilText", TargetMethod = "GetFont", TargetParamCount = 0, Kind = HookKind.ReturnFilter, HookMethod = "OnFont" },
            new HookSpec { TargetType = "sv08.UtilText", TargetMethod = "SetTextStyle", TargetParamCount = 1, Kind = HookKind.AtExitWithArg0, HookMethod = "OnTextStyle" },
            new HookSpec { TargetType = "sv08.TextMover", TargetMethod = "Update", TargetParamCount = 0, Kind = HookKind.AtExitWithArg0, HookMethod = "OnTextMover" },
            new HookSpec { TargetType = "sv08.TalkTextController", TargetMethod = "Start", TargetParamCount = 0, Kind = HookKind.AtExitWithArg0, HookMethod = "OnTalkStart" },
            // v2: ID → 문자열 표 (화면 아래 조작 안내, 로딩 팁)
            new HookSpec { TargetType = "sv08.UtilText", TargetMethod = "GetInstructionText", TargetParamCount = 1, Kind = HookKind.ReturnFilterWithParam0, HookMethod = "OnInstructionText" },
            new HookSpec { TargetType = "sv08.InstructionManager", TargetMethod = "GetInstructionText", TargetParamCount = 1, Kind = HookKind.ReturnFilterWithParam0, HookMethod = "OnInstructionText" },
            new HookSpec { TargetType = "sv08.LoadingTips", TargetMethod = "GetText", TargetParamCount = 1, Kind = HookKind.ReturnFilterWithParam0, HookMethod = "OnLoadingText" },
            // v3: 성인 모드 가림 마크(하트 등) 표시 여부. 모든 표시 판단이 이 함수를 거친다.
            new HookSpec { TargetType = "sv08.CharacterManager", TargetMethod = "NeedsMosaic", TargetParamCount = 1, Kind = HookKind.ReturnFilterWithParam0, HookMethod = "OnNeedsMosaic" },
            // v4: VR판 선택지 위치. Start에서 VR 좌표표를 받아 넣은 직후 한 번 올린다.
            new HookSpec { TargetType = "sv08.ChoiceTextController", TargetMethod = "SetPosition", TargetParamCount = 4, Kind = HookKind.AtExitWithArg0, HookMethod = "OnChoicePosition" },
            // v5: 타이틀 화면 (한글 로고, 패치 정보, 퍼블리셔 로고 오른쪽으로)
            new HookSpec { TargetType = "sv08.TitleScript", TargetMethod = "Start", TargetParamCount = 0, Kind = HookKind.AtExitWithArg0, HookMethod = "OnTitleStart" },
        };
    }
}
