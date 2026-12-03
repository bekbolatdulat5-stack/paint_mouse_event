using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace paint_mouse_event
{
    public partial class Form1 : Form
    {
        private enum DrawTool
        {
            Freehand,
            Line,
            Rectangle,
            Ellipse
        }

        private Bitmap canvas;
        private Graphics g;
        private Pen p;
        private Pen eraser;
        private bool draw;
        private bool isErasing;
        private Point startPoint;
        private Point prevPoint;
        private Point currentPoint;
        private DrawTool currentTool = DrawTool.Freehand;
        private readonly Stack<Bitmap> undoStack = new Stack<Bitmap>();
        private const int MaxUndoSteps = 20;

        public Form1()
        {
            InitializeComponent();
            this.DoubleBuffered = true;
            this.KeyPreview = true;
            this.Paint += Form1_Paint;
            this.Resize += Form1_Resize;
            this.FormClosing += Form1_FormClosing;
            this.KeyDown += Form1_KeyDown;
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

        private void SaveUndoState()
        {
            if (canvas == null) return;

            if (undoStack.Count >= MaxUndoSteps)
            {
                var items = undoStack.ToArray();
                undoStack.Clear();
                for (int i = items.Length - 2; i >= 0; i--)
                {
                    undoStack.Push(items[i]);
                }
                items[items.Length - 1].Dispose();
            }

            undoStack.Push((Bitmap)canvas.Clone());
        }

        private void Undo()
        {
            if (undoStack.Count == 0) return;

            Bitmap previous = undoStack.Pop();
            g?.Dispose();
            canvas?.Dispose();

            canvas = previous;
            g = Graphics.FromImage(canvas);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            this.Invalidate();
        }

        private void SaveImage()
        {
            if (canvas == null) return;

            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Title = "Зураг хадгалах";
                sfd.Filter = "PNG зураг (*.png)|*.png|JPEG зураг (*.jpg)|*.jpg";
                sfd.FileName = $"zurag_{DateTime.Now:yyyyMMdd_HHmmss}.png";

                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    ImageFormat format = sfd.FilterIndex == 2 ? ImageFormat.Jpeg : ImageFormat.Png;
                    canvas.Save(sfd.FileName, format);
                    MessageBox.Show("Зураг амжилттай хадгалагдлаа.", "Хадгалах", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        private void Form1_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.Z)
            {
                Undo();
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.S)
            {
                SaveImage();
                e.Handled = true;
            }
            else if (!e.Control && !e.Alt)
            {
                switch (e.KeyCode)
                {
                    case Keys.D1:
                    case Keys.NumPad1:
                        currentTool = DrawTool.Freehand;
                        break;
                    case Keys.D2:
                    case Keys.NumPad2:
                        currentTool = DrawTool.Line;
                        break;
                    case Keys.D3:
                    case Keys.NumPad3:
                        currentTool = DrawTool.Rectangle;
                        break;
                    case Keys.D4:
                    case Keys.NumPad4:
                        currentTool = DrawTool.Ellipse;
                        break;
                }
                UpdateTitle(currentPoint.X, currentPoint.Y);
            }
        }

        private void Form1_Resize(object sender, EventArgs e)
        {
            if (this.WindowState != FormWindowState.Minimized)
            {
                InitCanvas(this.ClientSize.Width, this.ClientSize.Height);
                this.Invalidate();
            }
        }

        private Rectangle GetShapeBounds(Point p1, Point p2, bool constrainSquare)
        {
            int dx = p2.X - p1.X;
            int dy = p2.Y - p1.Y;

            if (constrainSquare)
            {
                int side = Math.Max(Math.Abs(dx), Math.Abs(dy));
                dx = dx < 0 ? -side : side;
                dy = dy < 0 ? -side : side;
            }

            int x = dx < 0 ? p1.X + dx : p1.X;
            int y = dy < 0 ? p1.Y + dy : p1.Y;
            return new Rectangle(x, y, Math.Abs(dx), Math.Abs(dy));
        }

        private Point GetConstrainedLineEnd(Point p1, Point p2, bool constrain)
        {
            if (!constrain) return p2;

            int dx = p2.X - p1.X;
            int dy = p2.Y - p1.Y;
            if (Math.Abs(dx) > Math.Abs(dy))
                return new Point(p2.X, p1.Y);
            else
                return new Point(p1.X, p2.Y);
        }

        private void DrawShapePreviewOrCommit(Graphics targetG, bool shiftPressed)
        {
            switch (currentTool)
            {
                case DrawTool.Line:
                    Point endPt = GetConstrainedLineEnd(startPoint, currentPoint, shiftPressed);
                    targetG.DrawLine(p, startPoint, endPt);
                    break;
                case DrawTool.Rectangle:
                    Rectangle rect = GetShapeBounds(startPoint, currentPoint, shiftPressed);
                    targetG.DrawRectangle(p, rect);
                    break;
                case DrawTool.Ellipse:
                    Rectangle ellipseRect = GetShapeBounds(startPoint, currentPoint, shiftPressed);
                    targetG.DrawEllipse(p, ellipseRect);
                    break;
            }
        }

        private void Form1_Paint(object sender, PaintEventArgs e)
        {
            if (canvas != null)
            {
                e.Graphics.DrawImageUnscaled(canvas, 0, 0);
            }

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            if (draw && !isErasing && currentTool != DrawTool.Freehand)
            {
                bool shift = (ModifierKeys & Keys.Shift) == Keys.Shift;
                DrawShapePreviewOrCommit(e.Graphics, shift);
            }

            if (isErasing && draw)
            {
                using (Pen outline = new Pen(Color.Gray, 1) { DashStyle = DashStyle.Dash })
                {
                    float r = eraser.Width / 2f;
                    e.Graphics.DrawEllipse(outline, currentPoint.X - r, currentPoint.Y - r, eraser.Width, eraser.Width);
                }
            }
        }

        private string GetToolName()
        {
            switch (currentTool)
            {
                case DrawTool.Line: return "Шулуун (2)";
                case DrawTool.Rectangle: return "Дөрвөлжин (3)";
                case DrawTool.Ellipse: return "Дугуй (4)";
                default: return "Үзэг (1)";
            }
        }

        private void UpdateTitle(int x, int y)
        {
            string mode = draw ? (isErasing ? "Арилгаж байна..." : "Зурж байна...") : GetToolName();
            this.Text = $"Paint [{mode}] | ({x}, {y}) | Өнгө: {p.Color.Name} | {p.Width}px | Ctrl+Z: Буцаах | Ctrl+S: Хадгалах";
        }

        private void Form1_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left || e.Button == MouseButtons.Right)
            {
                SaveUndoState();
                draw = true;
                isErasing = (e.Button == MouseButtons.Right);
                startPoint = e.Location;
                prevPoint = e.Location;
                currentPoint = e.Location;

                if (isErasing || currentTool == DrawTool.Freehand)
                {
                    Pen activePen = isErasing ? eraser : p;
                    using (Brush b = new SolidBrush(activePen.Color))
                    {
                        float r = activePen.Width / 2f;
                        g.FillEllipse(b, e.X - r, e.Y - r, activePen.Width, activePen.Width);
                    }
                }

                this.Invalidate();
                UpdateTitle(e.X, e.Y);
            }
        }

        private void Form1_MouseMove(object sender, MouseEventArgs e)
        {
            currentPoint = e.Location;
            UpdateTitle(e.X, e.Y);

            if (draw)
            {
                if (isErasing || currentTool == DrawTool.Freehand)
                {
                    Pen activePen = isErasing ? eraser : p;
                    g.DrawLine(activePen, prevPoint, e.Location);
                    prevPoint = e.Location;
                }
                this.Invalidate();
            }
        }

        private void Form1_MouseUp(object sender, MouseEventArgs e)
        {
            if (draw && !isErasing && currentTool != DrawTool.Freehand)
            {
                currentPoint = e.Location;
                bool shift = (ModifierKeys & Keys.Shift) == Keys.Shift;
                DrawShapePreviewOrCommit(g, shift);
            }

            draw = false;
            isErasing = false;
            this.Invalidate();
            UpdateTitle(e.X, e.Y);
        }

        private void colorToolStripMenuItem1_Click(object sender, EventArgs e)
        {
            if (colorDialog1.ShowDialog() == DialogResult.OK)
            {
                p.Color = colorDialog1.Color;
                UpdateTitle(currentPoint.X, currentPoint.Y);
            }
        }

        private void numericUpDown1_ValueChanged(object sender, EventArgs e)
        {
            float size = (float)numericUpDown1.Value;
            p.Width = size;
            eraser.Width = Math.Max(10f, size * 3f);
            UpdateTitle(currentPoint.X, currentPoint.Y);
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
                SaveUndoState();
                g.Clear(this.BackColor);
                this.Invalidate();
            }
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            while (undoStack.Count > 0)
            {
                undoStack.Pop().Dispose();
            }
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
                UpdateTitle(currentPoint.X, currentPoint.Y);
            }
        }

        private void label1_Click(object sender, EventArgs e) { }

        private void button2_Click_1(object sender, EventArgs e) { }
    }
}