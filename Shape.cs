using System.Drawing.Drawing2D;

namespace FiqurRedaktoru;

public enum ShapeType
{
    Line,
    Rectangle,
    Ellipse,
    Triangle,
    Rhombus,
    Star
}

public class Shape
{
    private const int HandleSize = 10;

    public ShapeType Type { get; set; }
    public Point Start { get; set; }
    public Point End { get; set; }
    public Color OutlineColor { get; set; }
    public Color FillColor { get; set; }
    public int Thickness { get; set; }

    public Rectangle Bounds => Rectangle.FromLTRB(
        Math.Min(Start.X, End.X),
        Math.Min(Start.Y, End.Y),
        Math.Max(Start.X, End.X),
        Math.Max(Start.Y, End.Y));

    public void Draw(Graphics g)
    {
        using var pen = new Pen(OutlineColor, Thickness);

        if (Type == ShapeType.Line)
        {
            g.DrawLine(pen, Start, End);
            return;
        }

        if (Bounds.Width == 0 || Bounds.Height == 0)
            return;

        using var path = CreatePath();
        using var brush = new SolidBrush(FillColor);
        g.FillPath(brush, path);
        g.DrawPath(pen, path);
    }

    public void DrawSelection(Graphics g)
    {
        if (Type != ShapeType.Line)
        {
            using var dashed = new Pen(Color.DodgerBlue, 1) { DashStyle = DashStyle.Dash };
            g.DrawRectangle(dashed, Bounds);
        }

        foreach (var handle in GetHandles())
        {
            var box = HandleBox(handle);
            g.FillRectangle(Brushes.White, box);
            g.DrawRectangle(Pens.DodgerBlue, box);
        }
    }

    public bool TryGetAnchor(Point mouse, out Point anchor)
    {
        var handles = GetHandles();

        for (int i = 0; i < handles.Length; i++)
        {
            if (HandleBox(handles[i]).Contains(mouse))
            {
                anchor = handles[handles.Length - 1 - i];
                return true;
            }
        }

        anchor = Point.Empty;
        return false;
    }

    public bool Contains(Point point)
    {
        using var pen = new Pen(Color.Black, Thickness + 8);
        using var path = CreatePath();

        if (path.IsOutlineVisible(point, pen))
            return true;

        return Type != ShapeType.Line && path.IsVisible(point);
    }

    public void Move(int dx, int dy)
    {
        Start = new Point(Start.X + dx, Start.Y + dy);
        End = new Point(End.X + dx, End.Y + dy);
    }

    private Point[] GetHandles()
    {
        if (Type == ShapeType.Line)
            return new[] { Start, End };

        var r = Bounds;
        return new[]
        {
            new Point(r.Left, r.Top),
            new Point(r.Right, r.Top),
            new Point(r.Left, r.Bottom),
            new Point(r.Right, r.Bottom)
        };
    }

    private static Rectangle HandleBox(Point center) =>
        new(center.X - HandleSize / 2, center.Y - HandleSize / 2, HandleSize, HandleSize);

    private GraphicsPath CreatePath()
    {
        var path = new GraphicsPath();
        var r = Bounds;
        int midX = r.Left + r.Width / 2;
        int midY = r.Top + r.Height / 2;

        switch (Type)
        {
            case ShapeType.Line:
                path.AddLine(Start, End);
                break;
            case ShapeType.Rectangle:
                path.AddRectangle(r);
                break;
            case ShapeType.Ellipse:
                path.AddEllipse(r);
                break;
            case ShapeType.Triangle:
                path.AddPolygon(new[]
                {
                    new Point(midX, r.Top),
                    new Point(r.Right, r.Bottom),
                    new Point(r.Left, r.Bottom)
                });
                break;
            case ShapeType.Rhombus:
                path.AddPolygon(new[]
                {
                    new Point(midX, r.Top),
                    new Point(r.Right, midY),
                    new Point(midX, r.Bottom),
                    new Point(r.Left, midY)
                });
                break;
            case ShapeType.Star:
                path.AddPolygon(CreateStar(r));
                break;
        }

        return path;
    }

    private static PointF[] CreateStar(Rectangle r)
    {
        var points = new PointF[10];
        float centerX = r.Left + r.Width / 2f;
        float centerY = r.Top + r.Height / 2f;

        for (int i = 0; i < points.Length; i++)
        {
            double angle = -Math.PI / 2 + i * Math.PI / 5;
            float scale = i % 2 == 0 ? 0.5f : 0.2f;
            points[i] = new PointF(
                centerX + (float)Math.Cos(angle) * r.Width * scale,
                centerY + (float)Math.Sin(angle) * r.Height * scale);
        }

        return points;
    }
}
