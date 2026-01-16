namespace MasterMinesweeper.Models;

/// <summary>
/// 游戏难度等级
/// </summary>
public enum Difficulty
{
    Beginner,      // 初级: 9x9, 10雷
    Intermediate,  // 中级: 16x16, 40雷
    Expert         // 高级: 30x16, 99雷
}

/// <summary>
/// 难度配置
/// </summary>
public record DifficultyConfig(int Rows, int Columns, int MineCount)
{
    public static DifficultyConfig GetConfig(Difficulty difficulty) => difficulty switch
    {
        Difficulty.Beginner => new(9, 9, 10),
        Difficulty.Intermediate => new(16, 16, 40),
        Difficulty.Expert => new(16, 30, 99),
        _ => new(9, 9, 10)
    };
}

/// <summary>
/// 游戏状态
/// </summary>
public enum GameState
{
    NotStarted,  // 未开始
    Playing,     // 进行中
    Won,         // 胜利
    Lost         // 失败
}

/// <summary>
/// 扫雷游戏板
/// </summary>
public class GameBoard
{
    private readonly Random _random = new();
    
    public int Rows { get; private set; }
    public int Columns { get; private set; }
    public int MineCount { get; private set; }
    public Cell[,] Cells { get; private set; } = null!;
    public GameState State { get; private set; } = GameState.NotStarted;
    public Difficulty CurrentDifficulty { get; private set; }
    public int FlagsPlaced { get; private set; }
    public int RemainingMines => MineCount - FlagsPlaced;
    
    public event Action? BoardChanged;
    public event Action<GameState>? GameStateChanged;
    
    public GameBoard()
    {
        Initialize(Difficulty.Beginner);
    }
    
    /// <summary>
    /// 初始化游戏板
    /// </summary>
    public void Initialize(Difficulty difficulty)
    {
        CurrentDifficulty = difficulty;
        var config = DifficultyConfig.GetConfig(difficulty);
        Rows = config.Rows;
        Columns = config.Columns;
        MineCount = config.MineCount;
        
        Cells = new Cell[Rows, Columns];
        for (int r = 0; r < Rows; r++)
        {
            for (int c = 0; c < Columns; c++)
            {
                Cells[r, c] = new Cell(r, c);
            }
        }
        
        State = GameState.NotStarted;
        FlagsPlaced = 0;
        
        BoardChanged?.Invoke();
        GameStateChanged?.Invoke(State);
    }
    
    /// <summary>
    /// 首次点击后生成地雷（保证点击位置安全）
    /// </summary>
    public void GenerateMines(int safeRow, int safeCol, Func<Cell[,], bool>? solvabilityCheck = null)
    {
        int attempts = 0;
        const int maxAttempts = 1000;
        
        do
        {
            // 重置所有格子
            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Columns; c++)
                {
                    Cells[r, c].IsMine = false;
                    Cells[r, c].AdjacentMines = 0;
                }
            }
            
            // 随机放置地雷
            int minesPlaced = 0;
            while (minesPlaced < MineCount)
            {
                int r = _random.Next(Rows);
                int c = _random.Next(Columns);
                
                // 跳过安全区域（首次点击位置及周围）
                if (Math.Abs(r - safeRow) <= 1 && Math.Abs(c - safeCol) <= 1)
                    continue;
                
                if (!Cells[r, c].IsMine)
                {
                    Cells[r, c].IsMine = true;
                    minesPlaced++;
                }
            }
            
            // 计算相邻地雷数
            CalculateAdjacentMines();
            
            attempts++;
            
            // 如果提供了可解性检查，验证布局
            if (solvabilityCheck == null || solvabilityCheck(Cells))
                break;
                
        } while (attempts < maxAttempts);
        
        State = GameState.Playing;
        GameStateChanged?.Invoke(State);
    }
    
    /// <summary>
    /// 计算每个格子周围的地雷数
    /// </summary>
    private void CalculateAdjacentMines()
    {
        for (int r = 0; r < Rows; r++)
        {
            for (int c = 0; c < Columns; c++)
            {
                if (Cells[r, c].IsMine) continue;
                
                int count = 0;
                foreach (var neighbor in GetNeighbors(r, c))
                {
                    if (neighbor.IsMine) count++;
                }
                Cells[r, c].AdjacentMines = count;
            }
        }
    }
    
    /// <summary>
    /// 获取相邻格子
    /// </summary>
    public IEnumerable<Cell> GetNeighbors(int row, int col)
    {
        for (int dr = -1; dr <= 1; dr++)
        {
            for (int dc = -1; dc <= 1; dc++)
            {
                if (dr == 0 && dc == 0) continue;
                
                int nr = row + dr;
                int nc = col + dc;
                
                if (nr >= 0 && nr < Rows && nc >= 0 && nc < Columns)
                {
                    yield return Cells[nr, nc];
                }
            }
        }
    }
    
    private bool _isBatchUpdate;

    /// <summary>
    /// 揭示格子
    /// </summary>
    public bool Reveal(int row, int col)
    {
        if (State != GameState.Playing && State != GameState.NotStarted)
            return false;
            
        bool changed = RevealInternal(row, col);
        
        if (changed && !_isBatchUpdate)
        {
            BoardChanged?.Invoke();
        }
        
        return changed;
    }
    
    private bool RevealInternal(int row, int col)
    {
        var cell = Cells[row, col];
        
        if (cell.State != CellState.Hidden)
            return false;
        
        // 首次点击时生成地雷
        if (State == GameState.NotStarted)
        {
            GenerateMines(row, col);
        }
        
        cell.State = CellState.Revealed;
        
        // 点到地雷
        if (cell.IsMine)
        {
            State = GameState.Lost;
            RevealAllMines();
            GameStateChanged?.Invoke(State);
            return true;
        }
        
        // 空格子自动展开
        if (cell.AdjacentMines == 0)
        {
            FloodReveal(row, col);
        }
        
        // 检查胜利条件
        if (CheckWin())
        {
            State = GameState.Won;
            GameStateChanged?.Invoke(State);
        }
        
        return true;
    }
    
    /// <summary>
    /// 级联揭示（BFS）
    /// </summary>
    private void FloodReveal(int startRow, int startCol)
    {
        var queue = new Queue<(int r, int c)>();
        queue.Enqueue((startRow, startCol));
        
        while (queue.Count > 0)
        {
            var (r, c) = queue.Dequeue();
            
            foreach (var neighbor in GetNeighbors(r, c))
            {
                if (neighbor.State == CellState.Hidden && !neighbor.IsMine)
                {
                    neighbor.State = CellState.Revealed;
                    
                    if (neighbor.AdjacentMines == 0)
                    {
                        queue.Enqueue((neighbor.Row, neighbor.Column));
                    }
                }
            }
        }
    }
    
    /// <summary>
    /// 双击快开
    /// </summary>
    public void ChordReveal(int row, int col)
    {
        if (State != GameState.Playing) return;
        
        var cell = Cells[row, col];
        if (!cell.IsRevealed || cell.AdjacentMines == 0) return;
        
        // 计算周围旗帜数
        int flagCount = GetNeighbors(row, col).Count(n => n.IsFlagged);
        
        // 如果旗帜数等于数字，揭示周围未标记的格子
        if (flagCount == cell.AdjacentMines)
        {
            _isBatchUpdate = true;
            bool changed = false;
            
            try
            {
                foreach (var neighbor in GetNeighbors(row, col))
                {
                    if (neighbor.State == CellState.Hidden)
                    {
                        if (RevealInternal(neighbor.Row, neighbor.Column))
                        {
                            changed = true;
                        }
                    }
                }
            }
            finally
            {
                _isBatchUpdate = false;
            }
            
            if (changed)
            {
                BoardChanged?.Invoke();
            }
        }
    }
    
    /// <summary>
    /// 切换旗帜标记
    /// </summary>
    public void ToggleFlag(int row, int col)
    {
        if (State != GameState.Playing && State != GameState.NotStarted) return;
        
        var cell = Cells[row, col];
        
        if (cell.State == CellState.Hidden)
        {
            cell.State = CellState.Flagged;
            FlagsPlaced++;
        }
        else if (cell.State == CellState.Flagged)
        {
            cell.State = CellState.Hidden;
            FlagsPlaced--;
        }
        
        BoardChanged?.Invoke();
    }
    
    /// <summary>
    /// 揭示所有地雷（游戏结束时）
    /// </summary>
    private void RevealAllMines()
    {
        for (int r = 0; r < Rows; r++)
        {
            for (int c = 0; c < Columns; c++)
            {
                if (Cells[r, c].IsMine)
                {
                    Cells[r, c].State = CellState.Revealed;
                }
            }
        }
    }
    
    /// <summary>
    /// 检查胜利条件
    /// </summary>
    private bool CheckWin()
    {
        for (int r = 0; r < Rows; r++)
        {
            for (int c = 0; c < Columns; c++)
            {
                var cell = Cells[r, c];
                // 所有非地雷格子都要揭示
                if (!cell.IsMine && !cell.IsRevealed)
                    return false;
            }
        }
        return true;
    }
    
    /// <summary>
    /// 清除提示
    /// </summary>
    public void ClearHints()
    {
        for (int r = 0; r < Rows; r++)
        {
            for (int c = 0; c < Columns; c++)
            {
                Cells[r, c].IsHintedSafe = false;
                Cells[r, c].IsHintedMine = false;
            }
        }
        BoardChanged?.Invoke();
    }
}
