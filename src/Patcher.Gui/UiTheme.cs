using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace KoiKoiKR.Patcher.Gui
{
    // 드림클럽 제로 한글패치의 화면 부품을 가져와 색만 벚꽃 분홍으로 바꿨다.
    // 진한 자주색 바탕 + 크림색 카드 + 분홍 테두리 + 분홍 그라데이션 버튼.
    internal static class UiTheme
    {
        public static readonly Color PageBackground = Color.FromArgb(70, 28, 64);
        public static readonly Color TopBarBackground = Color.FromArgb(255, 255, 255);
        public static readonly Color TopBarLine = Color.FromArgb(240, 128, 170);
        public static readonly Color CardBackground = Color.FromArgb(255, 248, 246);
        public static readonly Color CardBorder = Color.FromArgb(240, 150, 186);
        public static readonly Color CardShadow = Color.FromArgb(196, 82, 134);
        public static readonly Color Divider = Color.FromArgb(246, 208, 222);
        public static readonly Color Text = Color.FromArgb(62, 30, 46);
        public static readonly Color SubText = Color.FromArgb(142, 106, 122);
        public static readonly Color Heading = Color.FromArgb(124, 40, 84);
        public static readonly Color Brand = Color.FromArgb(214, 48, 118);
        public static readonly Color PillStripeA = Color.FromArgb(240, 128, 170);
        public static readonly Color PillStripeB = Color.FromArgb(247, 158, 192);
        public static readonly Color PillTextShadow = Color.FromArgb(168, 48, 100);
        public static readonly Color ButtonTop = Color.FromArgb(255, 132, 176);
        public static readonly Color ButtonBottom = Color.FromArgb(214, 48, 118);
        public static readonly Color ButtonShadow = Color.FromArgb(150, 26, 82);
        public static readonly Color SubButtonTop = Color.FromArgb(255, 226, 236);
        public static readonly Color SubButtonBottom = Color.FromArgb(244, 168, 198);
        public static readonly Color SubButtonShadow = Color.FromArgb(196, 110, 150);
        public static readonly Color ProgressTop = Color.FromArgb(255, 140, 182);
        public static readonly Color ProgressBottom = Color.FromArgb(226, 62, 128);
        public static readonly Color DropZoneFill = Color.FromArgb(255, 236, 242);
        public static readonly Color Ready = Color.FromArgb(40, 132, 70);
        public static readonly Color Warning = Color.FromArgb(196, 110, 0);
        public static readonly Color Missing = Color.FromArgb(206, 30, 90);

        public static Font TitleFont(float size)
        {
            return new Font("Malgun Gothic", size, FontStyle.Bold, GraphicsUnit.Point);
        }

        public static GraphicsPath RoundedRectangle(RectangleF bounds, float radius)
        {
            float diameter = Math.Min(radius * 2F, Math.Min(bounds.Width, bounds.Height));
            GraphicsPath path = new GraphicsPath();
            if (diameter <= 0F)
            {
                path.AddRectangle(bounds);
                return path;
            }

            path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180F, 90F);
            path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270F, 90F);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0F, 90F);
            path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90F, 90F);
            path.CloseFigure();
            return path;
        }

        public static void PrepareGraphics(Graphics graphics)
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
        }

        public static Color Mix(Color from, Color to, float amount)
        {
            return Color.FromArgb(
                (int)(from.R + (to.R - from.R) * amount),
                (int)(from.G + (to.G - from.G) * amount),
                (int)(from.B + (to.B - from.B) * amount));
        }

        // 제목 옆의 벚꽃: 끝이 살짝 갈라진 꽃잎 다섯 장 + 가운데 수술.
        public static void DrawBlossom(Graphics graphics, RectangleF bounds)
        {
            PointF center = new PointF(bounds.Left + bounds.Width / 2F, bounds.Top + bounds.Height / 2F);
            float r = Math.Min(bounds.Width, bounds.Height) / 2F;
            using (GraphicsPath flower = new GraphicsPath())
            {
                for (int i = 0; i < 5; i++)
                {
                    float angle = -90F + i * 72F;
                    using (GraphicsPath petal = Petal(r))
                    using (Matrix m = new Matrix())
                    {
                        m.Translate(center.X, center.Y);
                        m.Rotate(angle + 90F);
                        petal.Transform(m);
                        flower.AddPath(petal, false);
                    }
                }

                using (Pen rim = new Pen(Color.White, Math.Max(2F, r * 0.14F)))
                {
                    rim.LineJoin = LineJoin.Round;
                    graphics.DrawPath(rim, flower);
                }
                using (PathGradientBrush fill = new PathGradientBrush(new[]
                {
                    new PointF(center.X - r, center.Y - r), new PointF(center.X + r, center.Y - r),
                    new PointF(center.X + r, center.Y + r), new PointF(center.X - r, center.Y + r)
                }))
                {
                    fill.CenterPoint = center;
                    fill.CenterColor = Color.FromArgb(255, 238, 244);
                    fill.SurroundColors = new[] { Color.FromArgb(240, 110, 160) };
                    graphics.FillPath(fill, flower);
                }
                using (Pen line = new Pen(Color.FromArgb(214, 70, 128), 1F))
                {
                    line.LineJoin = LineJoin.Round;
                    graphics.DrawPath(line, flower);
                }
            }

            float dot = Math.Max(2F, r * 0.13F);
            using (SolidBrush stamen = new SolidBrush(Color.FromArgb(214, 60, 120)))
            {
                for (int i = 0; i < 5; i++)
                {
                    double a = (-90 + 36 + i * 72) * Math.PI / 180;
                    float x = center.X + (float)Math.Cos(a) * r * 0.28F;
                    float y = center.Y + (float)Math.Sin(a) * r * 0.28F;
                    graphics.FillEllipse(stamen, x - dot / 2F, y - dot / 2F, dot, dot);
                }
            }
            using (SolidBrush core = new SolidBrush(Color.FromArgb(255, 214, 90)))
            {
                graphics.FillEllipse(core, center.X - dot, center.Y - dot, dot * 2F, dot * 2F);
            }
        }

        // 원점에서 위(-Y)로 뻗는 꽃잎 하나. 끝이 V자로 갈라져 있다.
        private static GraphicsPath Petal(float r)
        {
            float w = r * 0.42F;
            GraphicsPath p = new GraphicsPath();
            p.AddBezier(0F, -r * 0.12F, -w * 1.2F, -r * 0.35F, -w * 1.15F, -r * 0.92F, -w * 0.35F, -r);
            p.AddLine(-w * 0.35F, -r, 0F, -r * 0.84F);
            p.AddLine(0F, -r * 0.84F, w * 0.35F, -r);
            p.AddBezier(w * 0.35F, -r, w * 1.15F, -r * 0.92F, w * 1.2F, -r * 0.35F, 0F, -r * 0.12F);
            p.CloseFigure();
            return p;
        }

        public static void DrawOutlinedString(Graphics graphics, string text, Font font, Color fill, Color outline, RectangleF bounds, StringFormat format, float thickness)
        {
            using (SolidBrush outlineBrush = new SolidBrush(outline))
            {
                for (int index = 0; index < 8; index++)
                {
                    double angle = index * Math.PI / 4;
                    RectangleF shifted = bounds;
                    shifted.Offset((float)(Math.Cos(angle) * thickness), (float)(Math.Sin(angle) * thickness));
                    graphics.DrawString(text, font, outlineBrush, shifted, format);
                }
            }
            using (SolidBrush fillBrush = new SolidBrush(fill))
            {
                graphics.DrawString(text, font, fillBrush, bounds, format);
            }
        }

        internal static StringFormat CreateCenteredFormat()
        {
            StringFormat format = new StringFormat();
            format.Alignment = StringAlignment.Center;
            format.LineAlignment = StringAlignment.Center;
            format.Trimming = StringTrimming.EllipsisCharacter;
            format.FormatFlags = StringFormatFlags.NoWrap;
            return format;
        }
    }

    // 크림색 바탕 + 분홍 테두리 + 아래 그림자가 있는 둥근 카드.
    internal sealed class CardPanel : Panel
    {
        private const float Radius = 12F;
        private const float BorderWidth = 3F;
        private const int ShadowDepth = 4;

        public CardPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            BackColor = UiTheme.CardBackground;
            Padding = new Padding(16, 14, 16, 16 + ShadowDepth);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Color outside = Parent != null ? Parent.BackColor : UiTheme.PageBackground;
            e.Graphics.Clear(outside);
            UiTheme.PrepareGraphics(e.Graphics);

            float half = BorderWidth / 2F;
            RectangleF card = new RectangleF(half, half, Width - BorderWidth - 1F, Height - BorderWidth - 1F - ShadowDepth);
            RectangleF shadow = card;
            shadow.Offset(0F, ShadowDepth);

            using (GraphicsPath shadowPath = UiTheme.RoundedRectangle(shadow, Radius))
            using (SolidBrush shadowBrush = new SolidBrush(UiTheme.CardShadow))
            {
                e.Graphics.FillPath(shadowBrush, shadowPath);
            }

            using (GraphicsPath cardPath = UiTheme.RoundedRectangle(card, Radius))
            using (SolidBrush fill = new SolidBrush(UiTheme.CardBackground))
            using (Pen border = new Pen(UiTheme.CardBorder, BorderWidth))
            {
                e.Graphics.FillPath(fill, cardPath);
                e.Graphics.DrawPath(border, cardPath);
            }
        }
    }

    // 위쪽 막대 왼쪽의 벚꽃 + 제목 + 버전.
    internal sealed class BrandTitle : Control
    {
        private readonly Font versionFont;

        public BrandTitle(string title, string version)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Text = title;
            Version = version;
            Font = UiTheme.TitleFont(16F);
            versionFont = UiTheme.TitleFont(10F);
            ForeColor = UiTheme.Brand;
        }

        public string Version { get; private set; }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                versionFont.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            UiTheme.PrepareGraphics(e.Graphics);

            const float flowerSize = 34F;
            UiTheme.DrawBlossom(e.Graphics, new RectangleF(2F, (Height - flowerSize) / 2F, flowerSize, flowerSize));
            float x = flowerSize + 12F;

            SizeF titleSize = e.Graphics.MeasureString(Text, Font);
            float titleTop = (Height - titleSize.Height) / 2F;
            using (SolidBrush titleBrush = new SolidBrush(ForeColor))
            {
                e.Graphics.DrawString(Text, Font, titleBrush, x, titleTop);
            }

            if (!String.IsNullOrEmpty(Version))
            {
                SizeF versionSize = e.Graphics.MeasureString(Version, versionFont);
                float versionTop = titleTop + titleSize.Height - versionSize.Height - 3F;
                using (SolidBrush versionBrush = new SolidBrush(UiTheme.Heading))
                {
                    e.Graphics.DrawString(Version, versionFont, versionBrush, x + titleSize.Width + 2F, versionTop);
                }
            }
        }
    }

    // 옵션 카드 안의 소제목. 첫 소제목이 아니면 위에 구분선을 긋는다.
    internal sealed class SectionLabel : Control
    {
        public const int DividerSpace = 14;

        public SectionLabel(string text, bool drawDivider)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Text = text;
            DrawDivider = drawDivider;
            Font = UiTheme.TitleFont(10.5F);
            ForeColor = UiTheme.Heading;
            BackColor = UiTheme.CardBackground;
        }

        public bool DrawDivider { get; private set; }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            UiTheme.PrepareGraphics(e.Graphics);

            float textTop = 0F;
            if (DrawDivider)
            {
                float lineY = DividerSpace / 2F;
                using (Pen divider = new Pen(UiTheme.Divider, 2F))
                {
                    e.Graphics.DrawLine(divider, 0F, lineY, Width, lineY);
                }
                textTop = DividerSpace;
            }

            RectangleF textBounds = new RectangleF(0F, textTop, Width, Height - textTop);
            using (StringFormat format = UiTheme.CreateCenteredFormat())
            using (SolidBrush brush = new SolidBrush(ForeColor))
            {
                format.Alignment = StringAlignment.Near;
                e.Graphics.DrawString(Text, Font, brush, textBounds, format);
            }
        }
    }

    // 카드 머리에 붙는 띠 제목 (분홍 세로 줄무늬 + 흰 테두리).
    internal sealed class PillLabel : Control
    {
        private const float StripeWidth = 7F;

        public PillLabel(string text)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Text = text;
            Font = UiTheme.TitleFont(11.5F);
            ForeColor = Color.White;
            BackColor = UiTheme.CardBackground;
            Height = 34;
            Dock = DockStyle.Top;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            UiTheme.PrepareGraphics(e.Graphics);

            RectangleF bounds = new RectangleF(1F, 1F, Width - 3F, Height - 3F);
            using (GraphicsPath path = UiTheme.RoundedRectangle(bounds, 5F))
            {
                using (SolidBrush baseBrush = new SolidBrush(UiTheme.PillStripeA))
                {
                    e.Graphics.FillPath(baseBrush, path);
                }

                Region oldClip = e.Graphics.Clip;
                e.Graphics.SetClip(path);
                using (SolidBrush stripeBrush = new SolidBrush(UiTheme.PillStripeB))
                {
                    for (float x = bounds.Left + StripeWidth; x < bounds.Right; x += StripeWidth * 2F)
                    {
                        e.Graphics.FillRectangle(stripeBrush, x, bounds.Top, StripeWidth, bounds.Height);
                    }
                }
                e.Graphics.Clip = oldClip;

                using (Pen border = new Pen(Color.White, 2F))
                {
                    e.Graphics.DrawPath(border, path);
                }
            }

            // 연분홍 줄무늬 위에서도 읽히도록 흰 글자에 진분홍 외곽선을 두른다.
            using (StringFormat format = UiTheme.CreateCenteredFormat())
            {
                UiTheme.DrawOutlinedString(e.Graphics, Text, Font, ForeColor, UiTheme.PillTextShadow, bounds, format, 1.3F);
            }
        }
    }

    // 아래에 진한 받침이 있는 둥근 그라데이션 버튼. 누르면 받침 쪽으로 내려간다.
    internal sealed class ThemedButton : Control
    {
        private bool hovering;
        private bool pressing;

        public ThemedButton(string text, float fontSize)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.Selectable, true);
            Text = text;
            Font = UiTheme.TitleFont(fontSize);
            ForeColor = Color.White;
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        // true면 연분홍 보조 버튼, false면 진분홍 주 버튼.
        public bool Secondary { get; set; }

        protected override void OnMouseEnter(EventArgs e)
        {
            hovering = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hovering = false;
            pressing = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                pressing = true;
                Focus();
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            pressing = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            if (Enabled && (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space))
            {
                OnClick(EventArgs.Empty);
            }
            base.OnKeyUp(e);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            Invalidate();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            Invalidate();
            base.OnLostFocus(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Color outside = Parent != null ? Parent.BackColor : UiTheme.PageBackground;
            e.Graphics.Clear(outside);
            UiTheme.PrepareGraphics(e.Graphics);

            const float shadowDepth = 4F;
            float pressOffset = pressing && Enabled ? 2F : 0F;
            RectangleF body = new RectangleF(1.5F, 1.5F + pressOffset, Width - 4F, Height - 4F - shadowDepth);
            float radius = Math.Min(12F, body.Height / 3F);

            Color top = Secondary ? UiTheme.SubButtonTop : UiTheme.ButtonTop;
            Color bottom = Secondary ? UiTheme.SubButtonBottom : UiTheme.ButtonBottom;
            Color shadowColor = Secondary ? UiTheme.SubButtonShadow : UiTheme.ButtonShadow;
            if (!Enabled)
            {
                top = Color.FromArgb(214, 200, 206);
                bottom = Color.FromArgb(178, 162, 170);
                shadowColor = Color.FromArgb(128, 112, 120);
            }
            else if (hovering)
            {
                top = UiTheme.Mix(top, Color.White, 0.12F);
                bottom = UiTheme.Mix(bottom, Color.White, 0.12F);
            }

            RectangleF shadow = body;
            shadow.Offset(0F, shadowDepth - pressOffset);
            using (GraphicsPath shadowPath = UiTheme.RoundedRectangle(shadow, radius))
            using (SolidBrush shadowBrush = new SolidBrush(shadowColor))
            {
                e.Graphics.FillPath(shadowBrush, shadowPath);
            }

            using (GraphicsPath path = UiTheme.RoundedRectangle(body, radius))
            {
                using (LinearGradientBrush brush = new LinearGradientBrush(body, top, bottom, LinearGradientMode.Vertical))
                {
                    e.Graphics.FillPath(brush, path);
                }
                using (Pen border = new Pen(Color.White, Focused && Enabled ? 3.5F : 2.5F))
                {
                    e.Graphics.DrawPath(border, path);
                }
            }

            RectangleF textBounds = new RectangleF(body.Left + 6F, body.Top + 1F, body.Width - 12F, body.Height);
            using (StringFormat format = UiTheme.CreateCenteredFormat())
            {
                if (!Enabled)
                {
                    using (SolidBrush textBrush = new SolidBrush(Color.FromArgb(250, 245, 247)))
                    {
                        e.Graphics.DrawString(Text, Font, textBrush, textBounds, format);
                    }
                }
                else if (Secondary)
                {
                    using (SolidBrush textBrush = new SolidBrush(UiTheme.Heading))
                    {
                        e.Graphics.DrawString(Text, Font, textBrush, textBounds, format);
                    }
                }
                else
                {
                    UiTheme.DrawOutlinedString(e.Graphics, Text, Font, Color.White, Color.FromArgb(140, 20, 72), textBounds, format, 1.2F);
                }
            }
        }
    }

    // 분홍으로 차오르는 둥근 진행 막대.
    internal sealed class ThemedProgressBar : Control
    {
        private int minimum;
        private int maximum = 100;
        private int value;

        public ThemedProgressBar()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        }

        public int Minimum
        {
            get { return minimum; }
            set { minimum = value; Invalidate(); }
        }

        public int Maximum
        {
            get { return maximum; }
            set { maximum = value; Invalidate(); }
        }

        public int Value
        {
            get { return value; }
            set
            {
                this.value = Math.Max(minimum, Math.Min(maximum, value));
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Color outside = Parent != null ? Parent.BackColor : UiTheme.PageBackground;
            e.Graphics.Clear(outside);
            UiTheme.PrepareGraphics(e.Graphics);

            RectangleF track = new RectangleF(1F, 3F, Width - 3F, Height - 7F);
            float radius = track.Height / 2F;
            using (GraphicsPath trackPath = UiTheme.RoundedRectangle(track, radius))
            using (SolidBrush trackBrush = new SolidBrush(UiTheme.CardBackground))
            {
                e.Graphics.FillPath(trackBrush, trackPath);
            }

            int range = Math.Max(1, maximum - minimum);
            float ratio = (value - minimum) / (float)range;
            if (ratio > 0F)
            {
                RectangleF fill = RectangleF.Inflate(track, -3F, -3F);
                fill.Width = Math.Max(fill.Height, fill.Width * ratio);
                using (GraphicsPath fillPath = UiTheme.RoundedRectangle(fill, fill.Height / 2F))
                using (LinearGradientBrush fillBrush = new LinearGradientBrush(fill, UiTheme.ProgressTop, UiTheme.ProgressBottom, LinearGradientMode.Vertical))
                {
                    e.Graphics.FillPath(fillBrush, fillPath);
                }
            }

            using (GraphicsPath borderPath = UiTheme.RoundedRectangle(track, radius))
            using (Pen border = new Pen(UiTheme.CardBorder, 2F))
            {
                e.Graphics.DrawPath(border, borderPath);
            }
        }
    }

    // 폴더를 끌어다 놓는 점선 영역.
    internal sealed class DropZone : Control
    {
        private readonly Font hintFont;

        public DropZone(string title, string hint)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Text = title;
            Hint = hint;
            Font = UiTheme.TitleFont(12.5F);
            hintFont = new Font("Malgun Gothic", 9F, FontStyle.Regular, GraphicsUnit.Point);
            BackColor = UiTheme.CardBackground;
            Cursor = Cursors.Hand;
        }

        public string Hint { get; private set; }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                hintFont.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            UiTheme.PrepareGraphics(e.Graphics);

            RectangleF zone = new RectangleF(1F, 1F, Width - 3F, Height - 3F);
            using (GraphicsPath path = UiTheme.RoundedRectangle(zone, 10F))
            using (SolidBrush fill = new SolidBrush(UiTheme.DropZoneFill))
            using (Pen border = new Pen(UiTheme.TopBarLine, 2F))
            {
                border.DashStyle = DashStyle.Dash;
                e.Graphics.FillPath(fill, path);
                e.Graphics.DrawPath(border, path);
            }

            const float gap = 8F;
            float titleHeight = e.Graphics.MeasureString(Text, Font).Height;
            float hintHeight = e.Graphics.MeasureString(Hint, hintFont).Height;
            float top = zone.Top + (zone.Height - titleHeight - gap - hintHeight) / 2F;
            RectangleF titleBounds = new RectangleF(zone.Left + 8F, top, zone.Width - 16F, titleHeight);
            RectangleF hintBounds = new RectangleF(zone.Left + 8F, top + titleHeight + gap, zone.Width - 16F, hintHeight);
            using (StringFormat format = UiTheme.CreateCenteredFormat())
            using (SolidBrush titleBrush = new SolidBrush(UiTheme.Heading))
            using (SolidBrush hintBrush = new SolidBrush(UiTheme.SubText))
            {
                e.Graphics.DrawString(Text, Font, titleBrush, titleBounds, format);
                e.Graphics.DrawString(Hint, hintFont, hintBrush, hintBounds, format);
            }
        }
    }
}
