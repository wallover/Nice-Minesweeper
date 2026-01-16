namespace MasterMinesweeper.Models;

/// <summary>
/// 排行榜条目
/// </summary>
public class LeaderboardEntry
{
    public string PlayerName { get; set; } = "玩家";
    public int TimeSeconds { get; set; }
    public DateTime Date { get; set; } = DateTime.Now;
}

/// <summary>
/// 各难度排行榜
/// </summary>
public class Leaderboard
{
    public List<LeaderboardEntry> Beginner { get; set; } = new();
    public List<LeaderboardEntry> Intermediate { get; set; } = new();
    public List<LeaderboardEntry> Expert { get; set; } = new();
    
    public List<LeaderboardEntry> GetEntries(Difficulty difficulty) => difficulty switch
    {
        Difficulty.Beginner => Beginner,
        Difficulty.Intermediate => Intermediate,
        Difficulty.Expert => Expert,
        _ => Beginner
    };
    
    public void AddEntry(Difficulty difficulty, LeaderboardEntry entry)
    {
        var list = GetEntries(difficulty);
        list.Add(entry);
        
        // 按时间排序，只保留前10名
        var sorted = list.OrderBy(e => e.TimeSeconds).Take(10).ToList();
        
        switch (difficulty)
        {
            case Difficulty.Beginner:
                Beginner = sorted;
                break;
            case Difficulty.Intermediate:
                Intermediate = sorted;
                break;
            case Difficulty.Expert:
                Expert = sorted;
                break;
        }
    }
}
