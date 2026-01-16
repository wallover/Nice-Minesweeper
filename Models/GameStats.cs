namespace MasterMinesweeper.Models;

/// <summary>
/// 单个难度的统计数据
/// </summary>
public class DifficultyStats
{
    public int GamesPlayed { get; set; }
    public int GamesWon { get; set; }
    public int? BestTimeSeconds { get; set; }
    public int TotalTimeSeconds { get; set; }
    
    public double WinRate => GamesPlayed > 0 ? (double)GamesWon / GamesPlayed * 100 : 0;
    
    public void RecordGame(bool won, int timeSeconds)
    {
        GamesPlayed++;
        TotalTimeSeconds += timeSeconds;
        
        if (won)
        {
            GamesWon++;
            if (!BestTimeSeconds.HasValue || timeSeconds < BestTimeSeconds.Value)
            {
                BestTimeSeconds = timeSeconds;
            }
        }
    }
}

/// <summary>
/// 游戏统计数据
/// </summary>
public class GameStats
{
    public DifficultyStats Beginner { get; set; } = new();
    public DifficultyStats Intermediate { get; set; } = new();
    public DifficultyStats Expert { get; set; } = new();
    
    public DifficultyStats GetStats(Difficulty difficulty) => difficulty switch
    {
        Difficulty.Beginner => Beginner,
        Difficulty.Intermediate => Intermediate,
        Difficulty.Expert => Expert,
        _ => Beginner
    };
    
    public int TotalGamesPlayed => Beginner.GamesPlayed + Intermediate.GamesPlayed + Expert.GamesPlayed;
    public int TotalGamesWon => Beginner.GamesWon + Intermediate.GamesWon + Expert.GamesWon;
    public double OverallWinRate => TotalGamesPlayed > 0 ? (double)TotalGamesWon / TotalGamesPlayed * 100 : 0;
}
