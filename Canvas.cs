namespace FiqurRedaktoru;

public class Canvas : Panel
{
    public Canvas()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Color.White;
        SetStyle(ControlStyles.Selectable, true);
    }
}
