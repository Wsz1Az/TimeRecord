using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

using Point = System.Windows.Point;
using Brushes = System.Windows.Media.Brushes;
using Rectangle = System.Windows.Shapes.Rectangle;
using Color = System.Windows.Media.Color;

namespace To_Do.Controls
{
    /// <summary>
    /// 拖拽时跟随鼠标的虚影窗口
    /// </summary>
    public class DragDropWindow : Window
    {
        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out POINT lpPoint);

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

        private readonly double _offsetX;
        private readonly double _offsetY;

        public DragDropWindow(UIElement draggedElement, Point offset)
        {
            _offsetX = offset.X;
            _offsetY = offset.Y;

            // 窗口设置
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            IsHitTestVisible = false;
            
            // 创建内容
            var content = CreateDragVisual(draggedElement);
            Content = content;
            
            // 设置大小
            Width = draggedElement.RenderSize.Width + 30;
            Height = draggedElement.RenderSize.Height + 30;
            
            // 初始位置
            Loaded += (s, e) => UpdatePosition();
        }

        private UIElement CreateDragVisual(UIElement source)
        {
            var brush = new VisualBrush(source)
            {
                Opacity = 0.8,
                Stretch = Stretch.None,
                AlignmentX = AlignmentX.Left,
                AlignmentY = AlignmentY.Top
            };

            var rect = new Rectangle
            {
                Width = source.RenderSize.Width,
                Height = source.RenderSize.Height,
                Fill = brush,
                RadiusX = 10,
                RadiusY = 10,
                Effect = new DropShadowEffect
                {
                    Color = Color.FromRgb(124, 58, 237), // 紫色阴影
                    BlurRadius = 20,
                    ShadowDepth = 0,
                    Opacity = 0.6
                }
            };

            var container = new Grid
            {
                Margin = new Thickness(15)
            };
            container.Children.Add(rect);

            return container;
        }

        public void UpdatePosition()
        {
            if (GetCursorPos(out POINT point))
            {
                // 获取 DPI 缩放
                var dpiScale = VisualTreeHelper.GetDpi(this);
                double scaleX = 96.0 / dpiScale.PixelsPerInchX;
                double scaleY = 96.0 / dpiScale.PixelsPerInchY;

                Left = point.X * scaleX - _offsetX - 15;
                Top = point.Y * scaleY - _offsetY - 15;
            }
        }
    }
}