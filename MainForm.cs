using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace FiqurRedaktoru;

public class MainForm : Form
{
    private enum DragMode
    {
        None,
        Draw,
        Move,
        Resize
    }

    private readonly List<Shape> shapes = new();
    private readonly Canvas canvas = new() { Dock = DockStyle.Fill };
    private readonly NumericUpDown thicknessInput = new() { Minimum = 1, Maximum = 20, Value = 3, Width = 50 };
    private readonly Button outlineButton = new() { Text = "Kontur rəngi", AutoSize = true };
    private readonly Button fillButton = new() { Text = "Doldurma rəngi", AutoSize = true };
    private readonly ToolStripStatusLabel statusLabel = new();
    private readonly List<RadioButton> toolButtons = new();

    private ShapeType? currentTool = ShapeType.Rectangle;
    private Shape? selected;
    private DragMode dragMode = DragMode.None;
    private Point anchor;
    private Point lastMouse;
    private Color outlineColor = Color.Black;
    private Color fillColor = Color.Transparent;

    public MainForm()
    {
        Text = "Fiqur Redaktoru";
        ClientSize = new Size(1000, 650);
        MinimumSize = new Size(700, 450);
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;

        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            Padding = new Padding(6),
            BackColor = Color.WhiteSmoke
        };

        AddToolButton(toolbar, "Seç", null);
        AddToolButton(toolbar, "Xətt", ShapeType.Line);
        AddToolButton(toolbar, "Düzbucaqlı", ShapeType.Rectangle);
        AddToolButton(toolbar, "Ellips", ShapeType.Ellipse);
        AddToolButton(toolbar, "Üçbucaq", ShapeType.Triangle);
        AddToolButton(toolbar, "Romb", ShapeType.Rhombus);
        AddToolButton(toolbar, "Ulduz", ShapeType.Star);

        outlineButton.Click += (_, _) => PickColor(outlineColor, SetOutlineColor);
        fillButton.Click += (_, _) => PickColor(fillColor, SetFillColor);
        toolbar.Controls.Add(outlineButton);
        toolbar.Controls.Add(fillButton);
        AddButton(toolbar, "Doldurmasız", () => SetFillColor(Color.Transparent));

        AddPalette(toolbar);

        toolbar.Controls.Add(new Label { Text = "Qalınlıq:", AutoSize = true, Margin = new Padding(8, 8, 0, 0) });
        thicknessInput.Margin = new Padding(3, 5, 3, 3);
        thicknessInput.ValueChanged += (_, _) =>
        {
            if (selected != null)
            {
                selected.Thickness = (int)thicknessInput.Value;
                canvas.Invalidate();
            }
        };
        toolbar.Controls.Add(thicknessInput);

        AddButton(toolbar, "Sil", DeleteSelected);
        AddButton(toolbar, "Hamısını təmizlə", ClearAll);
        AddButton(toolbar, "Yadda saxla", SaveImage);

        var statusStrip = new StatusStrip();
        statusStrip.Items.Add(statusLabel);

        canvas.MouseDown += Canvas_MouseDown;
        canvas.MouseMove += Canvas_MouseMove;
        canvas.MouseUp += Canvas_MouseUp;
        canvas.Paint += Canvas_Paint;
        KeyDown += MainForm_KeyDown;

        Controls.Add(canvas);
        Controls.Add(toolbar);
        Controls.Add(statusStrip);

        UpdateColorButtons();
        statusLabel.Text = "Fiqur seçin və siçanla çəkin";
    }

    private void AddToolButton(Control parent, string text, ShapeType? tool)
    {
        var button = new RadioButton
        {
            Text = text,
            Appearance = Appearance.Button,
            AutoSize = true,
            Checked = tool == currentTool
        };
        button.CheckedChanged += (_, _) =>
        {
            if (!button.Checked)
                return;

            currentTool = tool;
            if (tool != null)
            {
                selected = null;
                canvas.Invalidate();
            }
        };
        toolButtons.Add(button);
        parent.Controls.Add(button);
    }

    private static void AddButton(Control parent, string text, Action action)
    {
        var button = new Button { Text = text, AutoSize = true };
        button.Click += (_, _) => action();
        parent.Controls.Add(button);
    }

    private void AddPalette(Control parent)
    {
        Color[] colors =
        {
            Color.Black, Color.Gray, Color.White, Color.Red, Color.Orange,
            Color.Yellow, Color.Green, Color.DeepSkyBlue, Color.Blue, Color.Purple
        };
        var tip = new ToolTip();

        foreach (var color in colors)
        {
            var swatch = new Panel
            {
                Size = new Size(22, 22),
                BackColor = color,
                BorderStyle = BorderStyle.FixedSingle,
                Margin = new Padding(2, 5, 2, 2),
                Cursor = Cursors.Hand
            };
            swatch.MouseClick += (_, e) =>
            {
                if (e.Button == MouseButtons.Left)
                    SetOutlineColor(color);
                else if (e.Button == MouseButtons.Right)
                    SetFillColor(color);
            };
            tip.SetToolTip(swatch, "Sol klik: kontur, sağ klik: doldurma");
            parent.Controls.Add(swatch);
        }
    }

    private static void PickColor(Color current, Action<Color> apply)
    {
        using var dialog = new ColorDialog { FullOpen = true };

        if (current != Color.Transparent)
            dialog.Color = current;

        if (dialog.ShowDialog() == DialogResult.OK)
            apply(dialog.Color);
    }

    private void SetOutlineColor(Color color)
    {
        outlineColor = color;
        if (selected != null)
            selected.OutlineColor = color;

        UpdateColorButtons();
        canvas.Invalidate();
    }

    private void SetFillColor(Color color)
    {
        fillColor = color;
        if (selected != null)
            selected.FillColor = color;

        UpdateColorButtons();
        canvas.Invalidate();
    }

    private void UpdateColorButtons()
    {
        PaintButton(outlineButton, outlineColor);
        PaintButton(fillButton, fillColor);
    }

    private static void PaintButton(Button button, Color color)
    {
        if (color == Color.Transparent)
        {
            button.BackColor = SystemColors.Control;
            button.ForeColor = SystemColors.ControlText;
            button.UseVisualStyleBackColor = true;
            return;
        }

        button.BackColor = color;
        button.ForeColor = color.GetBrightness() < 0.55f ? Color.White : Color.Black;
    }

    private void Canvas_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
            return;

        canvas.Focus();
        lastMouse = e.Location;

        if (selected != null && selected.TryGetAnchor(e.Location, out anchor))
        {
            dragMode = DragMode.Resize;
        }
        else if (currentTool == null)
        {
            selected = shapes.LastOrDefault(s => s.Contains(e.Location));
            if (selected != null)
            {
                dragMode = DragMode.Move;
                outlineColor = selected.OutlineColor;
                fillColor = selected.FillColor;
                thicknessInput.Value = selected.Thickness;
                UpdateColorButtons();
            }
        }
        else
        {
            selected = new Shape
            {
                Type = currentTool.Value,
                Start = e.Location,
                End = e.Location,
                OutlineColor = outlineColor,
                FillColor = fillColor,
                Thickness = (int)thicknessInput.Value
            };
            shapes.Add(selected);
            dragMode = DragMode.Draw;
        }

        canvas.Invalidate();
    }

    private void Canvas_MouseMove(object? sender, MouseEventArgs e)
    {
        if (selected == null || dragMode == DragMode.None)
        {
            UpdateCursor(e.Location);
            statusLabel.Text = $"X: {e.X}, Y: {e.Y}";
            return;
        }

        switch (dragMode)
        {
            case DragMode.Draw:
                selected.End = e.Location;
                break;
            case DragMode.Resize:
                selected.Start = anchor;
                selected.End = e.Location;
                break;
            case DragMode.Move:
                selected.Move(e.X - lastMouse.X, e.Y - lastMouse.Y);
                break;
        }

        lastMouse = e.Location;
        statusLabel.Text = $"En: {selected.Bounds.Width}, Hündürlük: {selected.Bounds.Height}";
        canvas.Invalidate();
    }

    private void Canvas_MouseUp(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
            return;

        if (dragMode == DragMode.Draw && selected != null &&
            selected.Bounds.Width < 5 && selected.Bounds.Height < 5)
        {
            shapes.Remove(selected);
            selected = null;
        }

        dragMode = DragMode.None;
        canvas.Invalidate();
    }

    private void UpdateCursor(Point mouse)
    {
        if (selected != null && selected.TryGetAnchor(mouse, out _))
            canvas.Cursor = Cursors.Hand;
        else if (currentTool != null)
            canvas.Cursor = Cursors.Cross;
        else if (shapes.Any(s => s.Contains(mouse)))
            canvas.Cursor = Cursors.SizeAll;
        else
            canvas.Cursor = Cursors.Default;
    }

    private void Canvas_Paint(object? sender, PaintEventArgs e)
    {
        DrawShapes(e.Graphics);
        selected?.DrawSelection(e.Graphics);
    }

    private void DrawShapes(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;

        foreach (var shape in shapes)
            shape.Draw(g);
    }

    private void MainForm_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Delete && !thicknessInput.ContainsFocus)
            DeleteSelected();
        else if (e.Control && e.KeyCode == Keys.S)
            SaveImage();
    }

    private void DeleteSelected()
    {
        if (selected == null)
            return;

        shapes.Remove(selected);
        selected = null;
        dragMode = DragMode.None;
        canvas.Invalidate();
    }

    private void ClearAll()
    {
        if (shapes.Count == 0)
            return;

        var answer = MessageBox.Show("Bütün fiqurlar silinsin?", "Təsdiq",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);

        if (answer != DialogResult.Yes)
            return;

        shapes.Clear();
        selected = null;
        canvas.Invalidate();
    }

    private void SaveImage()
    {
        using var dialog = new SaveFileDialog
        {
            Filter = "PNG şəkil|*.png|JPEG şəkil|*.jpg|BMP şəkil|*.bmp",
            FileName = "fiqurlar"
        };

        if (dialog.ShowDialog() != DialogResult.OK)
            return;

        using var bitmap = new Bitmap(canvas.ClientSize.Width, canvas.ClientSize.Height);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.Clear(Color.White);
            DrawShapes(g);
        }

        var format = dialog.FilterIndex switch
        {
            2 => ImageFormat.Jpeg,
            3 => ImageFormat.Bmp,
            _ => ImageFormat.Png
        };

        try
        {
            bitmap.Save(dialog.FileName, format);
            statusLabel.Text = $"Yadda saxlanıldı: {dialog.FileName}";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Fayl yadda saxlanılmadı: {ex.Message}", "Xəta",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
