using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace paint_mouse_event
{
    public partial class Form1 : Form
    {
        private Bitmap canvas;      // Зураг хадгалах санах ойн цаас
        private Graphics g;         // Зурах хэрэгсэл
        private Pen p;              // Үзэг
        private Pen eraser;         // Баллуур
        private bool draw;          // Хулганы товч дарагдсан эсэх
        private bool isErasing;     // Арилгаж байгаа эсэх
        private Point prevPoint;    // Өмнөх цэгийн координат

        public Form1()
        {
            InitializeComponent();
            this.DoubleBuffered = true; // Дэлгэц анивчихаас сэргийлнэ
            this.Paint += Form1_Paint;
            this.Resize += Form1_Resize;
            this.FormClosing += Form1_FormClosing;
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            InitCanvas(this.ClientSize.Width, this.ClientSize.Height);

            p = new Pen(Color.Black, 2)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round
            };

            eraser = new Pen(this.BackColor, 15)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round
            };

            draw = false;
            isErasing = false;
            this.Cursor = Cursors.Cross;
            UpdateTitle(0, 0);
        }

        private void InitCanvas(int width, int height)
        {
            if (width <= 0 || height <= 0) return;

            Bitmap newCanvas = new Bitmap(width, height);
            using (Graphics newG = Graphics.FromImage(newCanvas))
            {
                newG.Clear(this.BackColor);
                if (canvas != null)
                {
                    newG.DrawImageUnscaled(canvas, 0, 0);
                }
            }

            g?.Dispose();
            canvas?.Dispose();

            canvas = newCanvas;
            g = Graphics.FromImage(canvas);
            g.SmoothingMode = SmoothingMode.AntiAlias;
        }

        private void Form1_Resize(object sender, EventArgs e)
        {
            if (this.WindowState != FormWindowState.Minimized)
            {
                InitCanvas(this.ClientSize.Width, this.ClientSize.Height);
                this.Invalidate();
            }
        }

        private void Form1_Paint(object sender, PaintEventArgs e)
        {
            if (canvas != null)
            {
                e.Graphics.DrawImageUnscaled(canvas, 0, 0);
            }
        }

        private void UpdateTitle(int x, int y)
        {
            string mode = draw ? (isErasing ? "Арилгаж байна..." : "Зурж байна...") : "Бэлэн";
            this.Text = $"Paint [{mode}] | Координат: ({x}, {y}) | Өнгө: {p.Color.Name} | Хэмжээ: {p.Width}px";
        }

        private void Form1_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left || e.Button == MouseButtons.Right)
            {
                draw = true;
                isErasing = (e.Button == MouseButtons.Right);
                prevPoint = e.Location;

                // Нэг товшиход цэг тавигдах боломжтой болгоно
                Pen activePen = isErasing ? eraser : p;
                using (Brush b = new SolidBrush(activePen.Color))
                {
                    float r = activePen.Width / 2f;
                    g.FillEllipse(b, e.X - r, e.Y - r, activePen.Width, activePen.Width);
                }
                this.Invalidate();
                UpdateTitle(e.X, e.Y);
            }
        }

        private void Form1_MouseMove(object sender, MouseEventArgs e)
        {
            UpdateTitle(e.X, e.Y);
            if (draw)
            {
                Pen activePen = isErasing ? eraser : p;
                g.DrawLine(activePen, prevPoint, e.Location);
                prevPoint = e.Location;
                this.Invalidate();
            }
        }

        private void Form1_MouseUp(object sender, MouseEventArgs e)
        {
            draw = false;
            isErasing = false;
            UpdateTitle(e.X, e.Y);
        }

        private void colorToolStripMenuItem1_Click(object sender, EventArgs e)
        {
            if (colorDialog1.ShowDialog() == DialogResult.OK)
            {
                p.Color = colorDialog1.Color;
                UpdateTitle(prevPoint.X, prevPoint.Y);
            }
        }

        private void numericUpDown1_ValueChanged(object sender, EventArgs e)
        {
            float size = (float)numericUpDown1.Value;
            p.Width = size;
            eraser.Width = Math.Max(10f, size * 3f); // Баллуурын хэмжээ дагаж томорно
            UpdateTitle(prevPoint.X, prevPoint.Y);
        }

        private void button1_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void button2_Click(object sender, EventArgs e)
        {
            var result = MessageBox.Show(
                "Зурсан бүх зүйлийг арилгах уу?",
                "Цэвэрлэх",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                g.Clear(this.BackColor);
                this.Invalidate();
            }
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            p?.Dispose();
            eraser?.Dispose();
            g?.Dispose();
            canvas?.Dispose();
        }

        private void toolStrip1_ItemClicked(object sender, ToolStripItemClickedEventArgs e)
        {
        }

        private void colorToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (colorDialog1.ShowDialog() == DialogResult.OK)
            {
                p.Color = colorDialog1.Color;
                UpdateTitle(prevPoint.X, prevPoint.Y);
            }
        }

        private void label1_Click(object sender, EventArgs e) { }

        private void button2_Click_1(object sender, EventArgs e) { }
    }
}