using System.Text;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using KozmikAtlas.Application.DTOs;
using KozmikAtlas.Application.Services;
using KozmikAtlas.WinForms.Navigation;
using KozmikAtlas.WinForms.Theme;

namespace KozmikAtlas.WinForms.Views;

public sealed class HypothesisCompareView : XtraUserControl
{
    private readonly ExplorationService _explorationService;
    private readonly INavigationHost _nav;

    private readonly LookUpEdit _lkpLeft = new();
    private readonly LookUpEdit _lkpRight = new();
    private readonly LabelControl _lblRelationBadge = new();

    private readonly GroupControl _grpLeft = new();
    private readonly GroupControl _grpRight = new();
    private readonly MemoEdit _txtLeft = new();
    private readonly MemoEdit _txtRight = new();
    private readonly GridControl _gridLeftSources = new();
    private readonly GridView _viewLeftSources = new();
    private readonly GridControl _gridRightSources = new();
    private readonly GridView _viewRightSources = new();

    public HypothesisCompareView(ExplorationService explorationService, INavigationHost nav)
    {
        _explorationService = explorationService;
        _nav = nav;
        InitializeLayout();
    }

    private void InitializeLayout()
    {
        Dock = DockStyle.Fill;
        BackColor = AtlasTheme.SurfaceBg;
        Padding = new Padding(14);

        var topBar = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 82,
            Padding = new Padding(12)
        };
        topBar.Appearance.BackColor = Color.White;
        topBar.Appearance.Options.UseBackColor = true;

        var lblHeader = new LabelControl
        {
            Text = "Hipotez, Kanıt ve Kaynak Karşılaştırması (Bilimsel Belirsizliği Saklamayan Görünüm)",
            Location = new Point(12, 8)
        };
        lblHeader.Appearance.Font = AtlasTheme.SectionFont;

        var lblL = new LabelControl { Text = "1. Hipotez:", Location = new Point(12, 42) };
        _lkpLeft.Location = new Point(82, 38);
        _lkpLeft.Size = new Size(310, 26);
        _lkpLeft.Properties.DisplayMember = "Display";
        _lkpLeft.Properties.ValueMember = "Id";
        _lkpLeft.Properties.ShowHeader = false;

        var lblR = new LabelControl { Text = "2. Hipotez:", Location = new Point(406, 42) };
        _lkpRight.Location = new Point(476, 38);
        _lkpRight.Size = new Size(310, 26);
        _lkpRight.Properties.DisplayMember = "Display";
        _lkpRight.Properties.ValueMember = "Id";
        _lkpRight.Properties.ShowHeader = false;

        var btnCompare = new SimpleButton
        {
            Text = "Yan Yana Karşılaştır",
            Location = new Point(798, 36),
            Size = new Size(155, 28)
        };
        btnCompare.Appearance.BackColor = AtlasTheme.HypothesisColor;
        btnCompare.Appearance.ForeColor = Color.White;
        btnCompare.Appearance.Font = AtlasTheme.BoldBodyFont;
        btnCompare.Appearance.Options.UseBackColor = true;
        btnCompare.Appearance.Options.UseForeColor = true;
        btnCompare.Click += async (_, _) => await CompareSelectedAsync();

        _lblRelationBadge.Location = new Point(965, 41);
        _lblRelationBadge.Appearance.Font = AtlasTheme.BoldBodyFont;
        _lblRelationBadge.Appearance.ForeColor = AtlasTheme.TealAccent;
        _lblRelationBadge.Text = string.Empty;

        topBar.Controls.AddRange(new Control[]
        {
            lblHeader, lblL, _lkpLeft, lblR, _lkpRight, btnCompare, _lblRelationBadge
        });

        var split = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(0, 10, 0, 0)
        };
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        BuildHypothesisColumn(_grpLeft, "1. Hipotez", _txtLeft, _gridLeftSources, _viewLeftSources, new Padding(0, 0, 6, 0));
        BuildHypothesisColumn(_grpRight, "2. Hipotez", _txtRight, _gridRightSources, _viewRightSources, new Padding(6, 0, 0, 0));

        split.Controls.Add(_grpLeft, 0, 0);
        split.Controls.Add(_grpRight, 1, 0);

        Controls.Add(split);
        Controls.Add(topBar);
    }

    private static void BuildHypothesisColumn(
        GroupControl group,
        string caption,
        MemoEdit memo,
        GridControl sourceGrid,
        GridView sourceView,
        Padding margin)
    {
        group.Text = caption;
        group.Dock = DockStyle.Fill;
        group.Margin = margin;

        var inner = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        inner.RowStyles.Add(new RowStyle(SizeType.Percent, 68));
        inner.RowStyles.Add(new RowStyle(SizeType.Percent, 32));

        memo.Dock = DockStyle.Fill;
        memo.Properties.ReadOnly = true;
        memo.Properties.ScrollBars = ScrollBars.Vertical;
        memo.Properties.Appearance.Font = new Font("Segoe UI", 9.75f);

        sourceGrid.Dock = DockStyle.Fill;
        sourceGrid.MainView = sourceView;
        sourceGrid.ViewCollection.Add(sourceView);
        sourceView.OptionsBehavior.Editable = false;
        sourceView.OptionsView.ShowGroupPanel = false;
        sourceView.DoubleClick += (_, _) =>
        {
            if (sourceView.GetFocusedRow() is CompareSourceRow r)
                AtlasTheme.OpenExternalUrl(r.Url);
        };

        inner.Controls.Add(memo, 0, 0);
        inner.Controls.Add(sourceGrid, 0, 1);
        group.Controls.Add(inner);
    }

    public async Task RefreshDataAsync(Guid? leftId = null, Guid? rightId = null)
    {
        var hypotheses = await _explorationService.GetHypothesesAsync();
        var items = hypotheses.Select(h => new HypItem(h.Id, $"[{h.DomainName}] {h.Title}")).ToList();

        _lkpLeft.Properties.DataSource = items;
        _lkpRight.Properties.DataSource = items;

        if (items.Count >= 2)
        {
            _lkpLeft.EditValue = leftId ?? items[0].Id;
            _lkpRight.EditValue = rightId ?? items.First(i => i.Id != (leftId ?? items[0].Id)).Id;
            await CompareSelectedAsync();
        }
    }

    private async Task CompareSelectedAsync()
    {
        if (_lkpLeft.EditValue is not Guid leftId || _lkpRight.EditValue is not Guid rightId)
            return;

        var res = await _explorationService.CompareHypothesesAsync(leftId, rightId);
        if (!res.IsSuccess || res.Data is null)
        {
            XtraMessageBox.Show(res.Message, "Karşılaştırma Uyarısı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var cmp = res.Data;
        var badge = cmp.AreDirectlyAlternative
            ? "⇄ Doğrudan Rakip / Alternatif Hipotezler"
            : "İki Bağımsız Hipotez Karşılaştırması";
        if (cmp.SharedSourceTitles.Count > 0)
            badge += $" • {cmp.SharedSourceTitles.Count} ortak kaynak";
        _lblRelationBadge.Text = badge;

        RenderSide(_grpLeft, _txtLeft, _gridLeftSources, _viewLeftSources, cmp.Left);
        RenderSide(_grpRight, _txtRight, _gridRightSources, _viewRightSources, cmp.Right);
        _nav.ShowStatus($"'{cmp.Left.Title}' ve '{cmp.Right.Title}' karşılaştırıldı.");
    }

    private static void RenderSide(
        GroupControl group,
        MemoEdit memo,
        GridControl grid,
        GridView view,
        HypothesisComparisonItemDto item)
    {
        group.Text = $"{item.Title}  [{item.DomainName}]";
        var sb = new StringBuilder();
        sb.AppendLine("BİLİMSEL İDDİA:");
        sb.AppendLine(item.Claim);
        sb.AppendLine();
        sb.AppendLine("BELİRSİZLİK VE SINIRLILIK NOTU:");
        sb.AppendLine(item.UncertaintyNote);
        sb.AppendLine();
        sb.AppendLine("NASIL SINANIYOR / YANLIŞLANABİLİRLİK:");
        sb.AppendLine(item.FalsifiabilityNote);
        sb.AppendLine();
        sb.AppendLine($"DESTEKLEYEN KANITLAR ({item.SupportingEvidences.Count}):");
        if (item.SupportingEvidences.Count == 0)
        {
            sb.AppendLine("  • Henüz doğrudan bağlı destekleyici kanıt kaydı yok.");
        }
        else
        {
            foreach (var ev in item.SupportingEvidences)
                sb.AppendLine($"  ✓ [{ev.StrengthName}] {ev.Title}: {ev.Description}");
        }

        sb.AppendLine();
        sb.AppendLine($"SORGULAYAN / ZORLAYAN KANITLAR ({item.ChallengingEvidences.Count}):");
        if (item.ChallengingEvidences.Count == 0)
        {
            sb.AppendLine("  • Doğrudan 'Sorgular' bağlantılı kanıt kaydı yok.");
        }
        else
        {
            foreach (var ev in item.ChallengingEvidences)
                sb.AppendLine($"  ⚠ [{ev.StrengthName}] {ev.Title}: {ev.Description}");
        }

        memo.Text = sb.ToString();

        grid.DataSource = item.AllSources.Select(s => new CompareSourceRow(
            s.Title, s.AuthorOrOrganization, s.Publisher, s.Url)).ToList();
        view.PopulateColumns();
        if (view.Columns["Url"] is { } cUrl) cUrl.Visible = false;
    }

    private sealed record HypItem(Guid Id, string Display);
    private sealed record CompareSourceRow(string Kaynak, string YazarKurum, string Yayın, string Url);
}
