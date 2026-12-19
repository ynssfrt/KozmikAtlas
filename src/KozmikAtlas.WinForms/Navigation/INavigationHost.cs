using KozmikAtlas.Domain.Enums;

namespace KozmikAtlas.WinForms.Navigation;

public interface INavigationHost
{
    Task OpenDashboardAsync();
    Task OpenNodeDetailAsync(Guid nodeId);
    Task OpenSearchAsync(DomainKind? domain = null, string? query = null, string? tag = null);
    Task OpenMapAsync(DomainKind? domain = null, Guid? focusNodeId = null, bool neighborhoodOnly = false);
    Task OpenTimelineAndScaleAsync();
    Task OpenRoutesAsync(Guid? pathId = null, Guid? seedStartingNodeId = null);
    Task OpenHypothesisCompareAsync(Guid? leftHypothesisId = null, Guid? rightHypothesisId = null);
    Task OpenAiGuideAsync(Guid? nodeId = null);
    Task OpenPersonalTraceAsync();
    Task OpenReportAsync();
    Task OpenContentManagementAsync();
    Task GoBackAsync();
    void ShowStatus(string message, bool isError = false);
}
