using System.Runtime.InteropServices;
using System.Text;

namespace SimpleRadioPlayer;

/// <summary>
/// Błąd startu silnika dźwięku. Musi być widoczny cały czas: komunikat w pasku stanu znika przy
/// pierwszym innym komunikacie, a okno dialogowe przy starcie bywa pokazywane, zanim okno główne
/// jest widoczne (wtedy MessageBox się nie pojawia). Szczegóły trafiają do pliku blad-silnika.txt.
/// </summary>
partial class GlowneOkno
{
    string? _bladSilnika;                // opis dla użytkownika — trzymany w panelu zamiast tytułu utworu
    string? _plikRaportuSilnika;
    bool _bladSilnikaDoPokazania;        // okno było ukryte — okno dialogowe po jego pokazaniu

    void PokazBladSilnika(Exception ex)
    {
        string folderVlc = Path.Combine(AppContext.BaseDirectory, "libvlc");
        bool brakFolderu = !Directory.Exists(folderVlc);
        _bladSilnika = brakFolderu
            ? "Brak folderu libvlc obok programu — rozpakuj całe archiwum ZIP i uruchom program z rozpakowanego folderu."
            : "Nie udało się uruchomić silnika dźwięku (LibVLC). Szczegóły: Pomoc → Błąd silnika dźwięku.";
        _plikRaportuSilnika = ZapiszRaportSilnika(ex, folderVlc);
        OdswiezPanel();
        UstawStatus("Silnik dźwięku nie działa" + (_plikRaportuSilnika != null ? " — raport: " + _plikRaportuSilnika : ""));
        _miBladSilnika.Visible = true;
        _tray.Text = "Simple Radio Player — silnik dźwięku nie działa";

        if (Visible) BeginInvoke(PokazOknoBleduSilnika);
        else _bladSilnikaDoPokazania = true;
    }

    void PokazOknoBleduSilnika()
    {
        _bladSilnikaDoPokazania = false;
        if (_bladSilnika == null) return;
        var odp = MessageBox.Show(this,
            _bladSilnika + "\n\n" +
            "Najczęstsze przyczyny:\n" +
            "• program uruchomiony prosto z archiwum ZIP, bez rozpakowania,\n" +
            "• skopiowany sam plik exe, bez folderu libvlc,\n" +
            "• program antywirusowy zablokował lub usunął pliki z folderu libvlc.\n\n" +
            (_plikRaportuSilnika != null ? $"Szczegóły zapisano w pliku:\n{_plikRaportuSilnika}\n\nOtworzyć ten plik?" : ""),
            "Silnik dźwięku nie wystartował",
            _plikRaportuSilnika != null ? MessageBoxButtons.YesNo : MessageBoxButtons.OK,
            MessageBoxIcon.Error);
        if (odp == DialogResult.Yes && _plikRaportuSilnika != null) OtworzAdres(_plikRaportuSilnika);
    }

    /// <summary>Raport do pliku obok ustawień, a gdy tam nie da się pisać — w folderze tymczasowym.</summary>
    string? ZapiszRaportSilnika(Exception ex, string folderVlc)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Simple Radio Player {AktualizacjeProgramu.BiezacaWersja.ToString(3)} — błąd startu silnika dźwięku");
        sb.AppendLine($"Data: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine($"Windows: {Environment.OSVersion.VersionString}, system {RuntimeInformation.OSArchitecture}, program {RuntimeInformation.ProcessArchitecture}");
        sb.AppendLine($".NET: {RuntimeInformation.FrameworkDescription}");
        sb.AppendLine($"Folder programu: {AppContext.BaseDirectory}");
        sb.AppendLine($"Folder libvlc: {(Directory.Exists(folderVlc) ? "jest" : "BRAK")}");
        if (Directory.Exists(folderVlc))
        {
            foreach (var arch in Directory.GetDirectories(folderVlc))
            {
                string wtyczki = Path.Combine(arch, "plugins");
                int liczba = Directory.Exists(wtyczki) ? Directory.GetFiles(wtyczki, "*.dll", SearchOption.AllDirectories).Length : 0;
                sb.AppendLine($"  {Path.GetFileName(arch)}: libvlc.dll {(File.Exists(Path.Combine(arch, "libvlc.dll")) ? "jest" : "BRAK")}, " +
                              $"libvlccore.dll {(File.Exists(Path.Combine(arch, "libvlccore.dll")) ? "jest" : "BRAK")}, " +
                              $"wtyczek: {liczba}, plugins.dat {(File.Exists(Path.Combine(wtyczki, "plugins.dat")) ? "jest" : "brak")}");
            }
        }
        sb.AppendLine($"LibVLCSharp.dll obok programu: {(File.Exists(Path.Combine(AppContext.BaseDirectory, "LibVLCSharp.dll")) ? "jest" : "brak (wersja z jednym plikiem ma ją w środku)")}");
        sb.AppendLine();
        sb.AppendLine(ex.ToString());

        foreach (var folder in new[] { Path.GetDirectoryName(_konf.Sciezka), Path.GetTempPath() })
        {
            if (folder == null) continue;
            try
            {
                string plik = Path.Combine(folder, "blad-silnika.txt");
                File.WriteAllText(plik, sb.ToString(), new UTF8Encoding(true));
                return plik;
            }
            catch { }
        }
        return null;
    }
}
