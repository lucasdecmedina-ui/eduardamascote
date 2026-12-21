using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace EduardaMascote;

internal static class MotionChecks
{
    internal static void Check()
    {
        void Require(bool ok,string message){if(!ok)throw new Exception(message);}
        double reference=0;
        foreach(int hz in new[]{30,60,144})
        {
            var f=new Flight();
            f.Begin(570,1,42);
            double time=0;
            for(int t=0;t<hz*10;t++)
            {
                double before=f.HeightLeft,speed=f.Speed;
                bool end=f.Step(1.0/hz,1);time+=1.0/hz;
                Require(f.HeightLeft<=before && f.HeightLeft>=0 && Math.Abs(speed-f.Speed)<65,"braking");
                Require(f.Opening>=0&&f.Opening<=1 && f.Frame>=192&&f.Frame<=211,"chute pose");
                if(end)break;
            }
            Require(f.HeightLeft==0&&f.Speed<67&&time>5&&time<8,"touchdown");
            if(reference>0)Require(Math.Abs(reference-time)<.07,"variable frame time");
            reference=time;
        }
        foreach(double scale in new[]{.7,1,1.4})
        foreach(double high in new[]{72,86,120,740})
        {
            var f=new Flight();f.Begin(scale*high,scale,-100,0,480);
            Require(f.Leaf==(high>=86),"drop threshold");
            for(int n=0;n<1100;n++)
            {
                bool done=f.Step(.016,scale);
                Require(f.Sway>=0 && f.Sway<480,"desktop edge");
                if(done)break;
            }
            Require(f.HeightLeft==0,"descent");
        }
        CheckUpdate();
        bool dressed=false;
        var ui=new Armario(new int[12],i=>i<96?Extras.Base[i]:i<192?Extras.Frames[i-96]:Glide.Frames[i-192],
            v=>dressed=Wardrobe.Valid(v)&&v[0]==10&&v[2]==3,false);
        ui.Verify();
        Require(dressed,"closet apply");
        var panel=(FrameworkElement)ui.Content;
        panel.Measure(new Size(713,578));panel.Arrange(new Rect(0,0,713,578));panel.UpdateLayout();
        var snap=new RenderTargetBitmap(713,578,96,96,PixelFormats.Pbgra32);
        snap.Render(panel);Save(snap,"armario.jpg");ui.Close();
    }
    internal static void Save(BitmapSource bmp,string name)
    {
        var encoder=new JpegBitmapEncoder{QualityLevel=90};encoder.Frames.Add(BitmapFrame.Create(bmp));
        using var output=File.Create(name);encoder.Save(output);
    }

    private static void CheckUpdate()
    {
        var folder=Directory.CreateTempSubdirectory("eduarda-update-").FullName;
        string sample=Path.Combine(folder,"source"),prefs=Path.Combine(folder,"visual.json");
        File.WriteAllText(sample,"old");File.WriteAllText(prefs,"visual");
        Update.Install(sample,folder);
        File.WriteAllText(sample,"new");Update.Install(sample,folder);
        var output=Path.Combine(folder,"EduardaMascote.exe");
        string backup=Directory.GetFiles(folder,"*.bak").Single();
        if(File.ReadAllText(output)!="new"||File.ReadAllText(prefs)!="visual"||File.ReadAllText(backup)!="old")
            throw new Exception("upgrade");
        foreach(string file in new[]{output,backup,sample,prefs})File.Delete(file);
        Directory.Delete(folder);
    }
}
