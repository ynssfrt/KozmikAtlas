using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using KozmikAtlas.Application.DTOs;
using KozmikAtlas.Application.Services;
using KozmikAtlas.Domain.Enums;
using KozmikAtlas.WinForms.Navigation;
using KozmikAtlas.WinForms.Theme;

namespace KozmikAtlas.WinForms.Views;

public sealed class PersonalTraceView : XtraUserControl
{
    private readonly ProgressService _progressService;
    private readonly ExplorationService _explorationService;
    private readonly INavigationHost _nav;

    private readonly GridControl _bookmarksGrid = new();
    private readonly GridView _bookmarksView = new();

    private readonly GridControl _journalGrid = new();
    private readonly GridView _journalView = new();
    private readonly TextEdit _txtNoteTitle = new();
    private readonly LookUpEdit _lkpNode = new();
    private readonly MemoEdit _txtNoteBody = new();

    private Guid? _editingEntryId;

    public PersonalTraceView(
        ProgressService progressService,
        ExplorationService explorationService,
        INavigationHost nav)
    {
        _progressService = progressService;
        _explorationService = explorationService;
        _nav = nav;
        InitializeLayout();
        AtlasTheme.ThemeChanged += () => BackColor = AtlasTheme.SurfaceBg;
    }

    private void InitializeLayout()
    {
        Dock = DockStyle.Fill;
        BackColor = AtlasTheme.SurfaceBg;
        Padding = new Padding(14);

        var split = new SplitContainerControl
        {
            Dock = DockStyle.Fill,
            SplitterPosition = 460
        };

        // Left: Bookmarks
        var grpBookmarks = new GroupControl { Text = "★ Yer İmlerim (Çift tıkla → Aç)", Dock = DockStyle.Fill };
        var bmToolbar = new Panel { Dock = DockStyle.Top, Height = 38 };
        var btnOpenBm = new SimpleButton { Text = "Düğümü Aç →", Location = new Point(6, 5), Size = new Size(120, 28) };
        btnOpenBm.Click += async (_, _) =>
        {
            if (_bookmarksView.GetFocusedRow() is BookmarkRow r)
                await _nav.OpenNodeDetailAsync(r.NodeId);
        };
        var btnRemoveBm = new SimpleButton { Text = "Yer İmini Kaldır", Location = new Point(132, 5), Size = new Size(125, 28) };
        btnRemoveBm.Click += async (_, _) =>
        {
            if (_bookmarksView.GetFocusedRow() is BookmarkRow r)
            {
                var res = await _progressService.ToggleBookmarkAsync(r.NodeId);
                _nav.ShowStatus(res.Message, !res.IsSuccess);
                await RefreshDataAsync();
            }
        };
        bmToolbar.Controls.AddRange(new Control[] { btnOpenBm, btnRemoveBm });

        _bookmarksGrid.Dock = DockStyle.Fill;
        _bookmarksGrid.MainView = _bookmarksView;
        _bookmarksGrid.ViewCollection.Add(_bookmarksView);
        _bookmarksView.OptionsBehavior.Editable = false;
        _bookmarksView.OptionsView.ShowGroupPanel = false;
        _bookmarksView.DoubleClick += async (_, _) =>
        {
            if (_bookmarksView.GetFocusedRow() is BookmarkRow r)
                await _nav.OpenNodeDetailAsync(r.NodeId);
        };

        grpBookmarks.Controls.Add(_bookmarksGrid);
        grpBookmarks.Controls.Add(bmToolbar);
        split.Panel1.Controls.Add(grpBookmarks);

        // Right: Personal Journal (CRUD)
        var grpJournal = new GroupControl { Text = "Kişisel Keşif Günlüğü ve Notlarım", Dock = DockStyle.Fill };
        var rightSplit = new SplitContainerControl
        {
            Dock = DockStyle.Fill,
            Horizontal = false,
            SplitterPosition = 260
        };

        _journalGrid.Dock = DockStyle.Fill;
        _journalGrid.MainView = _journalView;
        _journalGrid.ViewCollection.Add(_journalView);
        _journalView.OptionsBehavior.Editable = false;
        _journalView.OptionsView.ShowGroupPanel = false;
        _journalView.FocusedRowChanged += (_, _) => LoadFocusedJournalIntoEditor();
        rightSplit.Panel1.Controls.Add(_journalGrid);

        // Editor panel (responsive TableLayoutPanel)
        var editor = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 4,
            Padding = new Padding(10)
        };
        editor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 108));
        editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        editor.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));

        var lblTitle = new LabelControl { Text = "Not Başlığı:", Margin = new Padding(0, 7, 6, 0) };
        _txtNoteTitle.Dock = DockStyle.Fill;
        _txtNoteTitle.Margin = new Padding(0, 2, 0, 4);

        var lblLink = new LabelControl { Text = "Bağlı Düğüm:", Margin = new Padding(0, 7, 6, 0) };
        _lkpNode.Dock = DockStyle.Fill;
        _lkpNode.Margin = new Padding(0, 2, 0, 4);
        _lkpNode.Properties.DisplayMember = "Title";
        _lkpNode.Properties.ValueMember = "Id";
        _lkpNode.Properties.NullText = "(İsteğe bağlı — genel keşif notu)";
        _lkpNode.Properties.ShowHeader = false;

        var lblBody = new LabelControl { Text = "İçerik:", Margin = new Padding(0, 6, 6, 0) };
        _txtNoteBody.Dock = DockStyle.Fill;
        _txtNoteBody.Margin = new Padding(0, 2, 0, 6);

        var btnRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = false,
            Padding = new Padding(0, 4, 0, 0),
            BackColor = Color.Transparent
        };

        var btnNew = new SimpleButton { Text = "Yeni Not", Size = new Size(95, 28), Margin = new Padding(0, 0, 8, 0) };
        btnNew.Click += (_, _) => ClearEditor();

        var btnSave = new SimpleButton { Text = "Kaydet", Size = new Size(105, 28), Margin = new Padding(0, 0, 8, 0) };
        btnSave.Appearance.BackColor = AtlasTheme.NavyPrimary;
        btnSave.Appearance.ForeColor = Color.White;
        btnSave.Appearance.Options.UseBackColor = true;
        btnSave.Appearance.Options.UseForeColor = true;
        btnSave.Click += async (_, _) => await SaveJournalAsync();

        var btnDelete = new SimpleButton { Text = "Notu Sil", Size = new Size(95, 28) };
        btnDelete.Appearance.BackColor = Color.FromArgb(185, 28, 28);
        btnDelete.Appearance.ForeColor = Color.White;
        btnDelete.Appearance.Options.UseBackColor = true;
        btnDelete.Appearance.Options.UseForeColor = true;
        btnDelete.Click += async (_, _) => await DeleteJournalAsync();

        btnRow.Controls.AddRange(new Control[] { btnNew, btnSave, btnDelete });

        editor.Controls.Add(lblTitle, 0, 0);
        editor.Controls.Add(_txtNoteTitle, 1, 0);
        editor.Controls.Add(lblLink, 0, 1);
        editor.Controls.Add(_lkpNode, 1, 1);
        editor.Controls.Add(lblBody, 0, 2);
        editor.Controls.Add(_txtNoteBody, 1, 2);
        editor.Controls.Add(btnRow, 1, 3);
        rightSplit.Panel2.Controls.Add(editor);

        grpJournal.Controls.Add(rightSplit);
        split.Panel2.Controls.Add(grpJournal);

        Controls.Add(split);
    }

    public async Task RefreshDataAsync()
    {
        var nodes = await _explorationService.SearchNodesAsync(new KnowledgeSearchCriteria());
        var lookupItems = new List<NodeLookupItem> { new(Guid.Empty, "(Bağımsız Genel Not)") };
        lookupItems.AddRange(nodes.Select(n => new NodeLookupItem(n.Id, $"[{n.NodeTypeName}] {n.Title}")));
        _lkpNode.Properties.DataSource = lookupItems;

        var bookmarks = await _progressService.GetBookmarksAsync();
        _bookmarksGrid.DataSource = bookmarks.Select(b => new BookmarkRow(
            b.NodeId,
            b.NodeTypeName,
            b.DomainName,
            b.NodeTitle,
            b.ProgressStatus.ToDisplayName(),
            b.CreatedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm"))).ToList();
        _bookmarksView.PopulateColumns();
        if (_bookmarksView.Columns["NodeId"] is { } bcId) bcId.Visible = false;

        var entries = await _progressService.GetJournalEntriesAsync();
        _journalGrid.DataSource = entries.Select(e => new JournalRow(
            e.Id,
            e.NodeId,
            e.Title,
            e.NodeTitle ?? "(Genel)",
            e.Body,
            e.UpdatedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm"))).ToList();
        _journalView.PopulateColumns();
        if (_journalView.Columns["Id"] is { } jcId) jcId.Visible = false;
        if (_journalView.Columns["NodeId"] is { } jcNId) jcNId.Visible = false;
    }

    private void LoadFocusedJournalIntoEditor()
    {
        if (_journalView.GetFocusedRow() is not JournalRow row)
            return;

        _editingEntryId = row.Id;
        _txtNoteTitle.Text = row.Başlık;
        _txtNoteBody.Text = row.İçerik;
        _lkpNode.EditValue = row.NodeId ?? Guid.Empty;
    }

    private void ClearEditor()
    {
        _editingEntryId = null;
        _txtNoteTitle.Text = string.Empty;
        _txtNoteBody.Text = string.Empty;
        _lkpNode.EditValue = Guid.Empty;
        _txtNoteTitle.Focus();
    }

    private async Task SaveJournalAsync()
    {
        Guid? nodeId = _lkpNode.EditValue is Guid g && g != Guid.Empty ? g : null;
        var res = await _progressService.SaveJournalEntryAsync(
            _editingEntryId,
            nodeId,
            _txtNoteTitle.Text,
            _txtNoteBody.Text);

        _nav.ShowStatus(res.Message, !res.IsSuccess);
        if (!res.IsSuccess)
        {
            XtraMessageBox.Show(res.Message, "Doğrulama Uyarısı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        ClearEditor();
        await RefreshDataAsync();
    }

    private async Task DeleteJournalAsync()
    {
        if (!_editingEntryId.HasValue)
            return;

        if (XtraMessageBox.Show("Seçili kişisel notu silmek istiyor musunuz?", "Notu Sil",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        var res = await _progressService.DeleteJournalEntryAsync(_editingEntryId.Value);
        _nav.ShowStatus(res.Message, !res.IsSuccess);
        ClearEditor();
        await RefreshDataAsync();
    }

    private sealed record NodeLookupItem(Guid Id, string Title);
    private sealed record BookmarkRow(Guid NodeId, string Tür, string Alan, string Başlık, string İlerleme, string Tarih);
    private sealed record JournalRow(Guid Id, Guid? NodeId, string Başlık, string BağlıDüğüm, string İçerik, string Güncellendi);
}
