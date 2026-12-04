using System.ComponentModel;

namespace ImageClassifier
{
    // Tüm kategorilerin olasılıklarını yatay çubuklar halinde çizen özel kontrol (Control sınıfından kalıtım)
    public class ScoreBarsControl : Control
    {
        private IReadOnlyList<ClassScore> _scores = Array.Empty<ClassScore>();

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color BarColor { get; set; } = Color.FromArgb(52, 152, 219);
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color TopBarColor { get; set; } = Color.FromArgb(39, 174, 96);
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color TrackColor { get; set; } = Color.FromArgb(232, 236, 241);
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int RowHeight { get; set; } = 30;

        public ScoreBarsControl()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
        }

        // Gösterilecek skorlar (büyükten küçüğe sıralı verilmeli); boş liste verilirse bilgi yazısı gösterilir
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IReadOnlyList<ClassScore> Scores
        {
            get => _scores;
            set
            {
                _scores = value ?? Array.Empty<ClassScore>();
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            if (_scores.Count == 0)
            {
                TextRenderer.DrawText(g, "Tahmin yapıldığında tüm kategorilerin\nolasılıkları burada görünür.", Font,
                    ClientRectangle, Color.Gray, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }

            int labelWidth = 92;
            int percentWidth = 58;
            int barLeft = labelWidth;
            int barWidth = Math.Max(10, Width - labelWidth - percentWidth - 4);

            for (int i = 0; i < _scores.Count; i++)
            {
                ClassScore score = _scores[i];
                int y = i * RowHeight;
                if (y + RowHeight > Height + RowHeight / 2)
                {
                    break;
                }

                Rectangle labelRect = new Rectangle(0, y, labelWidth - 6, RowHeight);
                using Font labelFont = new Font(Font, i == 0 ? FontStyle.Bold : FontStyle.Regular);
                TextRenderer.DrawText(g, score.Label, labelFont, labelRect, ForeColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

                Rectangle track = new Rectangle(barLeft, y + RowHeight / 2 - 7, barWidth, 14);
                using (SolidBrush trackBrush = new SolidBrush(TrackColor))
                {
                    g.FillRectangle(trackBrush, track);
                }

                int filled = (int)Math.Round(barWidth * Math.Clamp(score.Probability, 0f, 1f));
                if (filled > 0)
                {
                    using SolidBrush barBrush = new SolidBrush(i == 0 ? TopBarColor : BarColor);
                    g.FillRectangle(barBrush, new Rectangle(track.X, track.Y, filled, track.Height));
                }

                Rectangle percentRect = new Rectangle(barLeft + barWidth + 4, y, percentWidth, RowHeight);
                TextRenderer.DrawText(g, $"%{score.Probability * 100:0.0}", labelFont, percentRect, ForeColor,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
            }
        }
    }
}