namespace VeterinerKlinigi.Areas.Admin.ViewModels;

/// <summary>Admin paneli ana sayfasında gösterilen özet sayılar.</summary>
public class PanelOzetViewModel
{
    public int KlinikSayisi { get; set; }
    public int UzmanlikSayisi { get; set; }
    public int HizmetSayisi { get; set; }
    public int VeterinerSayisi { get; set; }
    public int BekleyenRandevuSayisi { get; set; }
    public int BugunkuRandevuSayisi { get; set; }
}
