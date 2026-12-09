"""타이틀 전 주의 화면의 한글 그림을 만든다 (글자만 새로 그림, 게임 그림 사용 안 함).

사용: python scripts/build_warning.py [출력 폴더=Assets/data]  → warning_ko.png (1228x772)
원본(UI_warning)과 같은 크기·배치: 검은 바탕, 가운데 노란 제목, 왼쪽 정렬 흰 본문.
게임은 이 그림을 100 px/unit, 원래 그림과 같은 크기로 보여 준다.
글꼴: 맑은 고딕 Bold (패치 본문 글꼴과 같음). PNG만 배포하고 폰트는 배포하지 않는다.
"""
import os
import sys

from PIL import Image, ImageDraw, ImageFont

W, H = 1228, 772
BG = (0, 0, 0, 255)
TITLE_COLOR = (248, 198, 0, 255)
BODY_COLOR = (255, 255, 255, 255)
FONT = r"C:\Windows\Fonts\malgunbd.ttf"

TITLE = "주의"
BODY = [
    "게임 소프트웨어를 권리자의 허락 없이 인터넷을 통해 전송·배포하는 행위,",
    "또는 불법으로 전송된 것임을 알면서 다운로드하는 행위는",
    "법률로 엄격히 금지되어 있습니다.",
    "여러분의 이해와 협조를 부탁드립니다.",
]

LEFT = 80
MAX_W = W - LEFT * 2
TITLE_CENTER_Y = 256
BODY_TOP = 346  # 첫 줄 가운데
LINE_PITCH = 57


def main():
    out_dir = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "data")
    os.makedirs(out_dir, exist_ok=True)
    im = Image.new("RGBA", (W, H), BG)
    d = ImageDraw.Draw(im)

    title_font = ImageFont.truetype(FONT, 44)
    d.text((W // 2, TITLE_CENTER_Y), TITLE, font=title_font, fill=TITLE_COLOR, anchor="mm")

    # 가장 긴 줄이 원본 본문 폭 안에 들어가는 가장 큰 크기 (최대 30)
    size = 30
    while size > 18:
        f = ImageFont.truetype(FONT, size)
        if max(d.textlength(line, font=f) for line in BODY) <= MAX_W:
            break
        size -= 1
    body_font = ImageFont.truetype(FONT, size)
    for i, line in enumerate(BODY):
        d.text((LEFT, BODY_TOP + i * LINE_PITCH), line, font=body_font, fill=BODY_COLOR, anchor="lm")

    path = os.path.join(out_dir, "warning_ko.png")
    im.save(path, optimize=True)
    print("저장:", os.path.normpath(path), im.size, "본문 글자 크기", size)


if __name__ == "__main__":
    main()
