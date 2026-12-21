using System;
using System.Diagnostics;
using System.IO;
using System.Windows;

namespace EduardaMascote;

// A second filename for the same self-contained binary. It installs only
// itself under Documents, with no service, startup task or network fetch.
internal static class Update
{
    internal static bool IsInstaller=>Path.GetFileNameWithoutExtension(Environment.ProcessPath)?.StartsWith("Atualizar-Eduarda-3.4",StringComparison.OrdinalIgnoreCase)==true;

    internal static int Run()
    {
        try
        {
            string folder=Album.Home;
            string target=Path.Combine(folder,"EduardaMascote.exe");
            var prompt="Instalar a Eduarda 3.4 em\n"+target+"?\n\nFeche a mascote antiga antes de continuar. Seus looks e cartelas serão preservados. Se existir uma versão anterior nesse caminho, será feita uma cópia de segurança.";
            if(MessageBox.Show(prompt,"Atualizar Eduarda",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return 0;
            if(File.Exists(target))
            {
                var info=FileVersionInfo.GetVersionInfo(target);
                if(!string.Equals(info.ProductName,"EduardaMascote",StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(info.OriginalFilename,"EduardaMascote.dll",StringComparison.OrdinalIgnoreCase))
                    throw new IOException("O arquivo existente não foi reconhecido como Eduarda Mascote e foi preservado.");
                if(info.ProductMajorPart>3 || (info.ProductMajorPart==3&&info.ProductMinorPart>4))
                    throw new IOException("Já existe uma versão mais recente nessa pasta.");
            }
            Install(Environment.ProcessPath!,folder);
            Process.Start(new ProcessStartInfo(target){WorkingDirectory=folder,UseShellExecute=true});
            return 0;
        }
        catch(Exception ex)
        {
            MessageBox.Show("Não foi possível concluir a instalação.\n"+ex.Message,"Eduarda 3.4",MessageBoxButton.OK,MessageBoxImage.Warning);
            return 1;
        }
    }

    internal static void Install(string source,string folder)
    {
        Directory.CreateDirectory(folder);
        string dest=Path.Combine(folder,"EduardaMascote.exe");
        string id=Guid.NewGuid().ToString("N");
        string stage=Path.Combine(folder,"Eduarda-"+id+".tmp");
        string backup=Path.Combine(folder,"Eduarda-anterior-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+id[..6]+".bak");
        if(File.Exists(dest)&&(File.GetAttributes(dest)&FileAttributes.ReparsePoint)!=0)
            throw new IOException("O destino é um atalho ou link. Nenhum arquivo foi alterado.");
        File.Copy(source,stage,false);
        try
        {
            if(new FileInfo(stage).Length!=new FileInfo(source).Length)throw new IOException("Cópia incompleta.");
            if(File.Exists(dest))File.Replace(stage,dest,backup);
            else File.Move(stage,dest);
        }
        finally{if(File.Exists(stage))File.Delete(stage);}
    }
}
