using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

using Point = System.Windows.Point;
using Size = System.Windows.Size;

namespace To_Do.Controls
{
    /// <summary>
    /// 拖拽时显示的虚影装饰器
    /// </summary>
    public class DragAdorner : Adorner
    {
        private readonly UIElement _child;
        private Point _offset;
        private Point _position;

        public DragAdorner(UIElement adornedElement, UIElement draggedElement, Point offset)
            : base(adornedElement)
        {
            _offset = offset;
            
            // 创建拖拽元素的视觉副本
            var brush = new VisualBrush(draggedElement)
            {
                Opacity = 0.7,
                Stretch = Stretch.None,
                AlignmentX = AlignmentX.Left,
                AlignmentY = AlignmentY.Top
            };

            var rect = new System.Windows.Shapes.Rectangle
            {
                Width = draggedElement.RenderSize.Width,
                Height = draggedElement.RenderSize.Height,
                Fill = brush,
                IsHitTestVisible = false
            };

            // 添加阴影效果
            rect.Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = 15,
                ShadowDepth = 5,
                Opacity = 0.4,
                Direction = 315
            };

            _child = rect;
            IsHitTestVisible = false;
        }

        /// <summary>
        /// 更新虚影位置
        /// </summary>
        public void UpdatePosition(Point position)
        {
            _position = position;
            InvalidateVisual();
        }

        protected override int VisualChildrenCount => 1;

        protected override Visual GetVisualChild(int index) => _child;

        protected override Size MeasureOverride(Size constraint)
        {
            _child.Measure(constraint);
            return _child.DesiredSize;
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            _child.Arrange(new Rect(_child.DesiredSize));
            return finalSize;
        }

        public override GeneralTransform GetDesiredTransform(GeneralTransform transform)
        {
            var result = new GeneralTransformGroup();
            result.Children.Add(base.GetDesiredTransform(transform));
            result.Children.Add(new TranslateTransform(_position.X - _offset.X, _position.Y - _offset.Y));
            return result;
        }
    }
}