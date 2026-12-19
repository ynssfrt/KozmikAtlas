using System.IO;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;
using KozmikAtlas.Application.DTOs;
using KozmikAtlas.Application.Services;
using KozmikAtlas.WinForms.Dialogs;
using KozmikAtlas.WinForms.Navigation;
using KozmikAtlas.WinForms.Theme;

namespace KozmikAtlas.WinForms.Views;

public sealed class ContentManagementView : XtraUserControl
{
    private readonly ExplorationService _explorationService;
    private readonly KnowledgeManagementService _managementService;
    private readonly ContentPackageService _packageService;
    private readonly INavigationHost _nav;

    private readonly GridControl _nodesGrid = new();
    private readonly GridView _nodesView = new();

    private readonly GridControl _relationsGrid = new();
    private readonly GridView _relationsView = new();

    private readonly GridControl _sourcesGrid = new();
    private readonly GridView _sourcesView = new();
    private readonly LookUpEdit _lkpEvidenceForLink = new();
    private readonly TextEdit _txtLinkNote = new();

    private readonly GridControl _pathsGrid = new();
    private readonly GridView _pathsView = new();

    private IReadOnlyList<NodeSummaryDto> _cachedNodes = Array.Empty<NodeSummaryDto>();
    private IReadOnlyList<SourceDto> _cachedSources = Array.Empty<SourceDto>();

    public ContentManagementView(
        ExplorationService explorationService,
        KnowledgeManagementService managementService,
        ContentPackageService packageService,
        INavigationHost nav)
    {
        _explorationService = explorationService;
        _managementService = managementService;
        _packageService = packageService;
        _nav = nav;
        InitializeLayout();
        AtlasTheme.ThemeChanged += () => BackColor = AtlasTheme.SurfaceBg;
    }

    private void InitializeLayout()
    {
        Dock = DockStyle.Fill;
        BackColor = AtlasTheme.SurfaceBg;
        Padding = new Padding(12);

        var tabs = new XtraTabControl { Dock = DockStyle.Fill };

        // Tab 1: Nodes CRUD
        var tabNodes = new XtraTabPage { Text = "Bilgi Düğümleri (CRUD)" };
        BuildNodesTab(tabNodes);

        // Tab 2: Relations CRUD
        var tabRelations = new XtraTabPage { Text = "İlişkiler (CRUD)" };
        BuildRelationsTab(tabRelations);

        // Tab 3: Sources & Evidence Linking CRUD
        var tabSources = new XtraTabPage { Text = "Kaynaklar ve Kanıt Bağlantıları (CRUD)" };
        BuildSourcesTab(tabSources);

        // Tab 4: Paths Management
        var tabPaths = new XtraTabPage { Text = "Keşif Rotaları Yönetimi" };
        BuildPathsTab(tabPaths);

        tabs.TabPages.AddRange(new[] { tabNodes, tabRelations, tabSources, tabPaths });
        Controls.Add(tabs);
    }

    private void BuildNodesTab(XtraTabPage page)
    {
        var bar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            Padding = new Padding(8, 8, 8, 6)
        };
        var btnAdd = CreateButton("+ Yeni Düğüm", 125, AtlasTheme.EvidenceColor, async () => await AddNodeAsync());
        var btnEdit = CreateButton("Düzenle", 92, AtlasTheme.NavyPrimary, async () => await EditSelectedNodeAsync());
        var btnDelete = CreateButton("Sil", 68, Color.FromArgb(185, 28, 28), async () => await DeleteSelectedNodeAsync());
        var btnOpen = CreateButton("Ayrıntıda Gör →", 122, AtlasTheme.TealAccent, async () =>
        {
            if (_nodesView.GetFocusedRow() is NodeRow r)
                await _nav.OpenNodeDetailAsync(r.Id);
        });
        var btnExportJson = CreateButton("⬇ JSON Dışa Aktar", 138, Color.FromArgb(30, 58, 95), async () => await ExportJsonPackageAsync());
        var btnImportJson = CreateButton("⬆ JSON İçe Aktar", 134, Color.FromArgb(124, 58, 237), async () => await ImportJsonPackageAsync());
        bar.Controls.AddRange(new Control[] { btnAdd, btnEdit, btnDelete, btnOpen, btnExportJson, btnImportJson });

        ConfigureGrid(_nodesGrid, _nodesView);
        _nodesView.DoubleClick += async (_, _) => await EditSelectedNodeAsync();

        page.Controls.Add(_nodesGrid);
        page.Controls.Add(bar);
    }

    private void BuildRelationsTab(XtraTabPage page)
    {
        var bar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            Padding = new Padding(8, 8, 8, 6)
        };
        var btnAdd = CreateButton("+ Yeni İlişki", 125, AtlasTheme.EvidenceColor, async () => await AddRelationAsync());
        var btnDelete = CreateButton("Seçiliyi Sil", 105, Color.FromArgb(185, 28, 28), async () => await DeleteSelectedRelationAsync());
        bar.Controls.AddRange(new Control[] { btnAdd, btnDelete });

        ConfigureGrid(_relationsGrid, _relationsView);
        page.Controls.Add(_relationsGrid);
        page.Controls.Add(bar);
    }

    private void BuildSourcesTab(XtraTabPage page)
    {
        var barStack = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(8, 6, 8, 6)
        };
        barStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        barStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var row1 = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
        var btnAdd = CreateButton("+ Yeni Kaynak", 128, AtlasTheme.EvidenceColor, async () => await AddSourceAsync());
        var btnEdit = CreateButton("Düzenle", 92, AtlasTheme.NavyPrimary, async () => await EditSelectedSourceAsync());
        var btnDelete = CreateButton("Sil", 68, Color.FromArgb(185, 28, 28), async () => await DeleteSelectedSourceAsync());
        row1.Controls.AddRange(new Control[] { btnAdd, btnEdit, btnDelete });

        var row2 = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Padding = new Padding(0, 4, 0, 0) };
        var lblLink = new LabelControl { Text = "Seçili Kaynağı Kanıta Bağla:", Margin = new Padding(0, 6, 8, 0) };
        lblLink.Appearance.Font = AtlasTheme.BoldBodyFont;

        _lkpEvidenceForLink.Size = new Size(280, 26);
        _lkpEvidenceForLink.Margin = new Padding(0, 1, 8, 2);
        _lkpEvidenceForLink.Properties.DisplayMember = "Title";
        _lkpEvidenceForLink.Properties.ValueMember = "Id";
        _lkpEvidenceForLink.Properties.NullText = "Kanıt düğümü seçin...";
        _lkpEvidenceForLink.Properties.ShowHeader = false;

        _txtLinkNote.Size = new Size(195, 26);
        _txtLinkNote.Margin = new Padding(0, 1, 8, 2);
        _txtLinkNote.Properties.NullValuePrompt = "Bağlantı notu (isteğe bağlı)...";

        var btnLink = CreateButton("Kanıta Bağla", 108, AtlasTheme.TealAccent, async () => await LinkSelectedSourceToEvidenceAsync());
        row2.Controls.AddRange(new Control[] { lblLink, _lkpEvidenceForLink, _txtLinkNote, btnLink });

        barStack.Controls.Add(row1, 0, 0);
        barStack.Controls.Add(row2, 0, 1);

        ConfigureGrid(_sourcesGrid, _sourcesView);
        _sourcesView.DoubleClick += async (_, _) => await EditSelectedSourceAsync();

        page.Controls.Add(_sourcesGrid);
        page.Controls.Add(barStack);
    }

    private void BuildPathsTab(XtraTabPage page)
    {
        var bar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            Padding = new Padding(8, 8, 8, 6)
        };
        var btnAdd = CreateButton("+ Yeni Rota", 112, Color.FromArgb(4, 120, 87), async () => await EditOrAddPathAsync(null));
        var btnEdit = CreateButton("✎ Düzenle", 98, Color.FromArgb(15, 30, 54), async () =>
        {
            if (_pathsView.GetFocusedRow() is PathMgmtRow r)
            {
                var detail = await _explorationService.GetPathDetailAsync(r.Id);
                if (detail is not null)
                    await EditOrAddPathAsync(detail);
            }
        });
        var btnPublish = CreateButton("✓ Yayınla", 96, Color.FromArgb(13, 122, 122), async () => await ChangeSelectedPathStatusAsync(Domain.Enums.PathStatus.Published));
        var btnArchive = CreateButton("Arşivle", 82, Color.FromArgb(100, 116, 139), async () => await ChangeSelectedPathStatusAsync(Domain.Enums.PathStatus.Archived));
        var btnOpen = CreateButton("Görüntüle →", 108, Color.FromArgb(67, 56, 202), async () =>
        {
            if (_pathsView.GetFocusedRow() is PathMgmtRow r)
                await _nav.OpenRoutesAsync(r.Id);
        });
        var btnDelete = CreateButton("Rotayı Sil", 95, Color.FromArgb(185, 28, 28), async () => await DeleteSelectedPathAsync());
        bar.Controls.AddRange(new Control[] { btnAdd, btnEdit, btnPublish, btnArchive, btnOpen, btnDelete });

        ConfigureGrid(_pathsGrid, _pathsView);
        page.Controls.Add(_pathsGrid);
        page.Controls.Add(bar);
    }

    private static SimpleButton CreateButton(string text, int width, Color bg, Func<Task> onClick)
    {
        var btn = new SimpleButton { Text = text, Size = new Size(width, 28), Margin = new Padding(0, 0, 8, 4) };
        btn.Appearance.BackColor = bg;
        btn.Appearance.ForeColor = Color.White;
        btn.Appearance.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
        btn.Appearance.Options.UseBackColor = true;
        btn.Appearance.Options.UseForeColor = true;
        btn.Click += async (_, _) => await onClick();
        return btn;
    }

    private static void ConfigureGrid(GridControl grid, GridView view)
    {
        grid.Dock = DockStyle.Fill;
        grid.MainView = view;
        grid.ViewCollection.Add(view);
        view.OptionsBehavior.Editable = false;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsView.EnableAppearanceEvenRow = true;
        view.RowHeight = 28;
    }

    public async Task RefreshDataAsync()
    {
        _cachedNodes = await _explorationService.SearchNodesAsync(new KnowledgeSearchCriteria());
        _nodesGrid.DataSource = _cachedNodes.Select(n => new NodeRow(
            n.Id, n.NodeTypeName, n.DomainName, n.Title, n.DifficultyName, n.EpistemicLabel, n.Tags)).ToList();
        _nodesView.PopulateColumns();
        if (_nodesView.Columns["Id"] is { } nId) nId.Visible = false;

        var relations = await _managementService.GetAllRelationsAsync();
        _relationsGrid.DataSource = relations.Select(r => new RelationMgmtRow(
            r.Id, r.SourceNodeType, r.SourceNodeTitle, r.RelationTypeName, r.TargetNodeType, r.TargetNodeTitle, r.Label)).ToList();
        _relationsView.PopulateColumns();
        if (_relationsView.Columns["Id"] is { } rId) rId.Visible = false;

        _cachedSources = await _managementService.GetAllSourcesAsync();
        _sourcesGrid.DataSource = _cachedSources.Select(s => new SourceMgmtRow(
            s.Id, s.Title, s.AuthorOrOrganization, s.Publisher, s.Url, s.AccessedAt.ToLocalTime().ToString("dd.MM.yyyy"))).ToList();
        _sourcesView.PopulateColumns();
        if (_sourcesView.Columns["Id"] is { } sId) sId.Visible = false;

        var evidenceNodes = _cachedNodes.Where(n => n.NodeTypeName == "Kanıt")
            .Select(n => new { n.Id, Title = $"[{n.DomainName}] {n.Title}" }).ToList();
        _lkpEvidenceForLink.Properties.DataSource = evidenceNodes;

        var paths = await _explorationService.GetAllPathsAsync();
        _pathsGrid.DataSource = paths.Select(p => new PathMgmtRow(
            p.Id, p.Title, p.DomainName, p.StrategyName, p.TotalSteps, p.StatusName)).ToList();
        _pathsView.PopulateColumns();
        if (_pathsView.Columns["Id"] is { } pId) pId.Visible = false;
    }

    private async Task AddNodeAsync()
    {
        using var dlg = new NodeEditorDialog();
        if (dlg.ShowDialog(FindForm()) != DialogResult.OK || dlg.ResultRequest is null)
            return;

        var res = await _managementService.SaveNodeAsync(dlg.ResultRequest);
        HandleResult(res.IsSuccess, res.Message);
        if (res.IsSuccess)
            await RefreshDataAsync();
    }

    private async Task EditSelectedNodeAsync()
    {
        if (_nodesView.GetFocusedRow() is not NodeRow row)
            return;

        var detail = await _explorationService.GetNodeDetailAsync(row.Id, markViewed: false);
        if (detail is null)
            return;

        using var dlg = new NodeEditorDialog(detail);
        if (dlg.ShowDialog(FindForm()) != DialogResult.OK || dlg.ResultRequest is null)
            return;

        var res = await _managementService.SaveNodeAsync(dlg.ResultRequest);
        HandleResult(res.IsSuccess, res.Message);
        if (res.IsSuccess)
            await RefreshDataAsync();
    }

    private async Task DeleteSelectedNodeAsync()
    {
        if (_nodesView.GetFocusedRow() is not NodeRow row)
            return;

        // Data integrity rule 4: Show dependent records before confirming delete
        var deps = await _managementService.GetNodeDependenciesAsync(row.Id);
        var confirmMsg =
            $"'{deps.NodeTitle}' düğümünü silmek üzeresiniz.\n\n" +
            $"Bağlı kayıtlar:\n" +
            $"• İlişki sayısı: {deps.RelationCount}\n" +
            $"• Rota adımı sayısı: {deps.PathStepCount}\n" +
            $"• İlerleme/Yer imi kaydı: {deps.ProgressCount} / {deps.BookmarkCount}\n" +
            $"• Kanıt-kaynak bağı: {deps.EvidenceSourceCount}\n" +
            $"• Günlük notları (korunur, düğüm bağı kalkar): {deps.JournalCount}\n\n" +
            $"Silme işlemini onaylıyor musunuz?";

        if (XtraMessageBox.Show(confirmMsg, "Silme Onayı ve Bağımlılık Özeti",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        var res = await _managementService.DeleteNodeAsync(row.Id);
        HandleResult(res.IsSuccess, res.Message);
        if (res.IsSuccess)
            await RefreshDataAsync();
    }

    private async Task AddRelationAsync()
    {
        using var dlg = new RelationEditorDialog(_cachedNodes);
        if (dlg.ShowDialog(FindForm()) != DialogResult.OK || dlg.ResultRequest is null)
            return;

        var res = await _managementService.SaveRelationAsync(dlg.ResultRequest);
        HandleResult(res.IsSuccess, res.Message);
        if (res.IsSuccess)
            await RefreshDataAsync();
    }

    private async Task DeleteSelectedRelationAsync()
    {
        if (_relationsView.GetFocusedRow() is not RelationMgmtRow row)
            return;

        if (XtraMessageBox.Show("Seçili ilişkiyi silmek istiyor musunuz?", "İlişkiyi Sil",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        var res = await _managementService.DeleteRelationAsync(row.Id);
        HandleResult(res.IsSuccess, res.Message);
        if (res.IsSuccess)
            await RefreshDataAsync();
    }

    private async Task AddSourceAsync()
    {
        using var dlg = new SourceEditorDialog();
        if (dlg.ShowDialog(FindForm()) != DialogResult.OK || dlg.ResultRequest is null)
            return;

        var res = await _managementService.SaveSourceAsync(dlg.ResultRequest);
        HandleResult(res.IsSuccess, res.Message);
        if (res.IsSuccess)
            await RefreshDataAsync();
    }

    private async Task EditSelectedSourceAsync()
    {
        if (_sourcesView.GetFocusedRow() is not SourceMgmtRow row)
            return;

        var dto = _cachedSources.FirstOrDefault(s => s.Id == row.Id);
        if (dto is null)
            return;

        using var dlg = new SourceEditorDialog(dto);
        if (dlg.ShowDialog(FindForm()) != DialogResult.OK || dlg.ResultRequest is null)
            return;

        var res = await _managementService.SaveSourceAsync(dlg.ResultRequest);
        HandleResult(res.IsSuccess, res.Message);
        if (res.IsSuccess)
            await RefreshDataAsync();
    }

    private async Task DeleteSelectedSourceAsync()
    {
        if (_sourcesView.GetFocusedRow() is not SourceMgmtRow row)
            return;

        if (XtraMessageBox.Show($"'{row.Başlık}' kaynağını silmek istiyor musunuz?", "Kaynağı Sil",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        var res = await _managementService.DeleteSourceAsync(row.Id);
        HandleResult(res.IsSuccess, res.Message);
        if (res.IsSuccess)
            await RefreshDataAsync();
    }

    private async Task LinkSelectedSourceToEvidenceAsync()
    {
        if (_sourcesView.GetFocusedRow() is not SourceMgmtRow srcRow)
        {
            XtraMessageBox.Show("Lütfen tablodan bir kaynak seçin.", "Kaynak Seçin", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (_lkpEvidenceForLink.EditValue is not Guid evidenceId)
        {
            XtraMessageBox.Show("Lütfen bağlanacak bir Kanıt düğümü seçin.", "Kanıt Seçin", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var res = await _managementService.LinkSourceToEvidenceAsync(evidenceId, srcRow.Id, _txtLinkNote.Text);
        HandleResult(res.IsSuccess, res.Message);
        if (res.IsSuccess)
            _txtLinkNote.Text = string.Empty;
    }

    private async Task EditOrAddPathAsync(PathDetailDto? existing)
    {
        using var dlg = new PathEditorDialog(_cachedNodes, existing);
        if (dlg.ShowDialog(FindForm()) != DialogResult.OK || dlg.ResultRequest is null)
            return;

        var res = await _managementService.SavePathAsync(dlg.ResultRequest);
        HandleResult(res.IsSuccess, res.Message);
        if (res.IsSuccess)
            await RefreshDataAsync();
    }

    private async Task ChangeSelectedPathStatusAsync(Domain.Enums.PathStatus status)
    {
        if (_pathsView.GetFocusedRow() is not PathMgmtRow row)
            return;

        var res = await _managementService.SetPathStatusAsync(row.Id, status);
        HandleResult(res.IsSuccess, res.Message);
        if (res.IsSuccess)
            await RefreshDataAsync();
    }

    private async Task DeleteSelectedPathAsync()
    {
        if (_pathsView.GetFocusedRow() is not PathMgmtRow row)
            return;

        if (XtraMessageBox.Show($"'{row.Başlık}' rotasını silmek istiyor musunuz?", "Rotayı Sil",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        var res = await _managementService.DeletePathAsync(row.Id);
        HandleResult(res.IsSuccess, res.Message);
        if (res.IsSuccess)
            await RefreshDataAsync();
    }

    private async Task ExportJsonPackageAsync()
    {
        using var sfd = new SaveFileDialog
        {
            Title = "Kozmik Atlas İçerik Paketini JSON Olarak Dışa Aktar",
            Filter = "JSON İçerik Paketi (*.json)|*.json",
            FileName = $"KozmikAtlas_IcerikPaketi_{DateTime.Now:yyyyMMdd}.json"
        };

        if (sfd.ShowDialog(FindForm()) != DialogResult.OK)
            return;

        var json = await _packageService.ExportPackageJsonAsync();
        await File.WriteAllTextAsync(sfd.FileName, json);
        _nav.ShowStatus($"İçerik paketi dışa aktarıldı: {sfd.FileName}");
        XtraMessageBox.Show($"Tüm düğümler, kaynaklar ve ilişkiler JSON paketi olarak kaydedildi:\n{sfd.FileName}",
            "Dışa Aktarma Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private async Task ImportJsonPackageAsync()
    {
        using var ofd = new OpenFileDialog
        {
            Title = "Kozmik Atlas JSON İçerik Paketini İçe Aktar",
            Filter = "JSON İçerik Paketi (*.json)|*.json"
        };

        if (ofd.ShowDialog(FindForm()) != DialogResult.OK)
            return;

        var json = await File.ReadAllTextAsync(ofd.FileName);
        var res = await _packageService.ImportPackageJsonAsync(json);
        HandleResult(res.IsSuccess, res.Message);
        if (res.IsSuccess)
        {
            XtraMessageBox.Show(res.Message, "İçe Aktarma Tamamlandı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            await RefreshDataAsync();
        }
    }

    private void HandleResult(bool isSuccess, string message)
    {
        _nav.ShowStatus(message, !isSuccess);
        if (!isSuccess)
            XtraMessageBox.Show(message, "Doğrulama / İşlem Uyarısı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private sealed record NodeRow(Guid Id, string Tür, string Alan, string Başlık, string Zorluk, string BilimselStatü, string Etiketler);
    private sealed record RelationMgmtRow(Guid Id, string KaynakTür, string KaynakDüğüm, string İlişki, string HedefTür, string HedefDüğüm, string Etiket);
    private sealed record SourceMgmtRow(Guid Id, string Başlık, string YazarKurum, string Yayın, string Url, string Erişim);
    private sealed record PathMgmtRow(Guid Id, string Başlık, string Alan, string Strateji, int AdımSayısı, string Durum);
}
