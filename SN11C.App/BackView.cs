// -----------------------------------------------------------------------------
// Copyright © 2026 GigaRip LLC.
//
// Licensed under the MIT License or the Apache License, Version 2.0, at your
// option. See LICENSE-MIT and LICENSE-APACHE in the repository root.
//
// SPDX-License-Identifier: MIT OR Apache-2.0
// -----------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Media;

namespace SN11C.App;

/// <summary>
/// The underside of the calculator: the quick-reference label on the molded case, laid
/// out as the HP-11C's is. It has four unit conversions, the ISG and DSE loop counter,
/// the error numbers, where the statistics are kept, and what each two-number function
/// takes and gives. A credit stands where the real label has its notice of compliance.
/// </summary>
internal sealed class BackView : FrameworkElement
{
    private static readonly Brush Ink = Paint.Solid(Paint.White(0.86));
    private const double LineWidth = 1.5;

    private double pixelsPerDip = 1;

    public BackView()
    {
        Width = Metrics.CaseWidth;
        Height = Metrics.CaseHeight;
    }

    protected override HitTestResult HitTestCore(PointHitTestParameters parameters) =>
        new PointHitTestResult(this, parameters.HitPoint);

    protected override void OnRender(DrawingContext context)
    {
        pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        DrawCase(context);
        // The printing leaves more of the sticker bare above it than below, as the real one does.
        context.PushTransform(new TranslateTransform(0, 8));
        DrawBatteryDiagram(context);
        DrawConversions(context);
        DrawCounterBox(context);
        DrawErrorTable(context);
        DrawSumsTable(context);
        DrawFunctionTable(context);
        DrawCredit(context);
        context.Pop();
    }

    // ---- Helpers ----

    /// <summary>The baseline of text whose line box is centred on <paramref name="y"/>.</summary>
    private static double Baseline(Face face, double size, double y) =>
        y - (face.Ascent + face.Descent) * size / 2 + face.Ascent * size;

    private static void Stroke(DrawingContext context, Geometry path, double width = LineWidth) =>
        context.DrawGeometry(null, Paint.Stroke(Ink, width), path);

    private static void Line(DrawingContext context, Brush brush, double width, Point from, Point to) =>
        context.DrawLine(Paint.Stroke(brush, width), from, to);

    // ---- Case ----

    /// <summary>
    /// The label's outline: one sticker, notched at the corners to clear the feet
    /// and stepped at the top left to clear the battery door.
    /// </summary>
    private static readonly Geometry Sticker = MakeSticker();

    private static Geometry MakeSticker()
    {
        // Outer edges line up with the feet's outer edges; each notch clears its foot by 4 points.
        Point[] corners =
        [
            new(10, 110), new(210, 110), new(210, 54), new(714, 54),
            new(714, 110), new(792, 110), new(792, 448), new(714, 448),
            new(714, 522), new(88, 522), new(88, 448), new(10, 448),
        ];
        // Round every corner a little, as a die-cut label has.
        const double radius = 5;
        var geometry = new StreamGeometry();
        using (var sink = geometry.Open())
        {
            var count = corners.Length;
            for (var index = 0; index < count; index++)
            {
                var before = corners[(index + count - 1) % count];
                var corner = corners[index];
                var after = corners[(index + 1) % count];
                var into = corner - before;
                var out_ = after - corner;
                into.Normalize();
                out_.Normalize();
                var start = corner - into * radius;
                var end = corner + out_ * radius;
                if (index == 0) sink.BeginFigure(start, true, true);
                else sink.LineTo(start, true, true);
                var clockwise = into.X * out_.Y - into.Y * out_.X > 0;
                sink.ArcTo(
                    end, new Size(radius, radius), 0, false,
                    clockwise ? SweepDirection.Clockwise : SweepDirection.Counterclockwise, true, true);
            }
        }
        geometry.Freeze();
        return geometry;
    }

    private static void DrawCase(DrawingContext context)
    {
        var size = new Size(Metrics.CaseWidth, Metrics.CaseHeight);
        var body = new Rect(size);
        context.DrawRoundedRectangle(
            Paint.Vertical(Paint.White(0.135), Paint.White(0.115), Paint.White(0.085)), null, body,
            Metrics.CaseRadius, Metrics.CaseRadius);
        Paint.Border(context, Paint.Solid(Paint.White(0.27)), 1, body, Metrics.CaseRadius);

        // The lip along the front edge.
        Line(context, Paint.Solid(Paint.White(0.05)), 1.5, new Point(10, 544), new Point(size.Width - 10, 544));

        // Battery door: it runs up to the top edge, with three grip ridges near the top.
        var door = Paint.Lines(
            false, new Point(89, 0), new Point(89, 16), new Point(94, 16), new Point(94, 106),
            new Point(206, 106), new Point(206, 0));
        context.DrawGeometry(Paint.Solid(Paint.White(0.145)), Paint.Stroke(Paint.Solid(Paint.White(0.04)), 1.5), door);
        for (var index = 0; index < 3; index++)
        {
            var y = 41 + index * 7.0;
            Line(context, Paint.Solid(Paint.White(0.06)), 2.5, new Point(99, y), new Point(201, y));
            Line(context, Paint.Solid(Paint.White(0.22)), 0.7, new Point(99, y + 2), new Point(201, y + 2));
        }

        // Along the top the case slopes away to a thinner edge. The slope catches the
        // light, and ends in a crease that runs the full width, door included, just
        // above the grips.
        const double crease = 33;
        context.PushClip(Paint.Rounded(body, Metrics.CaseRadius));
        context.DrawRectangle(
            Paint.Vertical(Paint.White(1, 0.075), Paint.White(1, 0.03)), null, new Rect(0, 0, size.Width, crease));
        context.Pop();
        Line(context, Paint.Solid(Paint.White(0.05)), 1.5, new Point(1, crease), new Point(size.Width - 1, crease));
        Line(
            context, Paint.Solid(Paint.White(0.2)), 0.7, new Point(1, crease + 1.5),
            new Point(size.Width - 1, crease + 1.5));

        // Rubber feet, one in each corner.
        var rubber = Paint.Vertical(Paint.Rgb(0.20, 0.21, 0.24), Paint.Rgb(0.15, 0.16, 0.18));
        foreach (var foot in new[]
        {
            new Rect(10, 58, 74, 48), new Rect(718, 58, 74, 48), new Rect(10, 452, 74, 48),
            new Rect(718, 452, 74, 48),
        })
        {
            context.DrawRoundedRectangle(rubber, Paint.Stroke(Paint.Solid(Paint.White(0.05)), 1), foot, 4, 4);
        }

        // The printed label: a matte black sticker, darker than the case it is stuck to.
        context.DrawGeometry(Paint.Solid(Paint.White(0.045)), Paint.Stroke(Paint.Solid(Paint.White(0.17)), 0.8), Sticker);
    }

    // ---- Drawing pieces ----

    /// <summary>
    /// One piece of a line of mixed lettering: its font and size, and how far it is
    /// dropped below the line, for subscripts, or raised above it.
    /// </summary>
    private readonly record struct Piece(string Text, Face Face, double Size, double Drop = 0)
    {
        public static Piece Plain(string text, double size = 10) => new(text, Face.LabelBold, size);
        public static Piece Variable(string text, double size = 10) => new(text, Face.LabelBoldOblique, size);
        public static Piece Low(string text, double size = 7) => new(text, Face.LabelBold, size, 3);
        public static Piece High(string text, double size = 7) => new(text, Face.LabelBold, size, -3.5);

        public Span Span => new(Text, Face, Size);
    }

    private static double WidthOf(IEnumerable<Piece> pieces) => pieces.Sum(piece => piece.Span.Width);

    /// <summary>
    /// Draws the pieces one after another along a line. <paramref name="anchor"/> 0 starts
    /// them at the point, 0.5 centers them on it and 1 ends them there. Returns where they ended.
    /// </summary>
    private double Run(DrawingContext context, Piece[] pieces, Point point, double anchor = 0)
    {
        var x = point.X - WidthOf(pieces) * anchor;
        foreach (var piece in pieces)
        {
            x = piece.Span.Draw(
                context, x, Baseline(piece.Face, piece.Size, point.Y + piece.Drop), Ink, pixelsPerDip);
        }
        return x;
    }

    /// <summary>A line with an arrowhead at its far end.</summary>
    private static void Arrow(DrawingContext context, Point start, Point end, double head = 5, double width = 1.2)
    {
        var angle = Math.Atan2(end.Y - start.Y, end.X - start.X);
        var based = new Point(end.X - Math.Cos(angle) * head, end.Y - Math.Sin(angle) * head);
        Stroke(context, Paint.Lines(false, start, based), width);
        context.DrawGeometry(
            Ink, null,
            Paint.Lines(
                true, end,
                new Point(based.X - Math.Sin(angle) * head * 0.5, based.Y + Math.Cos(angle) * head * 0.5),
                new Point(based.X + Math.Sin(angle) * head * 0.5, based.Y - Math.Cos(angle) * head * 0.5)));
    }

    private static void Dashed(DrawingContext context, Geometry path, double width = 1.4)
    {
        var pen = new Pen(Ink, width) { DashStyle = new DashStyle([6 / width, 3.5 / width], 0), DashCap = PenLineCap.Flat };
        pen.Freeze();
        context.DrawGeometry(null, pen, path);
    }

    /// <summary>Part of a circle, from one angle to another, in degrees measured clockwise from the right.</summary>
    private static Geometry Arc(Point center, double radius, double from, double to, bool clockwise)
    {
        Point On(double degrees) => new(
            center.X + radius * Math.Cos(degrees * Math.PI / 180), center.Y + radius * Math.Sin(degrees * Math.PI / 180));
        var swept = clockwise ? to - from : from - to;
        swept = (swept % 360 + 360) % 360;
        var geometry = new StreamGeometry();
        using (var sink = geometry.Open())
        {
            sink.BeginFigure(On(from), false, false);
            sink.ArcTo(
                On(to), new Size(radius, radius), 0, swept > 180,
                clockwise ? SweepDirection.Clockwise : SweepDirection.Counterclockwise, true, true);
        }
        geometry.Freeze();
        return geometry;
    }

    /// <summary>A letter with a bar over it, as the mean is written.</summary>
    private void Barred(DrawingContext context, string letter, Point point, double size = 10)
    {
        Piece[] piece = [Piece.Variable(letter, size)];
        var half = WidthOf(piece) / 2;
        Run(context, piece, point, 0.5);
        Stroke(
            context,
            Paint.Lines(
                false, new Point(point.X - half + 0.5, point.Y - size * 0.42),
                new Point(point.X + half + 0.5, point.Y - size * 0.42)),
            1);
    }

    /// <summary>One thing over another with a line between, centered on the point.</summary>
    private void Fraction(DrawingContext context, Piece[] top, Piece[] bottom, Point point)
    {
        var half = Math.Max(WidthOf(top), WidthOf(bottom)) / 2 + 1;
        Run(context, top, new Point(point.X, point.Y - 5.6), 0.5);
        Run(context, bottom, new Point(point.X, point.Y + 5.4), 0.5);
        Stroke(context, Paint.Lines(false, new Point(point.X - half, point.Y), new Point(point.X + half, point.Y)), 0.9);
    }

    /// <summary>A small key legend in its outlined box, centered on the point.</summary>
    private void Key(DrawingContext context, Piece[] pieces, Point center, double width, double height = 11)
    {
        var rect = new Rect(center.X - width / 2, center.Y - height / 2, width, height);
        Stroke(context, new RectangleGeometry(rect), 1.1);
        Run(context, pieces, new Point(center.X, center.Y + 0.3), 0.5);
    }

    private static Geometry Segment(double x1, double y1, double x2, double y2) =>
        Paint.Lines(false, new Point(x1, y1), new Point(x2, y2));

    // ---- Battery ----

    private void DrawBatteryDiagram(DrawingContext context)
    {
        // The mark beside the cells, with its number.
        var mark = new Rect(38, 149, 25, 25);
        var middle = new Point(mark.X + mark.Width / 2, mark.Y + mark.Height / 2);
        Stroke(context, new EllipseGeometry(mark), 1.3);
        Stroke(context, new EllipseGeometry(new Rect(mark.X + 4, mark.Y + 4, mark.Width - 8, mark.Height - 8)), 1);
        Stroke(context, Arc(middle, 4.5, 200, 20, true), 1);
        Run(context, [Piece.Plain("871B", 7.5)], new Point(mark.Right - 1, mark.Bottom - 3));

        // Three cells side by side, each with a rounded end and its terminal cap.
        for (var index = 0; index < 3; index++)
        {
            var x = 108 + index * 40.0;
            const double top = 131, bottom = 200;
            var cell = new StreamGeometry();
            using (var sink = cell.Open())
            {
                sink.BeginFigure(new Point(x, top), false, true);
                sink.LineTo(new Point(x + 17, top), true, true);
                sink.QuadraticBezierTo(new Point(x + 27, top), new Point(x + 27, top + 11), true, true);
                sink.LineTo(new Point(x + 27, bottom - 11), true, true);
                sink.QuadraticBezierTo(new Point(x + 27, bottom), new Point(x + 17, bottom), true, true);
                sink.LineTo(new Point(x, bottom), true, true);
            }
            Stroke(context, cell, 1.9);
            var cap = new StreamGeometry();
            using (var sink = cap.Open())
            {
                sink.BeginFigure(new Point(x + 27, top + 11), false, false);
                sink.QuadraticBezierTo(new Point(x + 33, top + 11), new Point(x + 33, top + 17), true, true);
                sink.LineTo(new Point(x + 33, bottom - 17), true, true);
                sink.QuadraticBezierTo(new Point(x + 33, bottom - 11), new Point(x + 27, bottom - 11), true, true);
            }
            Stroke(context, cap, 1.5);
        }
        Run(context, [Piece.Plain("#1", 10)], new Point(200, 167), 0.5);
    }

    // ---- Conversions ----

    private void DrawConversions(DrawingContext context)
    {
        var box = new Rect(288, 99, 163, 97);
        Stroke(context, new RectangleGeometry(box), 2.1);
        (string From, string To)[] rows =
            [("cm ÷ 2.54", "in"), ("kg × 2.204622622", "lbm"), ("ℓ ÷ 3.785411784", "gal"), ("°C × 1.8 + 32", "°F")];
        var height = box.Height / rows.Length;
        for (var index = 0; index < rows.Length; index++)
        {
            var y = box.Top + height * (index + 0.5);
            if (index > 0) Stroke(context, Segment(box.Left, y - height / 2, box.Right, y - height / 2), 1.2);
            var end = Run(context, [Piece.Plain(rows[index].From, 12)], new Point(box.Left + 6, y + 0.3));
            Arrow(context, new Point(Math.Max(end + 2, box.Right - 48), y), new Point(box.Right - 31, y), 6, 1.6);
            Run(context, [Piece.Plain(rows[index].To, 12)], new Point(box.Right - 28, y + 0.3));
        }
    }

    // ---- ISG and DSE ----

    /// <summary>
    /// The loop counter in the Index register: what ISG and DSE add or take away, what
    /// they compare with, and which way each goes on to the next line or past it.
    /// </summary>
    private void DrawCounterBox(DrawingContext context)
    {
        var box = new Rect(460, 99, 246, 186);
        Stroke(context, new RectangleGeometry(box), 2.1);
        Run(
            context, [Piece.Plain("R", 11.5), Piece.Low("I", 8), Piece.Plain(" = nnnnn.xxxyy", 11.5)],
            new Point(box.X + box.Width / 2, box.Top + 21), 0.5);

        // The three outcomes, each in its own box.
        (string Change, string Test, double X, double Width)[] outcomes =
        [
            ("nnnnn + yy", "≤ xxx", 470, 69), ("nnnnn ± yy", "> xxx", 547, 72), ("nnnnn − yy", "≤ xxx", 628, 69),
        ];
        double outcomeTop = box.Top + 39.5, outcomeBottom = outcomeTop + 29;
        foreach (var outcome in outcomes)
        {
            var rect = new Rect(outcome.X, outcomeTop, outcome.Width, outcomeBottom - outcomeTop);
            var middle = rect.X + rect.Width / 2;
            Stroke(context, new RectangleGeometry(rect), 1.2);
            Run(context, [Piece.Plain(outcome.Change, 11.5)], new Point(middle, rect.Top + 8.5), 0.5);
            Run(context, [Piece.Plain(outcome.Test, 11.5)], new Point(middle, rect.Top + 20.8), 0.5);
        }

        // Each instruction as a line of a program among its neighbors, with the path
        // that goes on to the next line at its left and the one that skips it at its right.
        double top = outcomeBottom, bottom = box.Bottom - 20;
        const double cell = 21.8;
        foreach (var (name, center) in new[] { ("ISG", 521.5), ("DSE", 647.0) })
        {
            var stack = new Rect(center - 22, bottom - cell * 4, 44, cell * 4);
            Stroke(context, new RectangleGeometry(stack), 1.2);
            for (var index = 1; index < 4; index++)
            {
                var y = stack.Top + cell * index;
                Stroke(context, Segment(stack.Left, y, stack.Right, y), 1.2);
            }
            Key(context, [Piece.Plain(name, 10.5)], new Point(center, stack.Top + cell * 1.5), 31, 15);

            Arrow(context, new Point(center - 38.5, top), new Point(center - 38.5, bottom), 7, 1.4);
            double skip = center + 38.5, from = stack.Top + cell * 2 - 4, to = stack.Top + cell * 3;
            Stroke(context, Segment(skip, top, skip, from), 1.4);
            Dashed(context, Arc(new Point(skip, (from + to) / 2), (to - from) / 2, -90, 90, true), 1.5);
            Arrow(context, new Point(skip, to), new Point(skip, bottom), 7, 1.4);
        }
    }

    // ---- Errors ----

    private void DrawErrorTable(DrawingContext context)
    {
        const double left = 459.5, right = 706, top = 299.5;
        const double number = 506, header = 21, row = 21.7;
        const double size = 11.5;
        Piece[][] errors =
        [
            [Piece.Plain("y ÷ 0,  LN 0, ...", size)],
            [Piece.Plain("(R", size), Piece.Low("n", 8), Piece.Plain(") > 9.999999999 × 10", size), Piece.High("99", 8)],
            [Piece.Plain("Σ Error", size)],
            [Piece.Plain("R > MEM", size)],
            [Piece.Plain("LBL?, GTO > MEM, PRGM > 203", size)],
            [Piece.Plain("> 4 ", size)],
            [Piece.Plain("SF > 1, CF > 1, F? > 1", size)],
        ];
        double rows = top + header, bottom = rows + row * errors.Length;

        Stroke(context, new RectangleGeometry(new Rect(left, top, right - left, bottom - top)), 2.1);
        Stroke(context, Segment(number, top, number, bottom), 1.2);
        Run(context, [Piece.Plain("Error", 11)], new Point((left + number) / 2, top + header / 2 + 0.3), 0.5);
        for (var index = 0; index < errors.Length; index++)
        {
            var lineY = rows + row * index;
            Stroke(context, Segment(left, lineY, right, lineY), 1.2);
            var y = lineY + row / 2 + 0.3;
            Run(context, [Piece.Plain(index.ToString(), size)], new Point((left + number) / 2, y), 0.5);
            var end = Run(context, errors[index], new Point(number + 8, y));
            if (index == 5) Key(context, [Piece.Plain("RTN", 9.5)], new Point(end + 14.5, y - 0.3), 28, 13.5);
        }
    }

    // ---- Statistics registers ----

    private void DrawSumsTable(DrawingContext context)
    {
        var box = new Rect(30, 209.5, 68, 159.5);
        const double header = 20;
        Stroke(context, new RectangleGeometry(box), 2.1);
        Stroke(context, Segment(box.Left, box.Top + header, box.Right, box.Top + header), 1.2);
        Run(context, [Piece.Plain("Σ", 12)], new Point(box.X + box.Width / 2, box.Top + header / 2 + 0.3), 0.5);
        const double size = 11;
        Piece[][] sums =
        [
            [Piece.Variable("n", size)], [Piece.Plain("Σ", size), Piece.Variable("x", size)],
            [Piece.Plain("Σ", size), Piece.Variable("x", size), Piece.High("2")],
            [Piece.Plain("Σ", size), Piece.Variable("y", size)],
            [Piece.Plain("Σ", size), Piece.Variable("y", size), Piece.High("2")],
            [Piece.Plain("Σ", size), Piece.Variable("xy", size)],
        ];
        for (var index = 0; index < sums.Length; index++)
        {
            var y = box.Top + 34 + 22.6 * index;
            // The names start at the left, all but n, which sits beside its arrow.
            var end = index == 0
                ? Run(context, sums[index], new Point(box.Left + 24, y), 1)
                : Run(context, sums[index], new Point(box.Left + 4.5, y));
            Arrow(context, new Point(Math.Max(end + 2.5, box.Left + 29), y), new Point(box.Left + 46, y), 6, 1.6);
            Run(context, [Piece.Plain("R", size), Piece.Low(index.ToString(), 7.5)], new Point(box.Left + 49, y));
        }
    }

    // ---- What the two-number functions take and give ----

    private void DrawFunctionTable(DrawingContext context)
    {
        // The frame around the table and the two pictures beside it.
        var frame = new Rect(108, 209.5, 343, 262.5);
        Stroke(context, new RectangleGeometry(frame), 2.1);

        const double left = 118, top = 228, header = 23.3, row = 22;
        const double keys = 168.5, xs = 232.5, right = 273.5;
        const double bottom = top + header + row * 9;
        Stroke(context, new RectangleGeometry(new Rect(left, top, right - left, bottom - top)), 1.5);
        foreach (var x in new[] { keys, xs }) Stroke(context, Segment(x, top, x, bottom), 1.2);
        Run(context, [Piece.Plain("X", 12.5)], new Point((keys + xs) / 2, top + header / 2 + 0.3), 0.5);
        Run(context, [Piece.Plain("Y", 12.5)], new Point((xs + right) / 2, top + header / 2 + 0.3), 0.5);

        const double size = 11.5, legend = 9.5, tall = 14;
        const double xMiddle = (keys + xs) / 2, yMiddle = (xs + right) / 2, keyMiddle = (left + keys) / 2;
        for (var index = 0; index < 9; index++)
        {
            var lineY = top + header + row * index;
            Stroke(context, Segment(left, lineY, right, lineY), 1.2);
            var y = lineY + row / 2 + 0.3;
            Point xAt = new(xMiddle, y), yAt = new(yMiddle, y), keyAt = new(keyMiddle, y);
            switch (index)
            {
                case 0:
                    Key(context, [Piece.Plain("→P", legend)], keyAt, 28, tall);
                    Run(context, [Piece.Variable("r", size)], xAt, 0.5);
                    Run(context, [Piece.Variable("θ", size)], yAt, 0.5);
                    break;
                case 1:
                    Key(context, [Piece.Plain("→R", legend)], keyAt, 28, tall);
                    Run(context, [Piece.Variable("x", size)], xAt, 0.5);
                    Run(context, [Piece.Variable("y", size)], yAt, 0.5);
                    break;
                case 2:
                    Key(context, [], keyAt, 18, tall);
                    Barred(context, "x", new Point(keyAt.X, keyAt.Y + 0.8), legend);
                    Barred(context, "x", xAt, size);
                    Barred(context, "y", yAt, size);
                    break;
                case 3:
                    Key(context, [Piece.Variable("s", legend)], keyAt, 18, tall);
                    Run(context, [Piece.Variable("s", size), Piece.Low("x", 8)], xAt, 0.5);
                    Run(context, [Piece.Variable("s", size), Piece.Low("y", 8)], yAt, 0.5);
                    break;
                case 4:
                    Key(
                        context, [Piece.Variable("ŷ", legend), Piece.Plain(", ", legend), Piece.Variable("r", legend)],
                        keyAt, 28, tall);
                    Run(context, [Piece.Variable("ŷ", size)], xAt, 0.5);
                    Run(context, [Piece.Variable("r", size)], yAt, 0.5);
                    break;
                case 5:
                    Key(context, [Piece.Plain("L.R.", legend)], keyAt, 30, tall);
                    Run(context, [Piece.Variable("B", size)], xAt, 0.5);
                    Run(context, [Piece.Variable("A", size)], yAt, 0.5);
                    break;
                case 6:
                    Key(context, [Piece.Plain("RCL", 8.5)], new Point(keyAt.X - 11.5, y), 22, tall);
                    Key(context, [Piece.Plain("Σ+", legend)], new Point(keyAt.X + 12.5, y), 21, tall);
                    Run(context, [Piece.Plain("Σ", size), Piece.Variable("x", size)], xAt, 0.5);
                    Run(context, [Piece.Plain("Σ", size), Piece.Variable("y", size)], yAt, 0.5);
                    break;
                case 7:
                    Key(context, [Piece.Plain("%", legend)], keyAt, 20, tall);
                    Fraction(context, [Piece.Variable("x·y", 8.5)], [Piece.Plain("100", 8)], xAt);
                    Run(context, [Piece.Variable("y", size)], yAt, 0.5);
                    break;
                default:
                    Key(context, [Piece.Plain("Δ%", legend)], keyAt, 26, tall);
                    Fraction(
                        context, [Piece.Variable("x−y", 8.5)], [Piece.Variable("y", 8.5)],
                        new Point(xMiddle - 15, y - 0.5));
                    Run(context, [Piece.Plain("× 100", 8.5)], new Point(xMiddle - 2, y));
                    Run(context, [Piece.Variable("y", size)], yAt, 0.5);
                    break;
            }
        }

        // A brace gathers rows and points at the picture of what they work out.
        void Brace(int first, int count, double past)
        {
            double from = top + header + row * first - past, to = from + row * count + past * 2, middle = (from + to) / 2;
            double x = right + 5, curl = Math.Min(6, (to - from) / 4);
            var path = new StreamGeometry();
            using (var sink = path.Open())
            {
                sink.BeginFigure(new Point(x, from), false, false);
                sink.QuadraticBezierTo(new Point(x + 4, from), new Point(x + 4, from + curl), true, true);
                sink.LineTo(new Point(x + 4, middle - curl), true, true);
                sink.QuadraticBezierTo(new Point(x + 4, middle), new Point(x + 8, middle), true, true);
                sink.QuadraticBezierTo(new Point(x + 4, middle), new Point(x + 4, middle + curl), true, true);
                sink.LineTo(new Point(x + 4, to - curl), true, true);
                sink.QuadraticBezierTo(new Point(x + 4, to), new Point(x, to), true, true);
            }
            path.Freeze();
            Stroke(context, path, 1.4);
            Arrow(context, new Point(x + 13, middle), new Point(x + 28, middle), 6, 1.6);
        }

        // Rectangular and polar: r and θ, or x and y, name the same point.
        Brace(0, 2, 3);
        const double plotLeft = 313.5, plotRight = 440;
        const double polarTop = 245.5, polarBottom = 310.5;
        Stroke(
            context,
            Paint.Lines(
                false, new Point(plotLeft, polarTop - 9.5), new Point(plotLeft, polarBottom),
                new Point(plotRight, polarBottom)),
            1.3);
        Dashed(
            context,
            Paint.Lines(
                false, new Point(plotLeft, polarTop), new Point(plotRight, polarTop), new Point(plotRight, polarBottom)));
        Arrow(context, new Point(plotLeft, polarBottom), new Point(plotRight - 1, polarTop + 0.5), 7, 1.3);
        Run(context, [Piece.Variable("x", 10.5)], new Point((plotLeft + plotRight) / 2, polarTop - 9), 0.5);
        Run(context, [Piece.Variable("y", 10.5)], new Point(plotRight - 9, (polarTop + polarBottom) / 2 + 1), 0.5);
        Run(context, [Piece.Variable("r", 10.5)], new Point(plotLeft + 56, polarBottom - 38), 0.5);
        var slope = Math.Atan2(polarBottom - polarTop, plotRight - plotLeft);
        const double radius = 104;
        Stroke(
            context,
            Arc(
                new Point(plotLeft, polarBottom), radius, -0.03 * 180 / Math.PI, (-slope + 0.09) * 180 / Math.PI, false),
            1.2);
        var tip = new Point(plotLeft + radius * Math.Cos(slope - 0.04), polarBottom - radius * Math.Sin(slope - 0.04));
        Arrow(context, new Point(tip.X + 2.8, tip.Y + 6), tip, 6, 1);
        Run(context, [Piece.Variable("θ", 10.5)], new Point(plotLeft + 91, polarBottom - 19), 0.5);

        // Linear regression: the line through the points, its slope A and intercept B.
        Brace(5, 1, 1);
        const double fitTop = 348, fitBottom = 445;
        Stroke(context, Segment(plotLeft, fitTop, plotLeft, fitBottom), 1.3);
        Stroke(context, Segment(plotLeft - 6, fitBottom, plotRight, fitBottom), 1.3);
        Point start = new(plotLeft - 5.5, 439.2), end = new(433.5, 366.6);
        Stroke(context, Paint.Lines(false, start, end), 1.3);
        Point On(double x) => new(x, start.Y + (end.Y - start.Y) * (x - start.X) / (end.X - start.X));
        Point intercept = On(plotLeft), near = On(343), far = On(420);
        foreach (var point in new[] { intercept, near, far }) context.DrawEllipse(Ink, null, point, 2.8, 2.8);
        Dashed(context, Paint.Lines(false, near, new Point(far.X, near.Y), far));
        Run(context, [Piece.Variable("A = y/x", 11)], new Point(361, 375.5), 0.5);
        Run(context, [Piece.Variable("x", 10.5)], new Point((near.X + far.X) / 2, near.Y + 9.5), 0.5);
        Run(context, [Piece.Variable("y", 10.5)], new Point(far.X + 9, (near.Y + far.Y) / 2 + 2), 0.5);
        Run(context, [Piece.Variable("B", 10)], new Point(plotLeft + 14, fitBottom - 7.5), 0.5);
    }

    // ---- Credit ----

    /// <summary>
    /// Where the real label has its notice of compliance: three lines set sideways
    /// between the feet at the right, read from the bottom up. This has two.
    /// </summary>
    private void DrawCredit(DrawingContext context)
    {
        context.PushTransform(new TranslateTransform(721, 343));
        context.PushTransform(new RotateTransform(-90));
        string[] lines = ["\u201CBuilt with admiration and care", "by softwarenerd using AI.\u201D"];
        for (var index = 0; index < lines.Length; index++)
        {
            var span = new Span(lines[index], Face.LabelBold, 9.5, Tracking: 0.7);
            span.Draw(context, index == 0 ? 0 : 5, index * 13 + span.Ascent, Ink, pixelsPerDip);
        }
        context.Pop();
        context.Pop();
    }
}
