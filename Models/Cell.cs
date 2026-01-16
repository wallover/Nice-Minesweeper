namespace MasterMinesweeper.Models;

/// <summary>
/// 格子状态枚举
/// </summary>
public enum CellState
{
    /// <summary>未揭示</summary>
    Hidden,
    /// <summary>已揭示</summary>
    Revealed,
    /// <summary>已标记旗帜</summary>
    Flagged
}

/// <summary>
/// 扫雷游戏中的单个格子
/// </summary>
public class Cell
{
    /// <summary>行索引</summary>
    public int Row { get; }
    
    /// <summary>列索引</summary>
    public int Column { get; }
    
    /// <summary>是否是地雷</summary>
    public bool IsMine { get; set; }
    
    /// <summary>格子状态</summary>
    public CellState State { get; set; } = CellState.Hidden;
    
    /// <summary>周围地雷数量</summary>
    public int AdjacentMines { get; set; }
    
    /// <summary>是否被提示为安全</summary>
    public bool IsHintedSafe { get; set; }
    
    /// <summary>是否被提示为地雷</summary>
    public bool IsHintedMine { get; set; }
    
    /// <summary>是否已揭示</summary>
    public bool IsRevealed => State == CellState.Revealed;
    
    /// <summary>是否已标记</summary>
    public bool IsFlagged => State == CellState.Flagged;
    
    public Cell(int row, int column)
    {
        Row = row;
        Column = column;
    }
    
    /// <summary>
    /// 重置格子到初始状态
    /// </summary>
    public void Reset()
    {
        IsMine = false;
        State = CellState.Hidden;
        AdjacentMines = 0;
        IsHintedSafe = false;
        IsHintedMine = false;
    }
}
