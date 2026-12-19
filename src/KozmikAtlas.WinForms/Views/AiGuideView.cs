using System.Text;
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
    private readonly IAiTextGenerator _aiGenerator;
    private readonly ExplorationService _explorationService;
    private readonly ProgressService _progressService;
    private readonly IUserSettingsStore _settingsStore;
    private readonly INavigationHost _nav;

    private readonly PanelControl _topPanel = new();
    private readonly PanelControl _promptPanel = new();
    private readonly Panel _disclaimerBar = new();
    private readonly LookUpEdit _lkpNode = new();
    private readonly LabelControl _lblKeyStatus = new();
    private readonly LabelControl _lblTurnBadge = new();
    private readonly MemoEdit _txtPrompt = new();
    private readonly SimpleButton _btnAsk = new();
    private readonly SimpleButton _btnCancel = new();
    private readonly SimpleButton _btnRetry = new();
    private readonly SimpleButton _btnClearChat = new();
    private readonly SimpleButton _btnCopyAnswer = new();
    private readonly SimpleButton _btnSaveToJournal = new();
    private readonly LabelControl _lblProgressState = new();
    private readonly MemoEdit _txtTranscript = new();
    private readonly LabelControl _lblDisclaimer = new();
    private readonly GridControl _sourcesGrid = new();
    private readonly GridView _sourcesView = new();

    private readonly Dictionary<Guid, List<AiConversationTurn>> _threadsByNode = new();
    private CancellationTokenSource? _activeCts;
    private string _lastQuestion = string.Empty;
    private string _lastModelUsed = "Google Gemini";

    public AiGuideView(
        IAiGuide aiGuide,
        IAiTextGenerator aiGenerator,
        ExplorationService explorationService,
        ProgressService progressService,
        IUserSettingsStore settingsStore,
        INavigationHost nav)
    {
        _aiGuide = aiGuide;
        _aiGenerator = aiGenerator;
        _explorationService = explorationService;
        _progressService = progressService;
        _settingsStore = settingsStore;
        _nav = nav;
        InitializeLayout();
        AtlasTheme.ThemeChanged += ApplyThemeColors;
        ApplyThemeColors();
    }

    private void InitializeLayout()
    {
        Dock = DockStyle.Fill;
        Padding = new Padding(14);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 82));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 146));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 66));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 34));

        // 1. Context Selection & Gemini Status Bar
        _topPanel.Dock = DockStyle.Fill;
        _topPanel.Padding = new Padding(12, 8, 12, 8);

        var topStack = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent };
        topStack.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        topStack.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var lblHeader = new LabelControl { Text = "Bağlamlı Çok Turlu AI Keşif Rehberi", Dock = DockStyle.Fill };
        lblHeader.Appearance.Font = AtlasTheme.SectionFont;

        var topRow = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        var leftFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = false,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 4, 0, 0)
        };

        var lblNode = new LabelControl { Text = "Bağlam Düğümü:", Margin = new Padding(0, 6, 8, 0) };
        _lkpNode.Size = new Size(380, 26);
        _lkpNode.Margin = new Padding(0, 2, 12, 0);
        _lkpNode.Properties.DisplayMember = "Display";
        _lkpNode.Properties.ValueMember = "Id";
        _lkpNode.Properties.ShowHeader = false;
        _lkpNode.EditValueChanged += (_, _) => RenderCurrentNodeThread();

        _lblKeyStatus.Margin = new Padding(0, 6, 0, 0);
        _lblKeyStatus.Appearance.Font = AtlasTheme.BoldBodyFont;

        leftFlow.Controls.AddRange(new Control[] { lblNode, _lkpNode, _lblKeyStatus });

        var btnSettings = new SimpleButton
        {
            Text = "⚙ Gemini Ayarları",
            Size = new Size(148, 28),
            Dock = DockStyle.Right
        };
        btnSettings.Click += async (_, _) => await OpenSettingsDialogAsync();

        var rightBtnHost = new Panel { Dock = DockStyle.Right, Width = 156, Padding = new Padding(8, 3, 0, 3), BackColor = Color.Transparent };
        rightBtnHost.Controls.Add(btnSettings);

        topRow.Controls.Add(leftFlow);
        topRow.Controls.Add(rightBtnHost);

        topStack.Controls.Add(lblHeader, 0, 0);
        topStack.Controls.Add(topRow, 0, 1);
        _topPanel.Controls.Add(topStack);

        // 2. Prompt Box + Quick Chips + Ask/Cancel/Retry
        _promptPanel.Dock = DockStyle.Fill;
        _promptPanel.Margin = new Padding(0, 8, 0, 8);
        _promptPanel.Padding = new Padding(10);

        var chipsFlow = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 32, WrapContents = false, AutoScroll = true, BackColor = Color.Transparent };
        AddQuickPromptChip(chipsFlow, "Sade dille açıkla", "Bu konuyu lise/üniversite başlangıç düzeyinde sade bir dille açıklar mısın?");
        AddQuickPromptChip(chipsFlow, "Bilinenler vs Belirsizlikler", "Bu konuda kesinleşmiş bilimsel bulgularla hâlâ tartışmalı/belirsiz noktaları netçe ayırır mısın?");
        AddQuickPromptChip(chipsFlow, "3 Takip Sorusu", "Bu düğümün ardından keşif yolculuğumda sorabileceğim 3 derin takip sorusu önerir misin?");
        AddQuickPromptChip(chipsFlow, "Benzetmeyle Sadeleştir", "Az önceki açıklamanı günlük hayattan bir benzetmeyle daha da basitleştirebilir misin?");
        AddQuickPromptChip(chipsFlow, "Karşıt Görüş", "Bu konudaki en güçlü bilimsel eleştiri veya alternatif yaklaşım nedir?");

        _txtPrompt.Dock = DockStyle.Fill;
        _txtPrompt.Properties.NullValuePrompt = "Seçili bilgi düğümü hakkında Gemini rehberine sorunuzu veya takip sorunuzu yazın...";
        _txtPrompt.Text = "Bu konuyu sade bir dille açıkla; bildiklerimizle henüz bilmediklerimizi ayır ve 3 takip sorusu öner.";

        var actionBar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 38, WrapContents = false, Padding = new Padding(0, 6, 0, 0), BackColor = Color.Transparent };
        _btnAsk.Text = "✦ Gemini'ye Gönder";
        _btnAsk.Size = new Size(160, 28);
        _btnAsk.Margin = new Padding(0, 0, 8, 0);
        _btnAsk.Appearance.BackColor = Color.FromArgb(67, 56, 202);
        _btnAsk.Appearance.ForeColor = Color.White;
        _btnAsk.Appearance.Font = AtlasTheme.BoldBodyFont;
        _btnAsk.Appearance.Options.UseBackColor = true;
        _btnAsk.Appearance.Options.UseForeColor = true;
        _btnAsk.Click += async (_, _) => await AskAsync(_txtPrompt.Text);

        _btnCancel.Text = "İptal";
        _btnCancel.Size = new Size(76, 28);
        _btnCancel.Margin = new Padding(0, 0, 8, 0);
        _btnCancel.Enabled = false;
        _btnCancel.Click += (_, _) => _activeCts?.Cancel();

        _btnRetry.Text = "Yeniden Dene";
        _btnRetry.Size = new Size(106, 28);
        _btnRetry.Margin = new Padding(0, 0, 12, 0);
        _btnRetry.Enabled = false;
        _btnRetry.Click += async (_, _) => await AskAsync(_lastQuestion);

        _lblProgressState.Margin = new Padding(0, 6, 0, 0);
        _lblProgressState.Appearance.Font = AtlasTheme.CaptionFont;
        _lblProgressState.Text = "Hazır. Sohbet geçmişi seçili düğümle birlikte korunur.";

        actionBar.Controls.AddRange(new Control[] { _btnAsk, _btnCancel, _btnRetry, _lblProgressState });

        _promptPanel.Controls.Add(_txtPrompt);
        _promptPanel.Controls.Add(actionBar);
        _promptPanel.Controls.Add(chipsFlow);

        // 3. Multi-Turn Conversation Transcript + Tools + Epistemic Disclaimer
        var answerGroup = new GroupControl { Text = "Çok Turlu AI Keşif Sohbeti", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8) };

        var answerTools = new Panel { Dock = DockStyle.Top, Height = 36, Padding = new Padding(8, 4, 8, 4), BackColor = Color.Transparent };
        _lblTurnBadge.Location = new Point(8, 9);
        _lblTurnBadge.Appearance.Font = AtlasTheme.BoldBodyFont;
        _lblTurnBadge.Text = "Sohbet Turu: 0";

        var toolsRight = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 490,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Color.Transparent
        };

        _btnSaveToJournal.Text = "✎ Sohbeti Günlüğe Kaydet";
        _btnSaveToJournal.Size = new Size(185, 26);
        _btnSaveToJournal.Enabled = false;
        _btnSaveToJournal.Appearance.BackColor = Color.FromArgb(4, 120, 87);
        _btnSaveToJournal.Appearance.ForeColor = Color.White;
        _btnSaveToJournal.Appearance.Options.UseBackColor = true;
        _btnSaveToJournal.Appearance.Options.UseForeColor = true;
        _btnSaveToJournal.Click += async (_, _) => await SaveConversationToJournalAsync();

        _btnCopyAnswer.Text = "📋 Kopyala";
        _btnCopyAnswer.Size = new Size(98, 26);
        _btnCopyAnswer.Enabled = false;
        _btnCopyAnswer.Margin = new Padding(6, 0, 0, 0);
        _btnCopyAnswer.Click += (_, _) =>
        {
            if (!string.IsNullOrWhiteSpace(_txtTranscript.Text))
            {
                Clipboard.SetText(_txtTranscript.Text);
                _nav.ShowStatus("AI sohbet dökümü panoya kopyalandı.");
            }
        };

        _btnClearChat.Text = "Sohbeti Temizle";
        _btnClearChat.Size = new Size(118, 26);
        _btnClearChat.Enabled = false;
        _btnClearChat.Margin = new Padding(6, 0, 0, 0);
        _btnClearChat.Click += (_, _) => ClearCurrentNodeThread();

        toolsRight.Controls.AddRange(new Control[] { _btnSaveToJournal, _btnCopyAnswer, _btnClearChat });
        answerTools.Controls.AddRange(new Control[] { toolsRight, _lblTurnBadge });

        _txtTranscript.Dock = DockStyle.Fill;
        _txtTranscript.Properties.ReadOnly = true;
        _txtTranscript.Properties.ScrollBars = ScrollBars.Vertical;
        _txtTranscript.Properties.Appearance.Font = new Font("Segoe UI", 10f);

        _disclaimerBar.Dock = DockStyle.Bottom;
        _disclaimerBar.Height = 30;
        _disclaimerBar.Padding = new Padding(8, 5, 8, 4);
        _lblDisclaimer.Dock = DockStyle.Fill;
        _lblDisclaimer.Appearance.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        _lblDisclaimer.Text = AiGuideService.DefaultEpistemicDisclaimer;
        _disclaimerBar.Controls.Add(_lblDisclaimer);

        answerGroup.Controls.Add(_txtTranscript);
        answerGroup.Controls.Add(answerTools);
        answerGroup.Controls.Add(_disclaimerBar);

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

        root.Controls.Add(_topPanel, 0, 0);
        root.Controls.Add(_promptPanel, 0, 1);
        root.Controls.Add(answerGroup, 0, 2);
        root.Controls.Add(srcGroup, 0, 3);

        Controls.Add(root);
    }

    private void ApplyThemeColors()
    {
        BackColor = AtlasTheme.SurfaceBg;
        _topPanel.Appearance.BackColor = AtlasTheme.CardBg;
        _topPanel.Appearance.Options.UseBackColor = true;
        _promptPanel.Appearance.BackColor = AtlasTheme.CardBg;
        _promptPanel.Appearance.Options.UseBackColor = true;
        _lblProgressState.Appearance.ForeColor = AtlasTheme.TextMuted;
        _lblTurnBadge.Appearance.ForeColor = AtlasTheme.TealAccent;
        _disclaimerBar.BackColor = AtlasTheme.WarningBannerBg;
        _lblDisclaimer.Appearance.ForeColor = AtlasTheme.WarningBannerFg;
    }

    private void AddQuickPromptChip(FlowLayoutPanel panel, string label, string promptText)
    {
        var btn = new SimpleButton { Text = label, Size = new Size(Math.Max(110, label.Length * 7 + 20), 26), Margin = new Padding(0, 0, 6, 0) };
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

        RenderCurrentNodeThread();
        await RefreshKeyStatusAsync();
    }

    private List<AiConversationTurn> GetThreadFor(Guid nodeId)
    {
        if (!_threadsByNode.TryGetValue(nodeId, out var list))
            _threadsByNode[nodeId] = list = new List<AiConversationTurn>();
        return list;
    }

    private void RenderCurrentNodeThread(string? pendingNotice = null)
    {
        if (_lkpNode.EditValue is not Guid nodeId)
            return;

        var thread = GetThreadFor(nodeId);
        var turnCount = thread.Count / 2;
        _lblTurnBadge.Text = $"Sohbet Turu: {turnCount}";
        _btnClearChat.Enabled = thread.Count > 0;
        _btnCopyAnswer.Enabled = thread.Count > 0;
        _btnSaveToJournal.Enabled = thread.Count > 0;

        if (thread.Count == 0 && string.IsNullOrWhiteSpace(pendingNotice))
        {
            _txtTranscript.Text = "Bu düğüm için henüz bir sohbet başlamadı. Yukarıdan hazır bir soru seçip veya kendi sorunuzu yazıp Gemini rehberiyle çok turlu keşfe başlayabilirsiniz.";
            return;
        }

        var sb = new StringBuilder();
        foreach (var turn in thread)
        {
            var isUser = string.Equals(turn.Role, "user", StringComparison.OrdinalIgnoreCase);
            var label = isUser ? "SEN" : "✦ GEMİNİ KEŞİF REHBERİ";
            sb.AppendLine($"━━━ [{label} • {turn.TimestampUtc.ToLocalTime():HH:mm}] ━━━");
            sb.AppendLine(turn.Text);
            sb.AppendLine();
        }

        if (!string.IsNullOrWhiteSpace(pendingNotice))
        {
            sb.AppendLine(pendingNotice);
        }

        _txtTranscript.Text = sb.ToString().TrimEnd();
        _txtTranscript.SelectionStart = _txtTranscript.Text.Length;
        _txtTranscript.ScrollToCaret();
    }

    private void ClearCurrentNodeThread()
    {
        if (_lkpNode.EditValue is not Guid nodeId)
            return;

        _threadsByNode.Remove(nodeId);
        RenderCurrentNodeThread();
        _nav.ShowStatus("Seçili düğümün sohbet geçmişi temizlendi.");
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
            _lblKeyStatus.Text = "○ API Anahtarı Yapılandırılmadı";
            _lblKeyStatus.Appearance.ForeColor = AtlasTheme.HypothesisColor;
        }
    }

    private async Task OpenSettingsDialogAsync()
    {
        using var dlg = new AiSettingsDialog(_settingsStore, _aiGenerator);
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

        var thread = GetThreadFor(nodeId);
        var historySnapshot = thread.ToList();

        _btnAsk.Enabled = false;
        _btnCancel.Enabled = true;
        _btnRetry.Enabled = false;
        _lblProgressState.Text = "⏳ Google Gemini yanıtı bekleniyor... (İptal edebilirsiniz)";
        _lblProgressState.Appearance.ForeColor = AtlasTheme.QuestionColor;
        RenderCurrentNodeThread($"⏳ Sorunuz gönderildi: \"{question.Trim()}\"\r\nGemini bağlamı ve sohbet geçmişini değerlendiriyor...");

        try
        {
            var answer = await _aiGuide.ExplainWithHistoryAsync(nodeId, question, historySnapshot, _activeCts.Token);
            _lblDisclaimer.Text = answer.EpistemicDisclaimer;

            _sourcesGrid.DataSource = answer.ContextSources.Select(s => new AiSourceRow(
                s.Title, s.AuthorOrOrganization, s.Publisher, s.ReliabilityNote, s.Url)).ToList();
            _sourcesView.PopulateColumns();
            if (_sourcesView.Columns["Url"] is { } cUrl) cUrl.Visible = false;

            if (answer.IsSuccess)
            {
                _lastModelUsed = answer.ModelName;
                thread.Add(new AiConversationTurn("user", question.Trim(), DateTime.UtcNow));
                thread.Add(new AiConversationTurn("assistant", answer.Content, DateTime.UtcNow));
                RenderCurrentNodeThread();

                _txtPrompt.Text = string.Empty;
                _lblProgressState.Text = $"✓ Yanıt alındı • {answer.ProviderName} ({answer.ModelName}) • Tur: {thread.Count / 2}";
                _lblProgressState.Appearance.ForeColor = AtlasTheme.EvidenceColor;
                _nav.ShowStatus($"AI sohbet yanıtı eklendi ({answer.ModelName}).");
            }
            else
            {
                RenderCurrentNodeThread($"[AI SERVİSİ BİLGİSİ — {answer.ErrorCode}]\r\n{answer.ErrorMessage}");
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

    private async Task SaveConversationToJournalAsync()
    {
        if (_lkpNode.EditValue is not Guid nodeId)
            return;

        var thread = GetThreadFor(nodeId);
        if (thread.Count == 0)
            return;

        var title = $"AI Sohbet Özeti ({_lastModelUsed}, {thread.Count / 2} tur)";
        var res = await _progressService.SaveJournalEntryAsync(null, nodeId, title, _txtTranscript.Text);
        _nav.ShowStatus(res.Message, !res.IsSuccess);
        if (res.IsSuccess)
        {
            XtraMessageBox.Show("Çok turlu AI sohbeti kişisel keşif günlüğünüze kaydedildi.", "Günlüğe Kaydedildi",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private sealed record NodeItem(Guid Id, string Display);
    private sealed record AiSourceRow(string Kaynak, string YazarKurum, string Yayın, string Güvenilirlik, string Url);
}
