namespace YMH219_FlappyBird;

public enum GameState { Ready, Running, GameOver }

public class GameEngine
{
    private const float Gravity = 0.5f;
    private const float FlapStrength = 8f;
    private const float InitialSpeed = 4f;
    private const int PipeCount = 3;
    private const int PipeSpacing = 220;
    private const int GapHeight = 170;
    private static readonly string HighScorePath =
        Path.Combine(AppContext.BaseDirectory, "highscore.txt");

    private readonly int _width;
    private readonly int _minGapY = 60;
    private readonly int _maxGapY;

    public int GroundHeight { get; } = 80;
    public int GroundY { get; }
    public Bird Bird { get; private set; } = null!;
    public List<Pipe> Pipes { get; } = new();
    public GameState State { get; private set; }
    public int Score { get; private set; }
    public int HighScore { get; private set; }
    public float Speed { get; private set; }

    public GameEngine(int width, int height)
    {
        _width = width;
        GroundY = height - GroundHeight;
        _maxGapY = GroundY - GapHeight - 60;
        LoadHighScore();
        Reset();
    }

    public void Reset()
    {
        Bird = new Bird(100, GroundY / 2f);
        Pipes.Clear();
        for (int i = 0; i < PipeCount; i++)
            Pipes.Add(new Pipe(_width + 100 + i * PipeSpacing, GapHeight, _minGapY, _maxGapY));

        Score = 0;
        Speed = InitialSpeed;
        State = GameState.Ready;
    }

    public void Flap()
    {
        if (State == GameState.Ready) State = GameState.Running;
        if (State == GameState.Running) Bird.Flap(FlapStrength);
    }

    public void Tick()
    {
        if (State != GameState.Running) return;

        Bird.Update(Gravity);

        foreach (var pipe in Pipes)
        {
            pipe.Move(Speed);

            if (!pipe.Passed && pipe.X + Pipe.Width < Bird.X)
            {
                pipe.Passed = true;
                Score++;
                if (Score % 5 == 0) Speed += 0.5f; // seviye arttıkça hız artar
            }

            if (pipe.IsOffScreen)
            {
                float rightMost = Pipes.Max(p => p.X);
                pipe.Reposition(rightMost + PipeSpacing, _minGapY, _maxGapY);
            }
        }

        if (HasCollision()) GameOver();
    }

    private bool HasCollision()
    {
        var hitbox = Bird.Bounds;
        hitbox.Inflate(-4, -4);

        if (hitbox.Top <= 0 || hitbox.Bottom >= GroundY) return true;

        return Pipes.Any(p => hitbox.IntersectsWith(p.TopRect) ||
                              hitbox.IntersectsWith(p.BottomRect(GroundY)));
    }

    private void GameOver()
    {
        State = GameState.GameOver;
        if (Score > HighScore)
        {
            HighScore = Score;
            SaveHighScore();
        }
    }

    private void LoadHighScore()
    {
        try
        {
            if (File.Exists(HighScorePath) && int.TryParse(File.ReadAllText(HighScorePath), out int hs))
                HighScore = hs;
        }
        catch (IOException) { }
    }

    private void SaveHighScore()
    {
        try { File.WriteAllText(HighScorePath, HighScore.ToString()); }
        catch (IOException) { }
    }
}