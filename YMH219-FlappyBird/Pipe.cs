namespace YMH219_FlappyBird;

public class Pipe
{
    public const int Width = 70;
    private static readonly Random _rnd = new();

    public float X { get; private set; }
    public int GapY { get; private set; }
    public int GapHeight { get; }
    public bool Passed { get; set; }

    public bool IsOffScreen => X + Width < 0;
    public RectangleF TopRect => new(X, 0, Width, GapY);

    public Pipe(float x, int gapHeight, int minGapY, int maxGapY)
    {
        GapHeight = gapHeight;
        Reposition(x, minGapY, maxGapY);
    }

    public RectangleF BottomRect(int groundY) =>
        new(X, GapY + GapHeight, Width, groundY - GapY - GapHeight);

    public void Move(float speed) => X -= speed;

    public void Reposition(float x, int minGapY, int maxGapY)
    {
        X = x;
        GapY = _rnd.Next(minGapY, maxGapY + 1);
        Passed = false;
    }
}