using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace ChatWPF
{
    public class SpellingErrorAdorner : Adorner
    {
        private GeometryGroup squigglyGroup;
        public SpellingErrorAdorner(UIElement adornedElement, int errorStart, int errorLength)
            : base(adornedElement)
        {
            TextBox textBox = (TextBox)adornedElement;

            squigglyGroup = new GeometryGroup();

            Rect startRect = textBox.GetRectFromCharacterIndex(errorStart);
            Rect endRect = textBox.GetRectFromCharacterIndex(errorStart + errorLength);

            for (double x = startRect.X; x < endRect.X; x += 6)
            {
                PathFigure figure = new PathFigure();
                figure.StartPoint = new Point(x, startRect.Bottom + 2);

                BezierSegment segment = new BezierSegment(
                    new Point(x + 1.5, startRect.Bottom),
                    new Point(x + 4.5, startRect.Bottom + 4),
                    new Point(x + 6, startRect.Bottom + 2),
                    true);

                PathGeometry geometry = new PathGeometry();
                geometry.Figures.Add(figure);
                geometry.Figures[0].Segments.Add(segment);

                squigglyGroup.Children.Add(geometry);
            }
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            drawingContext.DrawGeometry(null, new Pen(Brushes.Red, 1), squigglyGroup);
        }
    }
}
