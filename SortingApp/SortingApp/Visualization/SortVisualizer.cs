using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace SortingApp.Visualization
{
    public class SortVisualizer
    {
        private readonly Panel _panel;

        public SortVisualizer(Panel panel)
        {
            _panel = panel;
        }

        public void Clear()
        {
            ClearPanel();
        }

        // === ФИНАЛЬНЫЕ ДИАГРАММЫ (без анимации) ===
        public void DrawMultiple(
            List<List<double>> datasets,
            List<string> names,
            List<Color> colors = null)
        {
            ClearPanel();
            _panel.AutoScroll = true;

            if (datasets == null || datasets.Count == 0)
                return;

            int blockHeight = _panel.ClientSize.Height / datasets.Count;
            if (blockHeight < 60) blockHeight = 60;

            for (int i = 0; i < datasets.Count; i++)
            {
                var picture = CreatePicture(blockHeight, i * blockHeight, true);

                var color = colors != null && i < colors.Count
                    ? colors[i]
                    : ColorPalette.Get(i);

                string title = names != null && i < names.Count ? names[i] : "";
                picture.Image = RenderBitmap(picture.Size, datasets[i], color, title);
                _panel.Controls.Add(picture);
            }
        }

        // === ОДИНОЧНАЯ ДИАГРАММА ===
        public void DrawSingle(
            List<double> data,
            Color color,
            string title = null)
        {
            ClearPanel();
            _panel.AutoScroll = false;

            var picture = CreatePicture(
                Math.Max(60, _panel.ClientSize.Height - 5), 0, false);
            picture.Image = RenderBitmap(
                picture.Size, data, color, title ?? "");
            _panel.Controls.Add(picture);
        }

        // === ПАРАЛЛЕЛЬНАЯ АНИМАЦИЯ (все алгоритмы одновременно) ===
        public void DrawAnimationFrame(
            List<List<double>> currentFrames,
            List<string> names,
            List<int> frameIndices,
            List<int> totalFrames,
            List<Color> colors,
            List<bool> finished)
        {
            ClearPanel();
            _panel.AutoScroll = false;

            if (currentFrames == null || currentFrames.Count == 0)
                return;

            int n = currentFrames.Count;
            int blockHeight = _panel.ClientSize.Height / n;
            if (blockHeight < 50) blockHeight = 50;

            for (int i = 0; i < n; i++)
            {
                var picture = CreatePicture(blockHeight, i * blockHeight, true);

                var color = colors != null && i < colors.Count
                    ? colors[i]
                    : ColorPalette.Get(i);

                string title = finished != null && i < finished.Count && finished[i]
                    ? GetName(names, i) + " — финал ✅"
                    : GetName(names, i) + " — кадр " +
                      (frameIndices != null && i < frameIndices.Count
                          ? frameIndices[i] + 1
                          : 0) + "/" +
                      (totalFrames != null && i < totalFrames.Count
                          ? totalFrames[i]
                          : 0);

                picture.Image = RenderBitmap(
                    picture.Size, currentFrames[i], color, title);
                _panel.Controls.Add(picture);
            }
        }

        private static string GetName(List<string> names, int index)
        {
            return names != null && index < names.Count ? names[index] : "Алгоритм";
        }

        private PictureBox CreatePicture(int height, int top, bool border)
        {
            int width = Math.Max(120, _panel.ClientSize.Width - 5);

            return new PictureBox
            {
                Width = width,
                Height = Math.Max(40, height),
                Top = top,
                Left = 0,
                BackColor = Color.White,
                BorderStyle = border
                    ? BorderStyle.FixedSingle
                    : BorderStyle.None
            };
        }

        private Bitmap RenderBitmap(
            Size size, List<double> data, Color color, string name)
        {
            var bmp = new Bitmap(
                Math.Max(1, size.Width), Math.Max(1, size.Height));

            using (var g = Graphics.FromImage(bmp))
            {
                DrawDataset(g, data, color, name);
            }

            return bmp;
        }

        private void ClearPanel()
        {
            foreach (Control control in _panel.Controls)
            {
                var picture = control as PictureBox;
                if (picture == null) continue;

                // Сначала отсоединяем изображение от PictureBox, иначе
                // Controls.Clear() попытается освободить его второй раз
                // и выбросит ArgumentException.
                Image image = picture.Image;
                picture.Image = null;

                if (image != null)
                    image.Dispose();
            }

            _panel.Controls.Clear();
        }

        private void DrawDataset(
            Graphics g,
            List<double> data,
            Color color,
            string name)
        {
            int width = (int)g.VisibleClipBounds.Width;
            int height = (int)g.VisibleClipBounds.Height;

            g.Clear(Color.White);

            if (data == null || data.Count == 0) return;

            // Если элементов больше, чем пикселей — равномерно прореживаем,
            // чтобы были видны все значения, а не только первые `width`.
            List<double> values = Downsample(data, Math.Max(1, width));

            double min = values[0];
            double max = values[0];
            foreach (var v in values)
            {
                if (v < min) min = v;
                if (v > max) max = v;
            }

            double range = max - min;
            float usableHeight = Math.Max(1f, height - 25f);

            int baseline = Math.Max(0, height - 18);
            g.DrawLine(Pens.LightGray, 0, baseline, width, baseline);

            float barWidth = (float)width / values.Count;
            if (barWidth < 1f) barWidth = 1f;

            using (var brush = new SolidBrush(color))
            {
                for (int i = 0; i < values.Count; i++)
                {
                    // Все значения равны — показываем одинаковые столбики,
                    // а не пустую область.
                    float barHeight = range < 0.000000001
                        ? usableHeight * 0.6f
                        : (float)((values[i] - min) / range * usableHeight);

                    if (barHeight < 1f) barHeight = 1f;

                    g.FillRectangle(
                        brush,
                        i * barWidth,
                        baseline - barHeight,
                        Math.Max(1f, barWidth - 0.5f),
                        barHeight);
                }
            }

            if (!string.IsNullOrEmpty(name))
            {
                using (var font = new Font("Segoe UI", 9, FontStyle.Bold))
                using (var textBrush = new SolidBrush(Color.Black))
                {
                    g.DrawString(name, font, textBrush, 5, 3);
                }
            }
        }

        private static List<double> Downsample(List<double> data, int maxPoints)
        {
            if (data.Count <= maxPoints || maxPoints < 2)
                return new List<double>(data);

            var result = new List<double>(maxPoints);
            for (int i = 0; i < maxPoints; i++)
            {
                int index = (int)Math.Round(
                    (double)i * (data.Count - 1) / (maxPoints - 1));
                if (index < 0) index = 0;
                if (index >= data.Count) index = data.Count - 1;
                result.Add(data[index]);
            }

            return result;
        }
    }
}
