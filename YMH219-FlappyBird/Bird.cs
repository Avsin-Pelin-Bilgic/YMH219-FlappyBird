namespace YMH219_FlappyBird;

public class Bird
{
    public const int Size = 32;

    public float X { get; }
    public float Y { get; private set; }
    public float VelocityY { get; private set; }
    public RectangleF Bounds => new(X, Y, Size, Size);

    public Bird(float x, float y)
    {
        X = x;
        Y = y;
    }

    public void Update(float gravity)
    {
        VelocityY += gravity;
        Y += VelocityY;
    }

    public void Flap(float strength) => VelocityY = -strength;
}