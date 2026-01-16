using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using MasterMinesweeper.Models;

namespace MasterMinesweeper.Converters;

/// <summary>
/// 根据数字返回对应颜色
/// </summary>
public class NumberToColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is int number)
        {
            return number switch
            {
                1 => new SolidColorBrush(Color.FromRgb(0x22, 0xd3, 0xee)), // 青色
                2 => new SolidColorBrush(Color.FromRgb(0x22, 0xc5, 0x5e)), // 绿色
                3 => new SolidColorBrush(Color.FromRgb(0xef, 0x44, 0x44)), // 红色
                4 => new SolidColorBrush(Color.FromRgb(0x3b, 0x82, 0xf6)), // 蓝色
                5 => new SolidColorBrush(Color.FromRgb(0xf9, 0x73, 0x16)), // 橙色
                6 => new SolidColorBrush(Color.FromRgb(0x14, 0xb8, 0xa6)), // 青绿
                7 => new SolidColorBrush(Color.FromRgb(0x1e, 0x29, 0x3b)), // 深色
                8 => new SolidColorBrush(Color.FromRgb(0x6b, 0x72, 0x80)), // 灰色
                _ => new SolidColorBrush(Colors.White)
            };
        }
        return new SolidColorBrush(Colors.White);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

/// <summary>
/// 格子状态到背景色转换器
/// </summary>
public class CellStateToBackgroundConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length >= 4 &&
            values[0] is CellState state &&
            values[1] is bool isHintedSafe &&
            values[2] is bool isHintedMine &&
            values[3] is bool isMine)
        {
            // 提示颜色优先
            if (isHintedSafe)
                return new SolidColorBrush(Color.FromArgb(0x40, 0x22, 0xc5, 0x5e));
            if (isHintedMine)
                return new SolidColorBrush(Color.FromArgb(0x40, 0xef, 0x44, 0x44));
            
            return state switch
            {
                CellState.Hidden => new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55)),
                CellState.Flagged => new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55)),
                CellState.Revealed when isMine => new SolidColorBrush(Color.FromRgb(0xef, 0x44, 0x44)),
                CellState.Revealed => new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69)),
                _ => new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55))
            };
        }
        return new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55));
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

/// <summary>
/// 布尔值到可见性转换器
/// </summary>
public class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool b)
        {
            return b ? Visibility.Visible : Visibility.Collapsed;
        }
        return Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

/// <summary>
/// 难度到中文名称转换器
/// </summary>
public class DifficultyToNameConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is Difficulty d)
        {
            return d switch
            {
                Difficulty.Beginner => "初级",
                Difficulty.Intermediate => "中级",
                Difficulty.Expert => "高级",
                _ => "初级"
            };
        }
        return "初级";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

/// <summary>
/// 时间秒数格式化
/// </summary>
public class TimeFormatConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is int seconds)
        {
            return seconds.ToString();
        }
        return "0";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
