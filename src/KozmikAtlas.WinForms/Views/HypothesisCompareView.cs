using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using KozmikAtlas.Application.Abstractions;
using KozmikAtlas.Application.DTOs;
using KozmikAtlas.Application.Services;
using KozmikAtlas.WinForms.Controls;
using KozmikAtlas.WinForms.Navigation;
using KozmikAtlas.WinForms.Theme;

namespace KozmikAtlas.WinForms.Views;

public sealed class HypothesisCompareView : XtraUserControl
{
    private readonly ExplorationService _explorationService;
    private readonly IAiGuide _aiGuide;
    private readonly ProgressService _progressService;
    private readonly INavigationHost _nav;

    private readonly PanelControl _topBar = new();
    private readonly LookUpEdit _lkpLeft = new();
    private readonly LookUpEdit _lkpRight = new();
    private readonly SimpleButton _btnSynthesize = new();
    private readonly LabelControl _lblRelationBadge = new();
    private readonly CosmicEvidenceBalanceBar _balanceBar = new();

    private readonly GroupControl _grpLeft = new();
    private readonly GroupControl _grpRight = new();
    private readonly XtraScrollableControl _scrollLeft = new();
    private readonly XtraScrollableControl _scrollRight = new();
    private readonly GridControl _gridLeftSources = new();
    private readonly GridView _viewLeftSources = new();
    private readonly GridControl _gridRightSources = new();
    private readonly GridView _viewRightSources = new();

    private List<HypItem> _allHypotheses = new();
    private HypothesisComparisonDto? _lastComparison;

    public HypothesisCompareView(
        ExplorationService explorationService,
        IAiGuide aiGuide,
        ProgressService progressService,
        INavigationHost nav)
    {
        _explorationService = explorationService;
        _aiGuide = aiGuide;
        _progressService = progressService;
        _nav = nav;
        InitializeLayout();
        AtlasTheme.ThemeChanged += ApplyThemeColors;
        ApplyThemeColors();
    }

    private void InitializeLayout()
    {
        Dock = DockStyle.Fill;
        Padding = new Padding(14);

        _topBar.Dock = DockStyle.Top;
        _topBar.Height = 96;
        _topBar.Padding = new Padding(10, 6, 10, 6);

        var row1 = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 38, WrapContents = false, BackColor = Color.Transparent };
        var lblL = new LabelControl { Text = "1. Hipotez:", Margin = new Padding(2, 7, 4, 0) };
        _lkpLeft.Size = new Size(270, 26);
        _lkpLeft.Margin = new Padding(0, 2, 10, 0);
        _lkpLeft.Properties.DisplayMember = "Display";
        _lkpLeft.Properties.ValueMember = "Id";
        _lkpLeft.Properties.ShowHeader = false;

        var lblR = new LabelControl { Text = "2. Hipotez:", Margin = new Padding(0, 7, 4, 0) };
        _lkpRight.Size = new Size(270, 26);
        _lkpRight.Margin = new Padding(0, 2, 10, 0);
        _lkpRight.Properties.DisplayMember = "Display";
        _lkpRight.Properties.ValueMember = "Id";
        _lkpRight.Properties.ShowHeader = false;

        var btnCompare = new SimpleButton { Text = "⇄ Karşılaştır", Size = new Size(112, 28), Margin = new Padding(0, 1, 6, 0) };
        btnCompare.Appearance.BackColor = Color.FromArgb(180, 83, 9);
        btnCompare.Appearance.ForeColor = Color.White;
        btnCompare.Appearance.Font = AtlasTheme.BoldBodyFont;
        btnCompare.Appearance.Options.UseBackColor = true;
        btnCompare.Appearance.Options.UseForeColor = true;
        btnCompare.Click += async (_, _) => await CompareSelectedAsync();

        _btnSynthesize.Text = "✦ Gemini Sentezi";
        _btnSynthesize.Size = new Size(140, 28);
        _btnSynthesize.Margin = new Padding(0, 1, 0, 0);
        _btnSynthesize.Appearance.BackColor = Color.FromArgb(67, 56, 202);
        _btnSynthesize.Appearance.ForeColor = Color.White;
        _btnSynthesize.Appearance.Font = AtlasTheme.BoldBodyFont;
        _btnSynthesize.Appearance.Options.UseBackColor = true;
        _btnSynthesize.Appearance.Options.UseForeColor = true;
        _btnSynthesize.Click += async (_, _) => await SynthesizeWithGeminiAsync();

        row1.Controls.AddRange(new Control[] { lblL, _lkpLeft, lblR, _lkpRight, btnCompare, _btnSynthesize });

        var presetFlow = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 36, WrapContents = false, BackColor = Color.Transparent };
        var lblPresets = new LabelControl { Text = "Hazır Tartışmalar:", Margin = new Padding(2, 7, 6, 0) };
        lblPresets.Appearance.Font = AtlasTheme.CaptionFont;
        presetFlow.Controls.Add(lblPresets);

        AddPresetButton(presetFlow, "Şişme vs Döngüsel", "Şişme", "Döngüsel");
        AddPresetButton(presetFlow, "Karanlık Madde vs MOND", "Karanlık Madde", "MOND");
        AddPresetButton(presetFlow, "RNA vs Hidrotermal", "RNA Dünyası", "Hidrotermal");
        AddPresetButton(presetFlow, "GNWT vs IIT", "GNWT", "IIT");

        _lblRelationBadge.Margin = new Padding(10, 6, 0, 0);
        _lblRelationBadge.Appearance.Font = AtlasTheme.BoldBodyFont;
        _lblRelationBadge.Text = string.Empty;
        presetFlow.Controls.Add(_lblRelationBadge);

        _topBar.Controls.Add(presetFlow);
        _topBar.Controls.Add(row1);

        var split = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(0, 10, 0, 0)
        };
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        BuildHypothesisColumn(_grpLeft, "1. Hipotez", _scrollLeft, _gridLeftSources, _viewLeftSources, new Padding(0, 0, 6, 0));
        BuildHypothesisColumn(_grpRight, "2. Hipotez", _scrollRight, _gridRightSources, _viewRightSources, new Padding(6, 0, 0, 0));

        split.Controls.Add(_grpLeft, 0, 0);
        split.Controls.Add(_grpRight, 1, 0);

        var balanceHost = new Panel { Dock = DockStyle.Top, Height = 54, Padding = new Padding(0, 8, 0, 0), BackColor = Color.Transparent };
        _balanceBar.Dock = DockStyle.Fill;
        balanceHost.Controls.Add(_balanceBar);

        Controls.Add(split);
        Controls.Add(balanceHost);
        Controls.Add(_topBar);
    }

    private void AddPresetButton(FlowLayoutPanel panel, string label, string leftKeyword, string rightKeyword)
    {
        var btn = new SimpleButton
        {
            Text = label,
            Size = new Size(Math.Max(150, label.Length * 7 + 22), 26),
            Margin = new Padding(0, 1, 6, 0)
        };
        btn.Click += async (_, _) =>
        {
            var left = _allHypotheses.FirstOrDefault(h => h.Display.Contains(leftKeyword, StringComparison.OrdinalIgnoreCase));
            var right = _allHypotheses.FirstOrDefault(h => h.Display.Contains(rightKeyword, StringComparison.OrdinalIgnoreCase));
            if (left is not null && right is not null)
            {
                _lkpLeft.EditValue = left.Id;
                _lkpRight.EditValue = right.Id;
                await CompareSelectedAsync();
            }
        };
        panel.Controls.Add(btn);
    }

    private static void BuildHypothesisColumn(
        GroupControl group,
        string caption,
        XtraScrollableControl scroll,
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

        scroll.Dock = DockStyle.Fill;
        scroll.AutoScroll = true;
        scroll.Padding = new Padding(4);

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

        inner.Controls.Add(scroll, 0, 0);
        inner.Controls.Add(sourceGrid, 0, 1);
        group.Controls.Add(inner);
    }

    private void ApplyThemeColors()
    {
        BackColor = AtlasTheme.SurfaceBg;
        _topBar.Appearance.BackColor = AtlasTheme.CardBg;
        _topBar.Appearance.Options.UseBackColor = true;
        _scrollLeft.BackColor = AtlasTheme.SurfaceBg;
        _scrollRight.BackColor = AtlasTheme.SurfaceBg;
        _lblRelationBadge.Appearance.ForeColor = AtlasTheme.TealAccent;
        _balanceBar.Invalidate();

        if (_lastComparison is not null)
        {
            _balanceBar.SetComparison(
            _lastComparison.Left.Title,
            _lastComparison.Left.SupportingEvidences.Count,
            _lastComparison.Left.ChallengingEvidences.Count,
            _lastComparison.Left.AllSources.Count,
            _lastComparison.Right.Title,
            _lastComparison.Right.SupportingEvidences.Count,
            _lastComparison.Right.ChallengingEvidences.Count,
            _lastComparison.Right.AllSources.Count);

        RenderSide(_grpLeft, _scrollLeft, _gridLeftSources, _viewLeftSources, _lastComparison.Left);
            RenderSide(_grpRight, _scrollRight, _gridRightSources, _viewRightSources, _lastComparison.Right);
        }
    }

    public async Task RefreshDataAsync(Guid? leftId = null, Guid? rightId = null)
    {
        var hypotheses = await _explorationService.GetHypothesesAsync();
        _allHypotheses = hypotheses.Select(h => new HypItem(h.Id, $"[{h.DomainName}] {h.Title}")).ToList();

        _lkpLeft.Properties.DataSource = _allHypotheses;
        _lkpRight.Properties.DataSource = _allHypotheses;

        if (_allHypotheses.Count >= 2)
        {
            var chosenLeft = leftId ?? _allHypotheses[0].Id;
            var chosenRight = rightId ?? _allHypotheses.First(i => i.Id != chosenLeft).Id;
            _lkpLeft.EditValue = chosenLeft;
            _lkpRight.EditValue = chosenRight;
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

        _lastComparison = res.Data;
        var badge = _lastComparison.AreDirectlyAlternative
            ? "⇄ Doğrudan Rakip / Alternatif Hipotezler"
            : "İki Bağımsız Hipotez Karşılaştırması";
        if (_lastComparison.SharedSourceTitles.Count > 0)
            badge += $" • {_lastComparison.SharedSourceTitles.Count} ortak kaynak";
        _lblRelationBadge.Text = badge;

        _balanceBar.SetComparison(
            _lastComparison.Left.Title,
            _lastComparison.Left.SupportingEvidences.Count,
            _lastComparison.Left.ChallengingEvidences.Count,
            _lastComparison.Left.AllSources.Count,
            _lastComparison.Right.Title,
            _lastComparison.Right.SupportingEvidences.Count,
            _lastComparison.Right.ChallengingEvidences.Count,
            _lastComparison.Right.AllSources.Count);

        RenderSide(_grpLeft, _scrollLeft, _gridLeftSources, _viewLeftSources, _lastComparison.Left);
        RenderSide(_grpRight, _scrollRight, _gridRightSources, _viewRightSources, _lastComparison.Right);
        _nav.ShowStatus($"'{_lastComparison.Left.Title}' ve '{_lastComparison.Right.Title}' karşılaştırıldı.");
    }

    private async Task SynthesizeWithGeminiAsync()
    {
        if (_lkpLeft.EditValue is not Guid leftId || _lkpRight.EditValue is not Guid rightId)
            return;

        _btnSynthesize.Enabled = false;
        _btnSynthesize.Text = "⏳ Sentezleniyor...";
        _nav.ShowStatus("Google Gemini iki hipotezi ve kanıtlarını sentezliyor...");

        try
        {
            var answer = await _aiGuide.SynthesizeHypothesesAsync(leftId, rightId);
            ShowSynthesisDialog(leftId, answer);
        }
        finally
        {
            _btnSynthesize.Enabled = true;
            _btnSynthesize.Text = "✦ Gemini ile Sentezle";
        }
    }

    private void ShowSynthesisDialog(Guid primaryHypothesisId, AiAnswer answer)
    {
        using var dlg = new XtraForm
        {
            Text = answer.IsSuccess
                ? $"✦ Gemini Hipotez Sentezi ({answer.ModelName})"
                : $"Gemini Sentez Bilgisi ({answer.ErrorCode})",
            Size = new Size(760, 560),
            StartPosition = FormStartPosition.CenterParent,
            Padding = new Padding(14)
        };

        var memo = new MemoEdit
        {
            Dock = DockStyle.Fill,
            Text = answer.IsSuccess
                ? answer.Content
                : $"[AI SERVİSİ BİLGİSİ — {answer.ErrorCode}]\r\n\r\n{answer.ErrorMessage}"
        };
        memo.Properties.ReadOnly = true;
        memo.Properties.ScrollBars = ScrollBars.Vertical;
        memo.Properties.Appearance.Font = new Font("Segoe UI", 10f);

        var disclaimer = new LabelControl
        {
            Dock = DockStyle.Bottom,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Padding = new Padding(8, 6, 8, 6),
            Text = $"{answer.EpistemicDisclaimer} ({answer.ContextSources.Count} ortak/bağlı kaynak bağlama dahil edildi.)"
        };
        disclaimer.Appearance.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        disclaimer.Appearance.ForeColor = AtlasTheme.WarningBannerFg;
        disclaimer.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

        var btnBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 40,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 6, 0, 0)
        };

        var btnClose = new SimpleButton { Text = "Kapat", Size = new Size(88, 28) };
        btnClose.Click += (_, _) => dlg.Close();
        btnBar.Controls.Add(btnClose);

        if (answer.IsSuccess)
        {
            var btnSave = new SimpleButton { Text = "✎ Günlüğe Kaydet", Size = new Size(145, 28), Margin = new Padding(6, 0, 0, 0) };
            btnSave.Appearance.BackColor = Color.FromArgb(4, 120, 87);
            btnSave.Appearance.ForeColor = Color.White;
            btnSave.Appearance.Options.UseBackColor = true;
            btnSave.Appearance.Options.UseForeColor = true;
            btnSave.Click += async (_, _) =>
            {
                var title = _lastComparison is not null
                    ? $"Gemini Sentezi: {_lastComparison.Left.Title} vs {_lastComparison.Right.Title}"
                    : "Gemini Hipotez Sentezi";
                var res = await _progressService.SaveJournalEntryAsync(null, primaryHypothesisId, title, answer.Content);
                _nav.ShowStatus(res.Message, !res.IsSuccess);
                if (res.IsSuccess)
                    XtraMessageBox.Show("Sentez notu kişisel günlüğünüze kaydedildi.", "Kaydedildi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };

            var btnCopy = new SimpleButton { Text = "📋 Kopyala", Size = new Size(96, 28), Margin = new Padding(6, 0, 0, 0) };
            btnCopy.Click += (_, _) =>
            {
                Clipboard.SetText(answer.Content);
                _nav.ShowStatus("Hipotez sentezi panoya kopyalandı.");
            };

            btnBar.Controls.Add(btnSave);
            btnBar.Controls.Add(btnCopy);
        }

        dlg.Controls.Add(memo);
        dlg.Controls.Add(disclaimer);
        dlg.Controls.Add(btnBar);
        dlg.ShowDialog(FindForm());
    }

    private static void RenderSide(
        GroupControl group,
        XtraScrollableControl scroll,
        GridControl grid,
        GridView view,
        HypothesisComparisonItemDto item)
    {
        group.Text = $"{item.Title}  [{item.DomainName}]";

        scroll.SuspendLayout();
        scroll.Controls.Clear();

        var stack = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            BackColor = AtlasTheme.SurfaceBg
        };
        stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var r = 0;
        void AddCard(string head, string body, Color accent, Color fill)
        {
            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            stack.Controls.Add(CreateCard(head, body, accent, fill), 0, r++);
        }

        AddCard("BİLİMSEL İDDİA", item.Claim, AtlasTheme.QuestionColor, AtlasTheme.CardBg);
        AddCard("⚠ BELİRSİZLİK VE SINIRLILIK NOTU", item.UncertaintyNote, AtlasTheme.HypothesisColor, AtlasTheme.GetNodeTypeSoftFill("Hipotez"));
        AddCard("SINANABİLİRLİK / TEST YÖNTEMİ", item.FalsifiabilityNote, AtlasTheme.ConceptColor, AtlasTheme.CardBg);

        var supText = item.SupportingEvidences.Count == 0
            ? "Henüz doğrudan bağlı destekleyici kanıt kaydı yok."
            : string.Join("\r\n\r\n", item.SupportingEvidences.Select(e => $"✓ [{e.StrengthName}] {e.Title}\r\n{e.Description}"));
        AddCard($"✓ DESTEKLEYEN KANITLAR ({item.SupportingEvidences.Count})", supText, AtlasTheme.EvidenceColor, AtlasTheme.GetNodeTypeSoftFill("Kanıt"));

        var chText = item.ChallengingEvidences.Count == 0
            ? "Doğrudan 'Sorgular' bağlantılı kanıt kaydı yok."
            : string.Join("\r\n\r\n", item.ChallengingEvidences.Select(e => $"⚠ [{e.StrengthName}] {e.Title}\r\n{e.Description}"));
        AddCard($"⚠ SORGULAYAN / ZORLAYAN KANITLAR ({item.ChallengingEvidences.Count})", chText, AtlasTheme.ChallengeColor, AtlasTheme.CardBg);

        scroll.Controls.Add(stack);
        scroll.ResumeLayout();

        grid.DataSource = item.AllSources.Select(s => new CompareSourceRow(
            s.Title, s.AuthorOrOrganization, s.Publisher, s.Url)).ToList();
        view.PopulateColumns();
        if (view.Columns["Url"] is { } cUrl) cUrl.Visible = false;
    }

    private static PanelControl CreateCard(string title, string body, Color accent, Color fill)
    {
        var card = new PanelControl
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = new Padding(0, 0, 0, 7),
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple
        };
        card.Appearance.BackColor = fill;
        card.Appearance.BorderColor = AtlasTheme.BorderMuted;
        card.Appearance.Options.UseBackColor = true;
        card.Appearance.Options.UseBorderColor = true;

        var stripe = new Panel { Dock = DockStyle.Left, Width = 5, BackColor = accent };
        var inner = new Panel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(10, 7, 10, 8),
            BackColor = Color.Transparent
        };

        var lblBody = new LabelControl
        {
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Text = body,
            Padding = new Padding(0, 3, 0, 0)
        };
        lblBody.Appearance.Font = new Font("Segoe UI", 9.25f);
        lblBody.Appearance.ForeColor = AtlasTheme.TextPrimary;
        lblBody.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

        var lblHead = new LabelControl
        {
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Text = title
        };
        lblHead.Appearance.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        lblHead.Appearance.ForeColor = accent;

        inner.Controls.Add(lblBody);
        inner.Controls.Add(lblHead);
        card.Controls.Add(inner);
        card.Controls.Add(stripe);
        return card;
    }

    private sealed record HypItem(Guid Id, string Display);
    private sealed record CompareSourceRow(string Kaynak, string YazarKurum, string Yayın, string Url);
}
