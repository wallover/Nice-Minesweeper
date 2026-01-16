using System.IO;
using System.Text.Json;
using MasterMinesweeper.Models;

namespace MasterMinesweeper.Services;

/// <summary>
/// 数据持久化服务
/// </summary>
public class DataService
{
    private static readonly string DataFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "MasterMinesweeper"
    );
    
    private static readonly string LeaderboardPath = Path.Combine(DataFolder, "leaderboard.json");
    private static readonly string StatsPath = Path.Combine(DataFolder, "stats.json");
    
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };
    
    public DataService()
    {
        // 确保数据目录存在
        if (!Directory.Exists(DataFolder))
        {
            Directory.CreateDirectory(DataFolder);
        }
    }
    
    /// <summary>
    /// 加载排行榜
    /// </summary>
    public Leaderboard LoadLeaderboard()
    {
        try
        {
            if (File.Exists(LeaderboardPath))
            {
                var json = File.ReadAllText(LeaderboardPath);
                return JsonSerializer.Deserialize<Leaderboard>(json, JsonOptions) ?? new Leaderboard();
            }
        }
        catch
        {
            // 忽略错误，返回空排行榜
        }
        
        return new Leaderboard();
    }
    
    /// <summary>
    /// 保存排行榜
    /// </summary>
    public void SaveLeaderboard(Leaderboard leaderboard)
    {
        try
        {
            var json = JsonSerializer.Serialize(leaderboard, JsonOptions);
            File.WriteAllText(LeaderboardPath, json);
        }
        catch
        {
            // 忽略保存错误
        }
    }
    
    /// <summary>
    /// 加载统计数据
    /// </summary>
    public GameStats LoadStats()
    {
        try
        {
            if (File.Exists(StatsPath))
            {
                var json = File.ReadAllText(StatsPath);
                return JsonSerializer.Deserialize<GameStats>(json, JsonOptions) ?? new GameStats();
            }
        }
        catch
        {
            // 忽略错误，返回空统计
        }
        
        return new GameStats();
    }
    
    /// <summary>
    /// 保存统计数据
    /// </summary>
    public void SaveStats(GameStats stats)
    {
        try
        {
            var json = JsonSerializer.Serialize(stats, JsonOptions);
            File.WriteAllText(StatsPath, json);
        }
        catch
        {
            // 忽略保存错误
        }
    }
}
