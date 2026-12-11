using NPrintingSharePointBridge.Core.Rules;

namespace NPrintingSharePointBridge.Tests;

/// <summary>
/// reports.json'un eski Java kodundaki acquirePath / acquireName / acquirePathPerformans / acquireNamePerformans
/// zincirleriyle aynı sonucu ürettiğini doğrular. Yeni rapor eklerken buraya bir satır eklemeniz önerilir.
/// Dosya adı biçimi: yyyyMMdd_HHmm_RaporAdi[_ek].pdf  (eski kod reportName.substring(14) kullanıyordu).
/// </summary>
public sealed class LegacyBehaviorTests
{
    private readonly ReportMatcher _matcher;
    private readonly UploadPlanBuilder _planBuilder;

    public LegacyBehaviorTests()
    {
        var catalog = new StaticOptionsMonitor<Core.Configuration.ReportCatalogOptions>(TestCatalog.LoadShippedCatalog());
        _matcher = new ReportMatcher(catalog);
        _planBuilder = new UploadPlanBuilder(
            new StaticOptionsMonitor<Core.Configuration.DocumentServiceOptions>(TestCatalog.DocumentService()),
            new FixedTimeProvider(new DateTimeOffset(2024, 12, 10, 7, 0, 0, TimeSpan.Zero)));
    }

    [Theory]
    [InlineData("20241210_0700_BolgelerCBveRM.pdf", "/BolgePerformansRaporlari", "Bölgeler ÇB ve RM Raporu.pdf")]
    [InlineData("20241210_0700_AktifMusteriKucuk.pdf", "/BolgePerformansRaporlari", "Aktif Müşteri Küçük 7500.pdf")]
    [InlineData("20241210_0700_BolgeHedefOnemliKalemler.pdf", "/BolgePerformansRaporlari", "Bölge - Hedef Önemli Kalemler.pdf")]
    [InlineData("20241210_0700_KrediPerformansRaporu.pdf", "/BolgePerformansRaporlari", "Kredi Performans Raporu.pdf")]
    [InlineData("20241210_0700_OzetPerformansRaporu.pdf", "/BolgePerformansRaporlari", "Özet Performans Raporu.pdf")]
    [InlineData("20241210_0700_SiniflamaSonuclariBireyselveKarma.pdf", "/BireyselveKarmaSubelerPerformansRaporlari", "20241210_Sınıflama Sonuçları (Bireysel,Karma).pdf")]
    [InlineData("20241210_0700_SiniflamaSonuclariKurumsal.pdf", "/KurumsalSubelerPerformansRaporlari", "20241210_Sınıflama Sonuçları (Kurumsal).pdf")]
    [InlineData("20241210_0700_SiniflamaSonuclariTicari.pdf", "/TicariSubelerPerformansRaporlari", "20241210_Sınıflama Sonuçları (Ticari).pdf")]
    [InlineData("20241210_0700_SiniflamaSonuclariOzel.pdf", "/OzelSubelerPerformansRaporlari", "20241210_Sınıflama Sonuçları (Özel).pdf")]
    public void Performans_reports_go_to_performans_web_path(string fileName, string expectedPath, string expectedName)
    {
        var plan = BuildPlan(fileName);

        var request = Assert.Single(plan);
        Assert.Equal(TestCatalog.PerformansWebPath, request.WebPath);
        Assert.Equal(expectedPath, request.Path);
        Assert.Equal(expectedName, request.FileName);
        Assert.Equal($"Title|{expectedName}", Assert.Single(request.ExtraParams));
        Assert.True(request.Required);
    }

    [Theory]
    [InlineData("20241210_0700_BolgeRaporu.pdf", "20241210_BolgeRaporu.pdf")]
    [InlineData("20241210_0700_KurumsalSubelerRaporu.pdf", "20241210_KurumsalSubelerRaporu.pdf")]
    [InlineData("20241210_0700_GunlukOzetKarlilik.pdf", "20241210_İş Birimleri Günlük Özet Karlılık.pdf")]
    [InlineData("20241210_0700_KrediMevduatSahaGelisimOzeti.pdf", "20241210_Kredi-Mevduat Saha Gelişim Özeti.pdf")]
    [InlineData("20241210_0700_BolgelerKurumsalTicariOzelSubelerBazindaRaporu.pdf", "20241210_Bölgeler_Ticari Merkezler_Kurumsal - Özel Şubeler Bazında Haftalık Gelişim Raporu.pdf")]
    [InlineData("20241210_0700_IsBirimleriHaftalikGelisim_W49.pdf", "20241210_IsBirimleriHaftalikGelisim_W49.pdf")]
    [InlineData("20241210_0700_IsBirimleriAylikGelisim.pdf", "20241210_İş Birimleri Aylık Gelişim.pdf")]
    [InlineData("20241210_0700_StratejikUrunPrimleri.pdf", "20241210_Stratejik Ürün Primleri.pdf")]
    [InlineData("20241210_0700_TLYPKredilerAnaparaKapamalari.pdf", "20241210_TL&YP Krediler- Anapara Kapamaları.pdf")]
    [InlineData("20241210_0700_IhtiyacTTKHaftalikTrendRaporu_W49.pdf", "20241210_IhtiyacTTKHaftalikTrendRaporu_W49.pdf")]
    public void Standard_reports_use_legacy_file_names(string fileName, string expectedName)
    {
        var plan = BuildPlan(fileName);

        var request = Assert.Single(plan);
        Assert.Equal(TestCatalog.StandardWebPath, request.WebPath);
        Assert.Equal(expectedName, request.FileName);
    }

    [Theory]
    [InlineData("20241210_0700_GunlukTakipRaporuBolgeler.pdf", "/BolgePerformansRaporlari", "Günlük Takip Raporu_Bölgeler")]
    [InlineData("20241210_0700_GunlukTakipRaporuKurumsalSubeler.pdf", "/KurumsalSubelerPerformansRaporlari", "Günlük Takip Raporu_Kurumsal Şubeler")]
    [InlineData("20241210_0700_GunlukTakipRaporuOzelSubeler.pdf", "/OzelSubelerPerformansRaporlari", "Günlük Takip Raporu_Özel Şubeler")]
    [InlineData("20241210_0700_GunlukTakipRaporuTicariMerkezler.pdf", "/TicariSubelerPerformansRaporlari", "Günlük Takip Raporu_Ticari Merkez")]
    public void Gunluk_takip_reports_go_to_performans_and_optionally_to_standard(string fileName, string perfPath, string name)
    {
        var plan = BuildPlan(fileName);

        Assert.Equal(2, plan.Count);
        Assert.Equal(TestCatalog.PerformansWebPath, plan[0].WebPath);
        Assert.Equal(perfPath, plan[0].Path);
        Assert.Equal(name + ".pdf", plan[0].FileName);
        Assert.True(plan[0].Required);

        Assert.Equal(TestCatalog.StandardWebPath, plan[1].WebPath);
        Assert.Equal("/GunlukYonetimRaporlari/" + name, plan[1].Path);
        Assert.Equal("20241210_" + name + ".pdf", plan[1].FileName);
        Assert.False(plan[1].Required);
    }

    [Theory]
    [InlineData("20241210_0700_BolgeRaporu.pdf", "/GunlukYonetimRaporlari/Haftalık Gelişim Raporu_Bölgeler")]
    [InlineData("20241210_0700_StratejikUrunPrimleri.pdf", "/HaftalikYonetimRaporlari/Stratejik Ürün Primleri")]
    [InlineData("20241210_0700_MusteriBazindaVadesizKrediRasyosuKobi.pdf", "/AylikYonetimRaporlari/Müşteri Bazında Vadesiz - Kredi Rasyosu_KOBI")]
    [InlineData("20241210_0700_EgeBolgeVadeliMevduat.pdf", "/GunlukYonetimRaporlari/Ege Bölge TL-YP Vadeli Mevduat Hacim Aralıkları")]
    [InlineData("20241210_0700_GuneyEgeBolgeVadeliMevduat.pdf", "/GunlukYonetimRaporlari/Güney Ege Bölge TL-YP Vadeli Mevduat Hacim Aralıkları")]
    [InlineData("20241210_0700_TeknolojiOperasyonSlaAnalizi.pdf", "/AylikYonetimRaporlari/TEKNOLOJİ_OPERASYON_SLA_ANALİZİ")]
    public void Standard_reports_use_service_properties_paths(string fileName, string expectedPath)
    {
        var request = Assert.Single(BuildPlan(fileName));

        Assert.Equal(expectedPath, request.Path);
    }

    [Theory]
    [InlineData("20241210_0700_SegmentBazindaTLVadesizRaporu.pdf")]
    [InlineData("20241210_0700_GunlukSahaGelisimBolgeler.pdf")]
    [InlineData("20241210_0700_BilinmeyenRapor.pdf")]
    public void Disabled_or_unknown_reports_do_not_match(string fileName)
    {
        Assert.Null(_matcher.Match(fileName));
    }

    [Fact]
    public void Haftalik_report_without_suffix_fails_instead_of_uploading_with_wrong_name()
    {
        // Eski kodda fNameSplitted[3] ArrayIndexOutOfBounds verirdi; burada TemplateException → Failed klasörü.
        Assert.Throws<TemplateException>(() => BuildPlan("20241210_0700_IsBirimleriHaftalikGelisim.pdf"));
    }

    private IReadOnlyList<UploadRequest> BuildPlan(string fileName)
    {
        var match = _matcher.Match(fileName);
        Assert.NotNull(match);
        return _planBuilder.Build(fileName, match);
    }
}
