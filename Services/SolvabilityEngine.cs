using MasterMinesweeper.Models;

namespace MasterMinesweeper.Services;

/// <summary>
/// 可解性验证引擎 - 基于约束满足问题(CSP)求解
/// 确保生成的地雷布局100%可通过逻辑推理解决，无需猜测
/// </summary>
public class SolvabilityEngine
{
    /// <summary>
    /// 验证给定的游戏板布局是否可解
    /// </summary>
    public bool IsSolvable(Cell[,] cells, int safeRow, int safeCol)
    {
        int rows = cells.GetLength(0);
        int cols = cells.GetLength(1);
        
        // 创建模拟游戏状态
        var revealed = new bool[rows, cols];
        var flagged = new bool[rows, cols];
        
        // 从安全点开始揭示
        RevealCell(cells, revealed, safeRow, safeCol);
        
        // 迭代应用逻辑推理直到无法继续
        bool progress;
        do
        {
            progress = false;
            
            // 遍历所有已揭示的数字格子
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (!revealed[r, c] || cells[r, c].IsMine) continue;
                    
                    int number = cells[r, c].AdjacentMines;
                    if (number == 0) continue;
                    
                    var neighbors = GetNeighborPositions(r, c, rows, cols).ToList();
                    var hidden = neighbors.Where(n => !revealed[n.r, n.c] && !flagged[n.r, n.c]).ToList();
                    var flags = neighbors.Count(n => flagged[n.r, n.c]);
                    
                    // 规则1: 如果周围旗帜数等于数字，剩余hidden都是安全的
                    if (flags == number && hidden.Count > 0)
                    {
                        foreach (var (nr, nc) in hidden)
                        {
                            RevealCell(cells, revealed, nr, nc);
                            progress = true;
                        }
                    }
                    
                    // 规则2: 如果hidden数量等于剩余地雷数，所有hidden都是地雷
                    if (hidden.Count == number - flags && hidden.Count > 0)
                    {
                        foreach (var (nr, nc) in hidden)
                        {
                            flagged[nr, nc] = true;
                            progress = true;
                        }
                    }
                }
            }
            
            // 子集规约
            progress |= ApplySubsetReduction(cells, revealed, flagged, rows, cols);
            
        } while (progress);
        
        // 检查是否所有非地雷格子都被揭示
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                if (!cells[r, c].IsMine && !revealed[r, c])
                    return false;
            }
        }
        
        return true;
    }
    
    /// <summary>
    /// 模拟揭示格子（级联展开）
    /// </summary>
    private void RevealCell(Cell[,] cells, bool[,] revealed, int row, int col)
    {
        int rows = cells.GetLength(0);
        int cols = cells.GetLength(1);
        
        if (revealed[row, col] || cells[row, col].IsMine) return;
        
        var queue = new Queue<(int r, int c)>();
        queue.Enqueue((row, col));
        
        while (queue.Count > 0)
        {
            var (r, c) = queue.Dequeue();
            
            if (revealed[r, c]) continue;
            revealed[r, c] = true;
            
            // 空格子继续展开
            if (cells[r, c].AdjacentMines == 0)
            {
                foreach (var (nr, nc) in GetNeighborPositions(r, c, rows, cols))
                {
                    if (!revealed[nr, nc] && !cells[nr, nc].IsMine)
                    {
                        queue.Enqueue((nr, nc));
                    }
                }
            }
        }
    }
    
    /// <summary>
    /// 子集规约算法
    /// </summary>
    private bool ApplySubsetReduction(Cell[,] cells, bool[,] revealed, bool[,] flagged, int rows, int cols)
    {
        bool progress = false;
        var constraints = new List<Constraint>();
        
        // 收集所有约束
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                if (!revealed[r, c] || cells[r, c].IsMine) continue;
                
                int number = cells[r, c].AdjacentMines;
                if (number == 0) continue;
                
                var neighbors = GetNeighborPositions(r, c, rows, cols).ToList();
                var hidden = neighbors.Where(n => !revealed[n.r, n.c] && !flagged[n.r, n.c]).ToList();
                var flags = neighbors.Count(n => flagged[n.r, n.c]);
                
                if (hidden.Count > 0)
                {
                    constraints.Add(new Constraint
                    {
                        Cells = hidden.Select(h => (h.r, h.c)).ToHashSet(),
                        MineCount = number - flags
                    });
                }
            }
        }
        
        // 子集规约
        for (int i = 0; i < constraints.Count; i++)
        {
            for (int j = 0; j < constraints.Count; j++)
            {
                if (i == j) continue;
                
                var a = constraints[i];
                var b = constraints[j];
                
                // 如果A是B的子集
                if (a.Cells.IsSubsetOf(b.Cells))
                {
                    var diff = b.Cells.Except(a.Cells).ToList();
                    int diffMines = b.MineCount - a.MineCount;
                    
                    // 差集都是安全的
                    if (diffMines == 0)
                    {
                        foreach (var (r, c) in diff)
                        {
                            RevealCell(cells, revealed, r, c);
                            progress = true;
                        }
                    }
                    // 差集都是地雷
                    else if (diffMines == diff.Count)
                    {
                        foreach (var (r, c) in diff)
                        {
                            flagged[r, c] = true;
                            progress = true;
                        }
                    }
                }
            }
        }
        
        return progress;
    }
    
    /// <summary>
    /// 获取相邻位置
    /// </summary>
    private IEnumerable<(int r, int c)> GetNeighborPositions(int row, int col, int rows, int cols)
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
                    yield return (nr, nc);
                }
            }
        }
    }
    
    private class Constraint
    {
        public HashSet<(int r, int c)> Cells { get; set; } = new();
        public int MineCount { get; set; }
    }
}
