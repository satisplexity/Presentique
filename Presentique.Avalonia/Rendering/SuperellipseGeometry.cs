using Avalonia;
using Avalonia.Media;

namespace Presentique.Avalonia.Rendering;

internal readonly record struct SuperellipseGeometry(Size Size, CornerRadius Radii, double Exponent)
{
    private const double Tolerance = 0.025;

    public static SuperellipseGeometry Create(Size size, CornerRadius corners, double smoothing)
    {
        static double Extent(double value) 
            => double.IsFinite(value) 
            ? Math.Clamp(value, 0, float.MaxValue) 
            : 0;

        static double Radius(double value) 
            => double.IsFinite(value) 
            ? Math.Max(0, value) 
            : 0;

        size = new Size((float)Extent(size.Width), (float)Extent(size.Height));
        
        double tl = Radius(corners.TopLeft);
        double tr = Radius(corners.TopRight);
        double br = Radius(corners.BottomRight);
        double bl = Radius(corners.BottomLeft);

        double scale = 1;

        Limit(size.Width, tl, tr);
        Limit(size.Width, bl, br);
        Limit(size.Height, tl, bl);
        Limit(size.Height, tr, br);

        return new(size, 
            new CornerRadius(
                (float)(tl * scale), 
                (float)(tr * scale),
                (float)(br * scale),
                (float)(bl * scale)),
            (float)(2 + smoothing));

        void Limit(double extent, double first, double second)
        {
            double sum = first + second;

            if (sum > extent)
            {
                scale = Math.Min(scale, double.IsInfinity(sum)
                    ? (extent / 2) / (first / 2 + second / 2)
                    : extent / sum);
            }
        }
    }

    public bool Contains(Point point)
    {
        double x = point.X;
        double y = point.Y;
        double right = Size.Width - x;
        double bottom = Size.Height - y;
        double exponent = Exponent;

        return 
            x >= 0 
            && y >= 0 
            && right >= 0 
            && bottom >= 0
            && InsideCorner(x, y, Radii.TopLeft) 
            && InsideCorner(right, y, Radii.TopRight)
            && InsideCorner(right, bottom, Radii.BottomRight) 
            && InsideCorner(x, bottom, Radii.BottomLeft);

        bool InsideCorner(double dx, double dy, double radius)
        {
            return 
                dx >= radius 
                || dy >= radius
                || Math.Pow(1 - dx / radius, exponent) + Math.Pow(1 - dy / radius, exponent) <= 1;
        }
    }

    public Geometry BuildClip()
    {
        if (Radii == default || Size.Width == 0 || Size.Height == 0)
        {
            return new RectangleGeometry(new Rect(Size));
        }

        double width = Size.Width;
        double height = Size.Height;
        double exponent = Exponent;
        double dual = exponent / (exponent - 1);

        var geometry = new StreamGeometry();

        using StreamGeometryContext path = geometry.Open();

        path.BeginFigure(new Point(Radii.TopLeft, 0), true);

        Corner(width - Radii.TopRight, Radii.TopRight, Radii.TopRight, 0);
        Corner(width - Radii.BottomRight, height - Radii.BottomRight, Radii.BottomRight, 1);
        Corner(Radii.BottomLeft, height - Radii.BottomLeft, Radii.BottomLeft, 2);
        Corner(Radii.TopLeft, Radii.TopLeft, Radii.TopLeft, 3);
        
        path.EndFigure(true);
        return geometry;

        void Corner(double cx, double cy, double radius, int rotation)
        {
            Line(1, 0);

            if (radius > 0)
            {
                Subdivide(new Point(1, 0), new Point(0, 1), 0);
            }

            void Line(double x, double y)
            {
                Point offset = rotation switch
                {
                    0 => new Point(y, -x),
                    1 => new Point(x, y),
                    2 => new Point(-y, x),
                    _ => new Point(-x, -y)
                };
                path.LineTo(new Point(cx + radius * offset.X, cy + radius * offset.Y));
            }

            void Subdivide(Point a, Point b, int level)
            {
                double nx = b.Y - a.Y;
                double ny = a.X - b.X;

                double length = Math.Sqrt(nx * nx + ny * ny);
                nx /= length;
                ny /= length;
                
                double support = Math.Pow(Math.Pow(nx, dual) + Math.Pow(ny, dual), 1 / dual);
                
                if (level < 10 && radius * (support - nx * a.X - ny * a.Y) > Tolerance)
                {
                    double x = (a.X + b.X) / 2;
                    double y = (a.Y + b.Y) / 2;
                    double norm = Math.Pow(Math.Pow(x, exponent) + Math.Pow(y, exponent), 1 / exponent);
                    var mid = new Point(x / norm, y / norm);
                    
                    Subdivide(a, mid, level + 1);
                    Subdivide(mid, b, level + 1);
                }
                else
                {
                    Line(b.X, b.Y);
                }
            }
        }
    }
}
