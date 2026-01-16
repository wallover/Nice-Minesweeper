using MasterMinesweeper.Models;

namespace MasterMinesweeper.Services;

/// <summary>
/// 提示结果
/// </summary>
public class HintResult
{
    public List<(int Row, int Col)> SafeCells { get; } = new();
    public List<(int Row, int Col)> MineCells { get; } = new();
    public string Message { get; set; } = "";
    public bool HasHints => SafeCells.Count > 0 || MineCells.Count > 0;
}

/// <summary>
/// 提示引擎 - 基于逻辑推理提供安全/地雷提示
/// </summary>
public class HintEngine
{
    /// <summary>
    /// 分析当前局面，返回可推断的安全格子和地雷
    /// </summary>
    public HintResult GetHints(GameBoard board)
    {
        var result = new HintResult();
        
        if (board.State != GameState.Playing)
        {
            result.Message = "游戏未开始或已结束";
            return result;
        }
        
        var cells = board.Cells;
        int rows = board.Rows;
        int cols = board.Columns;
        
        // 基础规则推理
        ApplyBasicRules(cells, rows, cols, result);
        
        // 子集规约
        if (!result.HasHints)
        {
            ApplySubsetReduction(cells, rows, cols, result);
        }
        
        if (result.HasHints)
        {
            result.Message = $"【基础逻辑】基于格间约束，此格确定是雷。";
            if (result.SafeCells.Count > 0)
            {
                result.Message = $"【基础逻辑】基于格间约束，此格确定安全。";
            }
        }
        else
        {
            result.Message = "待命中：逻辑验证确保100%可解。";
        }
        
        return result;
    }
    
    /// <summary>
    /// 应用基础规则
    /// </summary>
    private void ApplyBasicRules(Cell[,] cells, int rows, int cols, HintResult result)
    {
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                var cell = cells[r, c];
                if (!cell.IsRevealed || cell.IsMine || cell.AdjacentMines == 0)
                    continue;
                
                var neighbors = GetNeighbors(cells, r, c, rows, cols).ToList();
                var hidden = neighbors.Where(n => n.State == CellState.Hidden).ToList();
                var flagged = neighbors.Count(n => n.IsFlagged);
                int remaining = cell.AdjacentMines - flagged;
                
                // 规则1: 剩余地雷数 == 0，所有hidden都安全
                if (remaining == 0 && hidden.Count > 0)
                {
                    foreach (var h in hidden)
                    {
                        if (!result.SafeCells.Contains((h.Row, h.Column)))
                            result.SafeCells.Add((h.Row, h.Column));
                    }
                }
                
                // 规则2: 剩余地雷数 == hidden数，所有hidden都是雷
                if (remaining == hidden.Count && hidden.Count > 0)
                {
                    foreach (var h in hidden)
                    {
                        if (!result.MineCells.Contains((h.Row, h.Column)))
                            result.MineCells.Add((h.Row, h.Column));
                    }
                }
            }
        }
    }
    
    /// <summary>
    /// 子集规约
    /// </summary>
    private void ApplySubsetReduction(Cell[,] cells, int rows, int cols, HintResult result)
    {
        var constraints = new List<Constraint>();
        
        // 收集约束
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                var cell = cells[r, c];
                if (!cell.IsRevealed || cell.IsMine || cell.AdjacentMines == 0)
                    continue;
                
                var neighbors = GetNeighbors(cells, r, c, rows, cols).ToList();
                var hidden = neighbors.Where(n => n.State == CellState.Hidden).ToList();
                var flagged = neighbors.Count(n => n.IsFlagged);
                
                if (hidden.Count > 0)
                {
                    constraints.Add(new Constraint
                    {
                        Cells = hidden.Select(h => (h.Row, h.Column)).ToHashSet(),
                        MineCount = cell.AdjacentMines - flagged
                    });
                }
            }
        }
        
        // 应用子集规约
        foreach (var a in constraints)
        {
            foreach (var b in constraints)
            {
                if (a == b) continue;
                
                if (a.Cells.IsSubsetOf(b.Cells))
                {
                    var diff = b.Cells.Except(a.Cells).ToList();
                    int diffMines = b.MineCount - a.MineCount;
                    
                    if (diffMines == 0)
                    {
                        foreach (var cell in diff)
                        {
                            if (!result.SafeCells.Contains(cell))
                                result.SafeCells.Add(cell);
                        }
                    }
                    else if (diffMines == diff.Count)
                    {
                        foreach (var cell in diff)
                        {
                            if (!result.MineCells.Contains(cell))
                                result.MineCells.Add(cell);
                        }
                    }
                }
            }
        }
    }
    
    private IEnumerable<Cell> GetNeighbors(Cell[,] cells, int row, int col, int rows, int cols)
    {
        for (int dr = -1; dr <= 1; dr++)
        {
            for (int dc = -1; dc <= 1; dc++)
            {
                if (dr == 0 && dc == 0) continue;
                
                int nr = row + dr;
                int nc = col + dc;
                
                if (nr >= 0 && nr < rows && nc >= 0 && nc < cols)
                {
                    yield return cells[nr, nc];
                }
            }
        }
    }
    
    private class Constraint
    {
        public HashSet<(int Row, int Col)> Cells { get; set; } = new();
        public int MineCount { get; set; }
    }
}
