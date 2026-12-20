using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace EduardaMascote;

internal static class Atlas
{
    // Rectangles are exclusive on right/bottom. The fifth coordinate pins the
    // actor's centre, not the centre of the combined actor + dog silhouette.
    private static readonly (int L, int T, int R, int B, int Pin)[] Clips = {
        (44,7,168,192,106), (224,10,348,192,286), (404,10,528,192,466), (576,10,698,192,637), (759,10,879,192,819), (939,10,1070,192,999),
        (30,200,153,376,91), (212,200,334,376,273), (395,200,516,376,455), (575,200,697,376,636), (758,200,877,376,817), (939,200,1058,376,998),
        (27,387,167,545,97), (205,384,347,546,276), (384,385,525,539,454), (565,389,706,545,635), (744,389,887,546,815), (931,389,1070,546,1000),
        (27,555,151,729,89), (205,558,331,730,268), (381,558,515,730,448), (562,558,688,731,625), (739,558,873,733,806), (917,558,1075,733,976),
        (26,733,153,909,89), (208,733,334,909,271), (387,733,514,909,450), (569,733,695,909,632), (747,734,875,909,810), (926,735,1064,909,995),
        (24,926,155,1085,89), (202,910,337,1076,269), (378,909,515,1058,446), (554,914,693,1066,623), (738,932,882,1081,810), (925,917,1055,1087,982),
        (23,1095,151,1261,87), (204,1094,333,1262,268), (384,1094,513,1261,448), (561,1097,690,1261,625), (733,1107,870,1261,801), (891,1128,1074,1243,982),
        (8,1280,193,1440,76), (194,1280,366,1443,256), (375,1275,533,1441,441), (552,1273,697,1442,612), (734,1275,880,1441,798), (904,1279,1074,1441,969)
    };

    private static readonly (int L, int T, int R, int B, int Pin)[] Bonus = {
        (30,6,160,194,105), (213,8,340,193,287), (396,7,524,193,471), (572,7,716,193,650), (752,7,894,193,828), (931,8,1072,193,1012),
        (20,207,156,378,100), (202,208,341,378,285), (382,206,525,378,468), (561,207,704,378,648), (743,206,884,378,829), (923,210,1063,378,1014),
        (12,386,152,570,87), (183,396,333,570,275), (359,391,519,570,442), (535,411,679,570,596), (711,412,898,570,773), (918,407,1078,569,973),
        (26,581,157,770,96), (201,586,346,769,278), (378,581,524,770,452), (553,575,704,743,630), (742,587,880,771,806), (926,588,1059,771,995),
        (19,778,168,960,101), (194,786,337,960,279), (374,778,500,960,457), (550,778,682,960,625), (722,784,862,960,810), (905,776,1053,960,999),
        (27,964,149,1118,103), (206,965,332,1118,287), (380,966,518,1118,466), (564,962,688,1118,638), (738,962,879,1118,822), (924,962,1069,1118,1006),
        (28,1119,151,1292,103), (202,1120,338,1292,287), (381,1121,520,1292,459), (558,1121,696,1292,634), (739,1121,874,1292,817), (920,1122,1064,1292,998),
        (15,1299,143,1448,89), (201,1299,329,1448,277), (377,1299,509,1448,455), (558,1295,683,1448,623), (738,1295,880,1444,808), (921,1292,1065,1433,996)
    };

    // Both sheets are portrait. Look for the transparent gaps in the two layouts.
    public static int Identify(BitmapSource sheet)
    {
        if (sheet.PixelWidth==2880 && sheet.PixelHeight==1520) return 96;
        if (sheet.PixelWidth>sheet.PixelHeight) return 12;
        var bgra=new FormatConvertedBitmap(sheet,PixelFormats.Bgra32,null,0);
        var points = new (int X, int Y, int Sign)[] { (951,327,-1), (496,340,-1), (132,405,1), (314,405,1), (665,405,1), (938,509,-1), (457,535,-1), (1029,691,-1), (613,756,1), (236,769,1), (418,769,1), (834,782,1), (41,873,-1), (1003,899,-1), (223,951,1), (405,951,1), (587,964,1), (808,1094,-1), (990,1094,-1), (93,1276,-1), (275,1276,-1), (470,1276,-1), (1016,1276,-1) };
        int score=0;
        var pixel=new byte[4];
        foreach (var p in points)
        {
            bgra.CopyPixels(new Int32Rect(p.X*sheet.PixelWidth/1086,p.Y*sheet.PixelHeight/1448,1,1),pixel,4,0);
            score += p.Sign * (pixel[3] > 110 ? 1 : -1);
        }
        return score < 0 ? 2 : 1;
    }

    internal static void Export(ImageSource[] all, Stream target)
    {
        var drawing = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(drawing,BitmapScalingMode.NearestNeighbor);
        using(var dc=drawing.RenderOpen())
            for(int i=0;i<96;i++) dc.DrawImage(all[i],new Rect(i%12*240,i/12*190,240,190));
        var result=new RenderTargetBitmap(2880,1520,96,96,PixelFormats.Pbgra32);
        result.Render(drawing);
        var encoder=new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(result));
        encoder.Save(target);
    }

    public static ImageSource[] Slice(BitmapSource sheet, int kind)
    {
        int w = sheet.PixelWidth, h = sheet.PixelHeight;
        if (kind==96 && w==2880 && h==1520)
            return Enumerable.Range(0,96).Select(i=>(ImageSource)new CroppedBitmap(sheet,new Int32Rect(i%12*240,i/12*190,240,190))).ToArray();
        if (w < 400 || h < 300 || w > 8192 || h > 8192)
            throw new InvalidDataException("Escolha a cartela PNG original da Eduarda.");
        if (Math.Abs((double)w/h - 4.0/3) < .002 && w%4==0 && h%3==0)
            return Enumerable.Range(0, 12).Select(i => ExtractPose(sheet, i)).ToArray();
        if (Math.Abs((double)w/h - .75) > .002)
            throw new InvalidDataException("Use o PNG completo, 1086 × 1448 ou a versão anterior 1448 × 1086.");
        double k = w/1086.0;
        int S(int n) => (int)Math.Round(n*k);
        var frames = new ImageSource[Clips.Length];
        for (int i = 0; i < Clips.Length; ++i)
        {
            var c = kind==2 ? Bonus[i] : Clips[i];
            var rect = new Int32Rect(S(c.L),S(c.T),S(c.R)-S(c.L),S(c.B)-S(c.T));
            var crop = new CroppedBitmap(sheet,rect);
            crop.Freeze();
            var draw = new DrawingGroup();
            using (var dc = draw.Open())
            {
                dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,240,190));
                // Align soles. Short poses sit lower; no stretching of hands or dog.
                double lift = kind==1 ? (i is 32 or 33 ? 12 : i == 14 ? 5 : 0) : 0;
                if (kind==2 && ((i>=30 && i<=35) || (i>=42 && i<=44)))
                {
                    // The illustrated upper-body actions share a neutral pair of shoes.
                    int bottom = i<36 ? 1116 : 1448;
                    var feet=new CroppedBitmap(sheet,new Int32Rect(S(70),S(1266),S(135)-S(70),S(1292)-S(1266)));
                    dc.DrawImage(feet,new Rect(87,163,65,26));
                    lift=189-165-(c.B-bottom);
                }
                dc.DrawImage(crop,new Rect(120+c.L-c.Pin,189-(c.B-c.T)-lift,c.R-c.L,c.B-c.T));
            }
            var image = new DrawingImage(draw);
            image.Freeze();
            frames[i] = image;
        }
        return frames;
    }

    public static BitmapSource Read(Stream input)
    {
        var png = new PngBitmapDecoder(input,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
        var frame = png.Frames[0];
        frame.Freeze();
        return frame;
    }

    // The approved atlas is staggered. Keep every whole pose, including
    // the hand, floating heart and dog's tail. Feet share a common baseline.
    internal static ImageSource ExtractPose(BitmapSource sheet, int i)
    {
        int w = sheet.PixelWidth / 4, h = sheet.PixelHeight / 3;
        if (sheet.PixelWidth != 1448 || sheet.PixelHeight != 1086)
        {
            var plain = new CroppedBitmap(sheet, new Int32Rect(i % 4 * w, i / 4 * h, w, h));
            plain.Freeze();
            return plain;
        }
        var bounds = Poses[i];
        var rect = new Int32Rect(bounds.Left, bounds.Top, bounds.Right - bounds.Left, bounds.Bottom - bounds.Top);
        var source = new CroppedBitmap(sheet, rect);
        source.Freeze();
        var drawing = new DrawingGroup();
        using (var dc = drawing.Open())
        {
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, 392, 368));
            dc.DrawImage(source, new Rect((392 - rect.Width) / 2.0, 360 - rect.Height, rect.Width, rect.Height));
        }
        var pose = new DrawingImage(drawing);
        pose.Freeze();
        return pose;
    }

    // Exclusive right and bottom bounds, in source pixels.
    private static readonly (int Left, int Top, int Right, int Bottom)[] Poses = {
        (91,0,333,346), (420,0,664,346), (754,0,999,346), (1101,0,1341,346),
        (87,358,326,695), (410,358,655,695), (753,381,1001,695), (1101,384,1366,695),
        (82,700,303,1060), (391,715,668,1073), (693,719,969,1073), (1017,730,1407,1066)
    };


}
