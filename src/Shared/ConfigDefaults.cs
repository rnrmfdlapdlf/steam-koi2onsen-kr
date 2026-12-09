namespace KoiKoiKR
{
    /// <summary>
    /// KoiKoiKR.ini 기본값 (UTF-8). 게임 안 코드(Config)와 한글패치 프로그램(설치 때 미리 생성)이
    /// 이 파일 하나를 함께 컴파일해서 기본값이 어긋나지 않게 한다.
    /// </summary>
    internal static class ConfigDefaults
    {
        public const string FileName = "KoiKoiKR.ini";

        public const string Text =
            "; KoiKoiKR 한글패치 설정 (UTF-8)\r\n" +
            "[Font]\r\n" +
            "; 한글 표시에 쓸 Windows 폰트 (모든 사용자용으로 설치된 폰트 이름)\r\n" +
            "Font = Malgun Gothic\r\n" +
            "; 위 폰트에 없는 글자에 쓸 폰트 (쉼표로 구분)\r\n" +
            "FallbackOSFonts = Yu Gothic\r\n" +
            "; 줄 간격 배율. 게임 원래 폰트(줄 높이 2.00em)와 맑은 고딕(1.33em)의 차이를 메움.\r\n" +
            "; 줄이 붙어 보이면 키우고, 벌어져 보이면 줄이기\r\n" +
            "LineSpacingScale = 1.5\r\n" +
            "; true 면 글자 모양 기준으로 세로 정렬 (맑은 고딕 글자가 아래로 처지는 것 방지)\r\n" +
            "AlignByGeometry = true\r\n" +
            "\r\n" +
            "[Text]\r\n" +
            "; false 로 바꾸면 원문(일본어)으로 표시\r\n" +
            "ReplaceText = true\r\n" +
            "\r\n" +
            "[Adult]\r\n" +
            "; 성인 모드의 가림 마크(하트·원 등). false = 표시 안 함(한글패치 기본값), true = 원래 게임처럼 표시\r\n" +
            "CensorMark = false\r\n" +
            "\r\n" +
            "[NonVR]\r\n" +
            "; Non-VR판 전용 화면 설정 (VR판에는 적용되지 않음). 게임을 다시 시작하면 적용\r\n" +
            "; true = 전체화면, false = 창모드\r\n" +
            "FullScreen = true\r\n" +
            "; 해상도 (가로 x 세로). 0 = 자동: 전체화면은 모니터 해상도, 창모드는 1280x720\r\n" +
            "; 예) 720p 창모드: FullScreen = false, Width = 1280, Height = 720\r\n" +
            "Width = 0\r\n" +
            "Height = 0\r\n" +
            "\r\n" +
            "[VR]\r\n" +
            "; VR판 대사창을 원래 위치보다 위로 올리는 높이 (미터). 0 = 원래대로\r\n" +
            "; 0.25 = 대략 정면 눈높이 (원래 대사창은 눈높이보다 아래에 있음)\r\n" +
            "; 키·앉은 자세·헤드셋 착용에 따라 다르니 0.2~0.4 사이에서 조절. 게임을 다시 시작하면 적용\r\n" +
            "TalkRaise = 0.25\r\n" +
            "; VR판 선택지를 위로 올리는 높이 (미터). 이 줄이 없으면 TalkRaise 와 같은 값\r\n" +
            "ChoiceRaise = 0.25\r\n";
    }
}
