using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Media;
using MasterMinesweeper.Models;
using MasterMinesweeper.Services;

namespace MasterMinesweeper.ViewModels;

/// <summary>
/// 简单的命令实现
/// </summary>
public class RelayCommand : ICommand
{
    private readonly Action<object?> _execute;
    private readonly Func<object?, bool>? _canExecute;

    public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public bool CanExecute(object? parameter) => _canExecute?.Invoke(parameter) ?? true;
    public void Execute(object? parameter) => _execute(parameter);
}

/// <summary>
/// 主视图模型
/// </summary>
public class MainViewModel : INotifyPropertyChanged
{
    private readonly SolvabilityEngine _solvabilityEngine = new();
    private readonly HintEngine _hintEngine = new();
    private readonly DataService _dataService = new();
    private readonly DispatcherTimer _timer;
    
    private GameBoard _gameBoard = new();
    private Difficulty _currentDifficulty = Difficulty.Beginner;
    private int _elapsedSeconds;
    private string _hintMessage = "待命中：逻辑验证确保100%可解。";
    private Leaderboard _leaderboard;
    private GameStats _stats;
    
    public event PropertyChangedEventHandler? PropertyChanged;
    
    private bool _isGameOver;
    private string _gameResultTitle = "";
    private Brush _gameResultBrush = Brushes.Transparent;
    
    public bool IsGameOver
    {
        get => _isGameOver;
        private set { _isGameOver = value; OnPropertyChanged(); }
    }
    
    public string GameResultTitle
    {
        get => _gameResultTitle;
        private set { _gameResultTitle = value; OnPropertyChanged(); }
    }
    
    public Brush GameResultBrush
    {
        get => _gameResultBrush;
        private set { _gameResultBrush = value; OnPropertyChanged(); }
    }
    
    public GameBoard GameBoard
    {
        get => _gameBoard;
        private set { _gameBoard = value; OnPropertyChanged(); }
    }
    
    public Difficulty CurrentDifficulty
    {
        get => _currentDifficulty;
        set
        {
            if (_currentDifficulty != value)
            {
                _currentDifficulty = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsBeginnerSelected));
                OnPropertyChanged(nameof(IsIntermediateSelected));
                OnPropertyChanged(nameof(IsExpertSelected));
                NewGame();
            }
        }
    }
    
    public int ElapsedSeconds
    {
        get => _elapsedSeconds;
        private set { _elapsedSeconds = value; OnPropertyChanged(); }
    }
    
    public string HintMessage
    {
        get => _hintMessage;
        private set { _hintMessage = value; OnPropertyChanged(); }
    }
    
    public bool IsBeginnerSelected => CurrentDifficulty == Difficulty.Beginner;
    public bool IsIntermediateSelected => CurrentDifficulty == Difficulty.Intermediate;
    public bool IsExpertSelected => CurrentDifficulty == Difficulty.Expert;
    
    public bool IsLeaderboardVisible
    {
        get => _isLeaderboardVisible;
        set { _isLeaderboardVisible = value; OnPropertyChanged(); }
    }
    
    private bool _isLeaderboardVisible;
    
    public Leaderboard Leaderboard => _leaderboard;
    public GameStats Stats => _stats;
    
    // 命令
    public ICommand NewGameCommand { get; }
    public ICommand SetDifficultyCommand { get; }
    public ICommand GetHintCommand { get; }
    public ICommand RevealCellCommand { get; }
    public ICommand ToggleFlagCommand { get; }
    public ICommand ChordRevealCommand { get; }
    public ICommand ToggleLeaderboardCommand { get; }
    
    public MainViewModel()
    {
        _leaderboard = _dataService.LoadLeaderboard();
        _stats = _dataService.LoadStats();
        
        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _timer.Tick += (s, e) => ElapsedSeconds++;
        
        NewGameCommand = new RelayCommand(_ => NewGame());
        SetDifficultyCommand = new RelayCommand(param =>
        {
            if (param is string diffStr && Enum.TryParse<Difficulty>(diffStr, out var diff))
            {
                CurrentDifficulty = diff;
            }
        });
        GetHintCommand = new RelayCommand(_ => GetHint());
        RevealCellCommand = new RelayCommand(param =>
        {
            if (param is (int row, int col))
            {
                RevealCell(row, col);
            }
        });
        ToggleFlagCommand = new RelayCommand(param =>
        {
            if (param is (int row, int col))
            {
                ToggleFlag(row, col);
            }
        });
        ChordRevealCommand = new RelayCommand(param =>
        {
            if (param is (int row, int col))
            {
                ChordReveal(row, col);
            }
        });
        ToggleLeaderboardCommand = new RelayCommand(_ => IsLeaderboardVisible = !IsLeaderboardVisible);
        
        GameBoard.GameStateChanged += OnGameStateChanged;
        GameBoard.BoardChanged += () => OnPropertyChanged(nameof(GameBoard));
        
        NewGame();
    }
    
    /// <summary>
    /// 开始新游戏
    /// </summary>
    public void NewGame()
    {
        _timer.Stop();
        ElapsedSeconds = 0;
        IsGameOver = false; // 重置游戏结束状态
        HintMessage = "待命中：逻辑验证确保100%可解。";
        
        GameBoard.Initialize(CurrentDifficulty);
        OnPropertyChanged(nameof(GameBoard));
    }
    
    /// <summary>
    /// 揭示格子
    /// </summary>
    public void RevealCell(int row, int col)
    {
        if (GameBoard.State == GameState.NotStarted)
        {
            // 首次点击，生成可解布局
            GameBoard.GenerateMines(row, col, cells => _solvabilityEngine.IsSolvable(cells, row, col));
            _timer.Start();
        }
        
        GameBoard.ClearHints();
        GameBoard.Reveal(row, col);
    }
    
    /// <summary>
    /// 切换旗帜
    /// </summary>
    public void ToggleFlag(int row, int col)
    {
        GameBoard.ToggleFlag(row, col);
    }
    
    /// <summary>
    /// 双击快开
    /// </summary>
    public void ChordReveal(int row, int col)
    {
        GameBoard.ClearHints();
        GameBoard.ChordReveal(row, col);
    }
    
    /// <summary>
    /// 获取提示
    /// </summary>
    public void GetHint()
    {
        if (GameBoard.State != GameState.Playing) return;
        
        GameBoard.ClearHints();
        var result = _hintEngine.GetHints(GameBoard);
        
        // 应用提示到格子
        foreach (var (row, col) in result.SafeCells)
        {
            GameBoard.Cells[row, col].IsHintedSafe = true;
        }
        foreach (var (row, col) in result.MineCells)
        {
            GameBoard.Cells[row, col].IsHintedMine = true;
        }
        
        HintMessage = result.Message;
        OnPropertyChanged(nameof(GameBoard));
    }
    
    /// <summary>
    /// 游戏状态变化处理
    /// </summary>
    private void OnGameStateChanged(GameState state)
    {
        if (state == GameState.Won || state == GameState.Lost)
        {
            _timer.Stop();
            
            // 记录统计
            _stats.GetStats(CurrentDifficulty).RecordGame(state == GameState.Won, ElapsedSeconds);
            _dataService.SaveStats(_stats);
            
            IsGameOver = true;
            
            if (state == GameState.Won)
            {
                GameResultTitle = "VICTORY";
                GameResultBrush = new SolidColorBrush(Color.FromRgb(0x22, 0xc5, 0x5e)); // Green
                
                // 添加排行榜记录
                _leaderboard.AddEntry(CurrentDifficulty, new LeaderboardEntry
                {
                    PlayerName = "玩家",
                    TimeSeconds = ElapsedSeconds,
                    Date = DateTime.Now
                });
                _dataService.SaveLeaderboard(_leaderboard);
                
                HintMessage = $"🎉 恭喜胜利！用时 {ElapsedSeconds} 秒";
            }
            else
            {
                GameResultTitle = "GAME OVER";
                GameResultBrush = new SolidColorBrush(Color.FromRgb(0xef, 0x44, 0x44)); // Red
                HintMessage = "💥 游戏结束！点击重置按钮重新开始";
            }
        }
        
        OnPropertyChanged(nameof(Stats));
        OnPropertyChanged(nameof(Leaderboard));
    }
    
    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
