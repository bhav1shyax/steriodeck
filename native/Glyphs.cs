using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
partial class PanelView
{
    static readonly string[] beams = { "M0,0H2",   "M2,0H4",   "M4,0V3", "M4,3V6",  "M4,6H2",   "M2,6H0",
                                       "M0,6V3",   "M0,3H2",   "M2,3H4", "M0,3V0",  "M0,0L2,3", "M2,0V3",
                                       "M4,0L2,3", "M2,3L0,6", "M2,3V6", "M2,3L4,6" };
    static readonly Geometry[] stars = MakeStars();
    static Geometry[] MakeStars()
    {
        var codes = ("abcghijd abcdefilo abjgfe abcdeflo abjghief abjgh abjgfeid jghicd abloef cdefg jgmp " +
                     "jgfe jgkmcd jgkpcd abcdefgj abjchi abcdefgjp abjchip abjhidef ablo jgcdfe jgmn " +
                     "jgnpcd kmnp kmo abmnef " +
                     "abcdefgjmn cd abcihgfe abcdefhi gichj abjhidef abjghidef abcd abcdefghij abcdejhi")
                        .Split(' ');
        if (codes.Length != 36)
            throw new InvalidOperationException("Character table");
        return codes
            .Select(code =>
                    {
                        var path = Geometry.Parse(String.Join(" ", code.Select(c => beams[c - 'a'])));
                        path.Freeze();
                        return path;
                    })
            .ToArray();
    }
    void StarDisplay(string line)
    {
        var lit = new Pen(C(led), .70) { StartLineCap = PenLineCap.Flat, EndLineCap = PenLineCap.Flat };
        var bloom = new Pen(C("40" + led), 1.1);
        for (int i = 0; i < line.Length; i++)
        {
            int index = alphabet.IndexOf(line[i]);
            if (index < 0 || line[i] == ' ')
                continue;
            var shape = index < 36 ? stars[index] : traces[index];
            g.PushTransform(new MatrixTransform(s.Face == 9 ? .99 : .93, 0, s.Face == 9 ? -.055 : -.095, 1,
                                                (s.Face == 9 ? .65 : 1) + i * 6, .5));
            g.DrawGeometry(null, bloom, shape);
            g.DrawGeometry(null, lit, shape);
            g.Pop();
        }
    }
    static readonly Lazy<Geometry[][]> grids =
        new Lazy<Geometry[][]>(() => new[] { letters, Matrix(1), Matrix(2), Matrix(3) });
    static Geometry[] Matrix(int style)
    {
        var rom = (string[])shapes.Clone();
        if (style == 1)
        {
            rom[0] = "7C1211127C";
            rom[4] = "7F49494949";
            rom[12] = "7F060C067F";
            rom[14] = "3E4141413E";
            rom[17] = "7F09192946";
            rom[26] = "3E4141413E";
            rom[27] = "00427F4000";
        }
        else if (style == 2)
        {
            rom[0] = "7E1111117E";
            rom[2] = "7F41414141";
            rom[3] = "7F4141413E";
            rom[6] = "7F41415171";
            rom[8] = "41417F4141";
            rom[14] = "7F4141417F";
            rom[18] = "4F49494979";
            rom[26] = "7F4141417F";
            rom[28] = "794949494F";
        }
        else
        {
            rom[0] = "7814111478";
            rom[1] = "7F49494936";
            rom[8] = "00417F4100";
            rom[12] = "7F0106017F";
            rom[14] = "3E4141413E";
            rom[20] = "3F4040403F";
            rom[26] = "3E4551493E";
        }
        return rom
            .Select(str =>
                    {
                        var group = new GeometryGroup { FillRule = FillRule.Nonzero };
                        for (int col = 0; col < 5; col++)
                            for (int row = 0; row < 7; row++)
                            {
                                if ((Convert.ToInt32(str.Substring(2 * col, 2), 16) & (1 << row)) == 0)
                                    continue;
                                if (style == 1)
                                    group.Children.Add(
                                        new EllipseGeometry(new Point(col + .45, row + .45), .44, .44));
                                else if (style == 2)
                                    group.Children.Add(
                                        new RectangleGeometry(new Rect(col, row, .94, .77), .09, .09));
                                else
                                    group.Children.Add(
                                        new RectangleGeometry(new Rect(col, row, .8, .96), .18, .18));
                            }
                        group.Freeze();
                        return (Geometry)group;
                    })
            .ToArray();
    }
    void MatrixText(string line)
    {
        int style = s.Face == 12   ? 1
                    : s.Face == 14 ? 2
                    : s.Face == 13 ? 3
                    : s.Face == 8  ? 2
                    : s.Face == 3  ? 1
                    : s.Face == 4  ? 2
                    : s.Face == 7  ? 3
                                   : 0;
        var glow = new Pen(C("24" + led), .46);
        for (int i = 0; i < line.Length; i++)
        {
            int index = alphabet.IndexOf(line[i]);
            if (index < 0)
                continue;
            g.PushTransform(new TranslateTransform(i * 6, 0));
            g.DrawGeometry(C(led), glow, grids.Value[style][index]);
            g.Pop();
        }
    }
}
