using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using KozmikAtlas.Application.Abstractions;
using KozmikAtlas.Application.DTOs;
using KozmikAtlas.Application.Services;
using KozmikAtlas.WinForms.Dialogs;
using KozmikAtlas.WinForms.Navigation;
using KozmikAtlas.WinForms.Theme;

namespace KozmikAtlas.WinForms.Views;

public sealed class AiGuideView : XtraUserControl
{
    private readonly IAiGuide _aiGuide;
    private readonly ExplorationService _explorationService;
    private readonly IUserSettingsStore _settingsStore;
    private readonly INavigationHost _nav;

    private readonly LookUpEdit _lkpNode = new();
    private readonly LabelControl _lblKeyStatus = new();
    private readonly MemoEdit _txtPrompt = new();
    private readonly SimpleButton _btnAsk = new();
    private readonly SimpleButton _btnCancel = new();
    private readonly SimpleButton _btnRetry = new();
    private readonly LabelControl _lblProgressState = new();
    private readonly MemoEdit _txtAnswer = new();
    private readonly LabelControl _lblDisclaimer = new();
    private readonly GridControl _sourcesGrid = new();
    private readonly GridView _sourcesView = new();

    private CancellationTokenSource? _activeCts;
    private string _lastQuestion = string.Empty;

    public AiGuideView(
        IAiGuide aiGuide,
        ExplorationService explorationService,
        IUserSettingsStore settingsStore,
        INavigationHost nav)
    {
        _aiGuide = aiGuide;
        _explorationService = explorationService;
        _settingsStore = settingsStore;
        _nav = nav;
        InitializeLayout();
    }

    private void InitializeLayout()
    {
        Dock = DockStyle.Fill;
        BackColor = AtlasTheme.SurfaceBg;
        Padding = new Padding(14);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 82));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 145));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 65));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 35));

        // 1. Context Selection & Gemini Status Bar
        var topPanel = new PanelControl { Dock = DockStyle.Fill, Padding = new Padding(12) };
        topPanel.Appearance.BackColor = Color.White;
        topPanel.Appearance.Options.UseBackColor = true;

        var lblHeader = new LabelControl { Text = "Bağlamlı AI Keşif Rehberi (Google Gemini API)", Location = new Point(12, 8) };
        lblHeader.Appearance.Font = AtlasTheme.SectionFont;

        var lblNode = new LabelControl { Text = "Bağlam Düğümü:", Location = new Point(12, 42) };
        _lkpNode.Location = new Point(115, 38);
        _lkpNode.Size = new Size(440, 26);
        _lkpNode.Properties.DisplayMember = "Display";
        _lkpNode.Properties.ValueMember = "Id";
        _lkpNode.Properties.ShowHeader = false;

        _lblKeyStatus.Location = new Point(570, 42);
        _lblKeyStatus.Appearance.Font = AtlasTheme.BoldBodyFont;

        var btnSettings = new SimpleButton
        {
            Text = "⚙ Gemini API Ayarları",
            Size = new Size(165, 28),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(topPanel.Width - 180, 36)
        };
        btnSettings.Click += async (_, _) => await OpenSettingsDialogAsync();

        topPanel.Controls.AddRange(new Control[] { lblHeader, lblNode, _lkpNode, _lblKeyStatus, btnSettings });

        // 2. Prompt Box + Quick Chips + Ask/Cancel/Retry
        var promptPanel = new PanelControl { Dock = DockStyle.Fill, Margin = new Padding(0, 8, 0, 8), Padding = new Padding(10) };
        promptPanel.Appearance.BackColor = Color.White;
        promptPanel.Appearance.Options.UseBackColor = true;

        var chipsFlow = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 32, WrapContents = false };
        AddQuickPromptChip(chipsFlow, "Sade dille açıkla", "Bu konuyu lise/üniversite başlangıç düzeyinde sade bir dille açıklar mısın?");
        AddQuickPromptChip(chipsFlow, "Bilinenler vs Belirsizlikler", "Bu konuda kesinleşmiş bilimsel bulgularla hâlâ tartışmalı/belirsiz noktaları netçe ayırır mısın?");
        AddQuickPromptChip(chipsFlow, "3 Takip Sorusu Üret", "Bu düğümün ardından keşif yolculuğumda sorabileceğim 3 derin takip sorusu önerir misin?");

        _txtPrompt.Dock = DockStyle.Fill;
        _txtPrompt.Properties.NullValuePrompt = "Seçili bilgi düğümü hakkında Gemini rehberine sorunuzu yazın...";
        _txtPrompt.Text = "Bu konuyu sade bir dille açıkla; bildiklerimizle henüz bilmediklerimizi ayır ve 3 takip sorusu öner.";

        var actionBar = new Panel { Dock = DockStyle.Bottom, Height = 38 };
        _btnAsk.Text = "✦ Gemini Rehberine Sor";
        _btnAsk.Location = new Point(0, 6);
        _btnAsk.Size = new Size(185, 28);
        _btnAsk.Appearance.BackColor = AtlasTheme.QuestionColor;
        _btnAsk.Appearance.ForeColor = Color.White;
        _btnAsk.Appearance.Font = AtlasTheme.BoldBodyFont;
        _btnAsk.Appearance.Options.UseBackColor = true;
        _btnAsk.Appearance.Options.UseForeColor = true;
        _btnAsk.Click += async (_, _) => await AskAsync(_txtPrompt.Text);

        _btnCancel.Text = "İptal Et";
        _btnCancel.Location = new Point(195, 6);
        _btnCancel.Size = new Size(90, 28);
        _btnCancel.Enabled = false;
        _btnCancel.Click += (_, _) => _activeCts?.Cancel();

        _btnRetry.Text = "Yeniden Dene";
        _btnRetry.Location = new Point(293, 6);
        _btnRetry.Size = new Size(115, 28);
        _btnRetry.Enabled = false;
        _btnRetry.Click += async (_, _) => await AskAsync(_lastQuestion);

        _lblProgressState.Location = new Point(422, 12);
        _lblProgressState.Appearance.Font = AtlasTheme.CaptionFont;
        _lblProgressState.Appearance.ForeColor = AtlasTheme.TextMuted;
        _lblProgressState.Text = "Hazır. İstek yalnızca seçili düğümün açıklaması ve kayıtlı kaynak metaverisiyle gönderilir.";

        actionBar.Controls.AddRange(new Control[] { _btnAsk, _btnCancel, _btnRetry, _lblProgressState });

        promptPanel.Controls.Add(_txtPrompt);
        promptPanel.Controls.Add(actionBar);
        promptPanel.Controls.Add(chipsFlow);

        // 3. Answer Display + Epistemic Disclaimer
        var answerGroup = new GroupControl { Text = "AI Rehberi Yanıtı", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8) };
        _txtAnswer.Dock = DockStyle.Fill;
        _txtAnswer.Properties.ReadOnly = true;
        _txtAnswer.Properties.ScrollBars = ScrollBars.Vertical;
        _txtAnswer.Properties.Appearance.Font = new Font("Segoe UI", 10.25f);

        var disclaimerBar = new Panel { Dock = DockStyle.Bottom, Height = 30, BackColor = Color.FromArgb(254, 243, 199), Padding = new Padding(8, 5, 8, 4) };
        _lblDisclaimer.Dock = DockStyle.Fill;
        _lblDisclaimer.Appearance.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        _lblDisclaimer.Appearance.ForeColor = Color.FromArgb(146, 64, 14);
        _lblDisclaimer.Text = AiGuideService.DefaultEpistemicDisclaimer;
        disclaimerBar.Controls.Add(_lblDisclaimer);

        answerGroup.Controls.Add(_txtAnswer);
        answerGroup.Controls.Add(disclaimerBar);

        // 4. Grounded Verifiable Sources (FR-13)
        var srcGroup = new GroupControl { Text = "Bağlamda Kullanılan Doğrulanabilir Kaynaklar (Çift tıkla → Tarayıcıda Aç)", Dock = DockStyle.Fill };
        _sourcesGrid.Dock = DockStyle.Fill;
        _sourcesGrid.MainView = _sourcesView;
        _sourcesGrid.ViewCollection.Add(_sourcesView);
        _sourcesView.OptionsBehavior.Editable = false;
        _sourcesView.OptionsView.ShowGroupPanel = false;
        _sourcesView.DoubleClick += (_, _) =>
        {
            if (_sourcesView.GetFocusedRow() is AiSourceRow r)
                AtlasTheme.OpenExternalUrl(r.Url);
        };
        srcGroup.Controls.Add(_sourcesGrid);

        root.Controls.Add(topPanel, 0, 0);
        root.Controls.Add(promptPanel, 0, 1);
        root.Controls.Add(answerGroup, 0, 2);
        root.Controls.Add(srcGroup, 0, 3);

        Controls.Add(root);
    }

    private void AddQuickPromptChip(FlowLayoutPanel panel, string label, string promptText)
    {
        var btn = new SimpleButton { Text = label, Size = new Size(Math.Max(120, label.Length * 8 + 16), 26), Margin = new Padding(0, 0, 6, 0) };
        btn.Click += (_, _) => _txtPrompt.Text = promptText;
        panel.Controls.Add(btn);
    }

    public async Task RefreshDataAsync(Guid? selectedNodeId = null)
    {
        var nodes = await _explorationService.SearchNodesAsync(new KnowledgeSearchCriteria());
        var items = nodes.Select(n => new NodeItem(n.Id, $"[{n.NodeTypeName}] [{n.DomainName}] {n.Title}")).ToList();
        _lkpNode.Properties.DataSource = items;

        if (selectedNodeId.HasValue)
            _lkpNode.EditValue = selectedNodeId.Value;
        else if (_lkpNode.EditValue is null && items.Count > 0)
            _lkpNode.EditValue = items[0].Id;

        await RefreshKeyStatusAsync();
    }

    private async Task RefreshKeyStatusAsync()
    {
        var settings = await _settingsStore.LoadAiSettingsAsync();
        if (settings.HasApiKey)
        {
            _lblKeyStatus.Text = $"● Gemini Hazır ({settings.ModelName})";
            _lblKeyStatus.Appearance.ForeColor = AtlasTheme.EvidenceColor;
        }
        else
        {
            _lblKeyStatus.Text = "○ API Anahtarı Yapılandırılmadı (Yerel Ayar Gerekli)";
            _lblKeyStatus.Appearance.ForeColor = AtlasTheme.HypothesisColor;
        }
    }

    private async Task OpenSettingsDialogAsync()
    {
        using var dlg = new AiSettingsDialog(_settingsStore);
        if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
        {
            await RefreshKeyStatusAsync();
            _nav.ShowStatus("Google Gemini API ayarları yerel yapılandırma dosyasına kaydedildi.");
        }
    }

    private async Task AskAsync(string question)
    {
        if (_lkpNode.EditValue is not Guid nodeId)
        {
            XtraMessageBox.Show("Lütfen önce bağlam olarak kullanılacak bir bilgi düğümü seçin.", "Düğüm Seçin",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _lastQuestion = question;
        _activeCts?.Cancel();
        _activeCts?.Dispose();
        _activeCts = new CancellationTokenSource();

        _btnAsk.Enabled = false;
        _btnCancel.Enabled = true;
        _btnRetry.Enabled = false;
        _lblProgressState.Text = "⏳ Google Gemini yanıtı bekleniyor... (İptal edebilirsiniz)";
        _lblProgressState.Appearance.ForeColor = AtlasTheme.QuestionColor;
        _txtAnswer.Text = "Bağlam paketi ve kayıtlı bilimsel kaynaklar hazırlanıyor, Gemini servisinden yanıt bekleniyor...";

        try
        {
            var answer = await _aiGuide.ExplainAsync(nodeId, question, _activeCts.Token);
            _lblDisclaimer.Text = answer.EpistemicDisclaimer;

            _sourcesGrid.DataSource = answer.ContextSources.Select(s => new AiSourceRow(
                s.Title, s.AuthorOrOrganization, s.Publisher, s.ReliabilityNote, s.Url)).ToList();
            _sourcesView.PopulateColumns();
            if (_sourcesView.Columns["Url"] is { } cUrl) cUrl.Visible = false;

            if (answer.IsSuccess)
            {
                _txtAnswer.Text = answer.Content;
                _lblProgressState.Text = $"✓ Yanıt alındı • Sağlayıcı: {answer.ProviderName} ({answer.ModelName})";
                _lblProgressState.Appearance.ForeColor = AtlasTheme.EvidenceColor;
                _nav.ShowStatus($"AI rehberi yanıtı oluşturuldu ({answer.ModelName}).");
            }
            else
            {
                _txtAnswer.Text = $"[AI SERVİSİ BİLGİSİ — {answer.ErrorCode}]\r\n\r\n{answer.ErrorMessage}";
                _lblProgressState.Text = $"⚠ {answer.ErrorCode}: Temel keşif akışları kullanılabilir kalır.";
                _lblProgressState.Appearance.ForeColor = AtlasTheme.HypothesisColor;
                _btnRetry.Enabled = true;
                _nav.ShowStatus(answer.ErrorMessage ?? "AI yanıtı alınamadı.", isError: true);
            }
        }
        finally
        {
            _btnAsk.Enabled = true;
            _btnCancel.Enabled = false;
        }
    }

    private sealed record NodeItem(Guid Id, string Display);
    private sealed record AiSourceRow(string Kaynak, string YazarKurum, string Yayın, string Güvenilirlik, string Url);
}
