using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using MasterMinesweeper.Models;
using MasterMinesweeper.ViewModels;

namespace MasterMinesweeper;

public partial class MainWindow : Window
{
    private MainViewModel ViewModel => (MainViewModel)DataContext;
    
    // 渲染缓存
    private Border[,]? _cellBorders;
    private RenderState[,]? _lastRenderStates;
    private int _currentRows;
    private int _currentCols;
    
    // 用于脏检查的状态结构
    private struct RenderState
    {
        public CellState State;
        public bool IsMine;
        public int AdjacentMines;
        public bool IsHintedSafe;
        public bool IsHintedMine;
        
        public bool Matches(Cell cell)
        {
            return State == cell.State &&
                   IsMine == cell.IsMine &&
                   AdjacentMines == cell.AdjacentMines &&
                   IsHintedSafe == cell.IsHintedSafe &&
                   IsHintedMine == cell.IsHintedMine;
        }
        
        public static RenderState FromCell(Cell cell)
        {
            return new RenderState
            {
                State = cell.State,
                IsMine = cell.IsMine,
                AdjacentMines = cell.AdjacentMines,
                IsHintedSafe = cell.IsHintedSafe,
                IsHintedMine = cell.IsHintedMine
            };
        }
    }
    
    public MainWindow()
    {
        InitializeComponent();
        
        // 订阅游戏板变化以更新显示
        ViewModel.GameBoard.BoardChanged += UpdateGameBoard;
        ViewModel.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(ViewModel.GameBoard))
            {
                ViewModel.GameBoard.BoardChanged += UpdateGameBoard;
                RebuildGameBoard();
            }
        };
        
        RebuildGameBoard();
    }
    
    /// <summary>
    /// 重建游戏板（仅切换难度或新游戏时调用）
    /// </summary>
    private void RebuildGameBoard()
    {
        Dispatcher.Invoke(() =>
        {
            var board = ViewModel.GameBoard;
            
            // 如果尺寸相同，只需重置状态并更新
            if (_cellBorders != null && _currentRows == board.Rows && _currentCols == board.Columns)
            {
                // 重置所有缓存状态以强制更新
                for (int r = 0; r < board.Rows; r++)
                    for (int c = 0; c < board.Columns; c++)
                        _lastRenderStates![r, c] = new RenderState { State = (CellState)(-1) }; // 无效状态
                
                UpdateGameBoard();
                return;
            }
            
            _currentRows = board.Rows;
            _currentCols = board.Columns;
            _cellBorders = new Border[board.Rows, board.Columns];
            _lastRenderStates = new RenderState[board.Rows, board.Columns];
            
            GameBoardGrid.Rows = board.Rows;
            GameBoardGrid.Columns = board.Columns;
            GameBoardGrid.Children.Clear();
            
            for (int r = 0; r < board.Rows; r++)
            {
                for (int c = 0; c < board.Columns; c++)
                {
                    var cellBorder = CreateCellButton(r, c);
                    _cellBorders[r, c] = cellBorder;
                    
                    // 初始化为无效状态以确保第一次Update会渲染
                    _lastRenderStates[r, c] = new RenderState { State = (CellState)(-1) };
                    
                    GameBoardGrid.Children.Add(cellBorder);
                }
            }
            
            UpdateGameBoard();
        });
    }
    
    /// <summary>
    /// 更新游戏板显示（高性能模式：只更新变化的格子）
    /// </summary>
    private void UpdateGameBoard()
    {
        Dispatcher.Invoke(() =>
        {
            if (_cellBorders == null || _lastRenderStates == null) return;
            
            var board = ViewModel.GameBoard;
            
            for (int r = 0; r < board.Rows; r++)
            {
                for (int c = 0; c < board.Columns; c++)
                {
                    var cell = board.Cells[r, c];
                    
                    // 脏检查：如果状态未变，跳过UI更新
                    if (_lastRenderStates[r, c].Matches(cell))
                    {
                        continue;
                    }
                    
                    var border = _cellBorders[r, c];
                    var content = (TextBlock)border.Child;
                    
                    // 更新背景
                    border.Background = GetCellBackground(cell);
                    
                    // 更新内容
                    if (cell.IsRevealed)
                    {
                        if (cell.IsMine)
                        {
                            content.Text = "💣";
                            content.Foreground = Brushes.White;
                        }
                        else if (cell.AdjacentMines > 0)
                        {
                            content.Text = cell.AdjacentMines.ToString();
                            content.Foreground = GetNumberBrush(cell.AdjacentMines);
                        }
                        else
                        {
                            content.Text = "";
                        }
                    }
                    else if (cell.IsFlagged)
                    {
                        content.Text = "🚩";
                        content.Foreground = Brushes.White;
                    }
                    else
                    {
                        content.Text = "";
                    }
                    
                    // 更新缓存状态
                    _lastRenderStates[r, c] = RenderState.FromCell(cell);
                }
            }
        });
    }
    
    /// <summary>
    /// 创建格子按钮（只创建一次，后续只更新状态）
    /// </summary>
    private Border CreateCellButton(int row, int col)
    {
        var border = new Border
        {
            Width = 28,
            Height = 28,
            Margin = new Thickness(0, 0, 1, 1),  // 只有右边和下边有1像素间距
            CornerRadius = new CornerRadius(0),  // 移除圆角，确保边缘精确
            Cursor = Cursors.Hand,
            Background = new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55)),
            UseLayoutRounding = true,
            SnapsToDevicePixels = true
        };
        
        var content = new TextBlock
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            FontSize = 14,
            FontWeight = FontWeights.Bold
        };
        
        border.Child = content;

        // 设置变换中心和初始变换
        border.RenderTransformOrigin = new Point(0.5, 0.5);
        border.RenderTransform = new ScaleTransform();
        
        // 动画方法
        void AnimateScale(double to, double durationMs, IEasingFunction? easing = null)
        {
            var scale = (ScaleTransform)border.RenderTransform;
            var anim = new DoubleAnimation(to, TimeSpan.FromMilliseconds(durationMs));
            if (easing != null) anim.EasingFunction = easing;
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, anim);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, anim);
        }
        
        // 直接重置缩放（无动画）
        void ResetScale()
        {
            var scale = (ScaleTransform)border.RenderTransform;
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            scale.ScaleX = 1.0;
            scale.ScaleY = 1.0;
        }

        // 事件处理
        border.PreviewMouseLeftButtonDown += (s, e) =>
        {
             AnimateScale(0.85, 100);
        };

        border.PreviewMouseLeftButtonUp += (s, e) =>
        {
             AnimateScale(1.0, 500, new ElasticEase { EasingMode = EasingMode.EaseOut, Oscillations = 1, Springiness = 5 });
        };
        
        border.MouseLeftButtonDown += (s, e) =>
        {
            if (e.RightButton == MouseButtonState.Pressed)
            {
                ViewModel.ChordReveal(row, col);
            }
            else
            {
                ViewModel.RevealCell(row, col);
            }
        };
        
        border.MouseRightButtonDown += (s, e) =>
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                ViewModel.ChordReveal(row, col);
            }
            else
            {
                ViewModel.ToggleFlag(row, col);
            }
        };
        
        border.MouseEnter += (s, e) =>
        {
            var cell = ViewModel.GameBoard.Cells[row, col];
            if (!cell.IsRevealed)
            {
                border.Background = new SolidColorBrush(Color.FromRgb(0x4b, 0x55, 0x63));
            }
        };
        
        border.MouseLeave += (s, e) =>
        {
            var cell = ViewModel.GameBoard.Cells[row, col];
            border.Background = GetCellBackground(cell);
            // 鼠标离开时重置缩放，防止鼠标回弹问题导致格子卡在缩小状态
            ResetScale();
        };
        
        return border;
    }
    
    /// <summary>
    /// 获取格子背景色
    /// </summary>
    private Brush GetCellBackground(Cell cell)
    {
        if (cell.IsHintedSafe)
            return new SolidColorBrush(Color.FromArgb(0x60, 0x22, 0xc5, 0x5e));
        if (cell.IsHintedMine)
            return new SolidColorBrush(Color.FromArgb(0x60, 0xef, 0x44, 0x44));
        
        return cell.State switch
        {
            CellState.Hidden => new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55)),
            CellState.Flagged => new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55)),
            CellState.Revealed when cell.IsMine => new SolidColorBrush(Color.FromRgb(0xdc, 0x26, 0x26)),
            CellState.Revealed => new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69)),
            _ => new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55))
        };
    }
    
    /// <summary>
    /// 获取数字对应的颜色
    /// </summary>
    private Brush GetNumberBrush(int number)
    {
        return number switch
        {
            1 => new SolidColorBrush(Color.FromRgb(0x22, 0xd3, 0xee)),
            2 => new SolidColorBrush(Color.FromRgb(0x22, 0xc5, 0x5e)),
            3 => new SolidColorBrush(Color.FromRgb(0xef, 0x44, 0x44)),
            4 => new SolidColorBrush(Color.FromRgb(0x3b, 0x82, 0xf6)),
            5 => new SolidColorBrush(Color.FromRgb(0xf9, 0x73, 0x16)),
            6 => new SolidColorBrush(Color.FromRgb(0x14, 0xb8, 0xa6)),
            7 => new SolidColorBrush(Color.FromRgb(0x1e, 0x29, 0x3b)),
            8 => new SolidColorBrush(Color.FromRgb(0x6b, 0x72, 0x80)),
            _ => new SolidColorBrush(Colors.White)
        };
    }
    
    /// <summary>
    /// 键盘事件处理
    /// </summary>
    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F2)
        {
            ViewModel.NewGame();
        }
    }
}
