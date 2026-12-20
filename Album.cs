using System;
using System.IO;
using System.Linq;
using System.Windows.Media.Imaging;

namespace EduardaMascote;

internal static class Album
{
    private static readonly string LegacyDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EduardaMascote");
    private static readonly string ExplicitFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Documents", "eduarda");
    public static readonly string Home = Directory.Exists(ExplicitFolder) ? ExplicitFolder
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "eduarda");
    public static readonly string Art = Path.Combine(Home, "Cartelas");
    public static string Name(int kind) => kind switch
    {
        1 => "Eduarda-Movimentos.png", 2 => "Eduarda-Brincadeiras.png", 96 => "Eduarda-96.png", _ => "Eduarda-12.png"
    };

    public static string[] Candidates()
    {
        var files = new[] { Path.Combine(AppContext.BaseDirectory,"Sprites.png"), Path.Combine(LegacyDir,"Sprites.png") }
            .Concat(new[] {12,96,1,2}.SelectMany(k=> new[]{Path.Combine(Extras.Bundle,Name(k)),Path.Combine(AppContext.BaseDirectory,Name(k)),Path.Combine(Home,Name(k)),Path.Combine(Art,Name(k)),Selected(k)}));
        return files.Where(File.Exists).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }
    private static string Selected(int k)
    {
        try
        {
            var name=File.ReadAllText(Path.Combine(LegacyDir,"current-"+k+".txt")).Trim();
            if (name==Path.GetFileName(name) && name.EndsWith(".png",StringComparison.OrdinalIgnoreCase)) return Path.Combine(Art,name);
        }
        catch(IOException) { }
        catch(UnauthorizedAccessException) { }
        return "";
    }

    private static string NewPath(string dir,int kind)
    {
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, Name(kind));
        if (File.Exists(path)) path=Path.Combine(dir,Path.GetFileNameWithoutExtension(path)+"-"+Guid.NewGuid().ToString("N")[..8]+".png");
        return path;
    }
    private static void Save(string path,Action<Stream> write)
    {
        using var file = new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None);
        write(file);
    }
    public static string Keep(BitmapSource sheet,int kind,string? source,string? customFolder=null)
    {
        string dir=customFolder??Art;
        string target;
        if(source!=null && string.Equals(Path.GetDirectoryName(Path.GetFullPath(source)),Path.GetFullPath(dir),StringComparison.OrdinalIgnoreCase))
            target=source;
        else
        {
            target=NewPath(dir,kind);
            Save(target,file=>
            {
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(sheet));
                encoder.Save(file);
            });
        }
        if(customFolder==null)
        {
            Directory.CreateDirectory(LegacyDir);
            File.WriteAllText(Path.Combine(LegacyDir,"current-"+kind+".txt"),Path.GetFileName(target));
        }
        return target;
    }
    internal static string Export(System.Windows.Media.ImageSource[] all,string? customFolder=null)
    {
        var path=NewPath(customFolder??Art,96);
        Save(path,s=>Atlas.Export(all,s));
        return path;
    }
}
