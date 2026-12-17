using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using ProcraStop.Application.StudyTechniques.Services;

namespace ProcraStop.Maui11.ViewModels.StudyTechniques;

public partial class TechniqueLibraryPageViewModel : ObservableObject
{
    private readonly IReadOnlyList<TechniqueCard> _all;
    public TechniqueLibraryPageViewModel(StudyTechniqueCatalogService catalog)
    {
        _all = catalog.GetAll().Select(x => new TechniqueCard(x.Name, x.Purpose, x.BestFor, $"{x.RecommendedMinutes} min")).ToArray();
        ApplyFilter();
    }
    public ObservableCollection<TechniqueCard> Techniques { get; } = [];
    [ObservableProperty] private string searchText = string.Empty;
    partial void OnSearchTextChanged(string value) => ApplyFilter();
    private void ApplyFilter()
    {
        var query = SearchText?.Trim() ?? string.Empty;
        var filtered = string.IsNullOrEmpty(query) ? _all : _all.Where(x => x.Name.Contains(query, StringComparison.OrdinalIgnoreCase) || x.Purpose.Contains(query, StringComparison.OrdinalIgnoreCase) || x.BestFor.Contains(query, StringComparison.OrdinalIgnoreCase));
        Techniques.Clear(); foreach (var item in filtered) Techniques.Add(item);
    }
}
public sealed record TechniqueCard(string Name, string Purpose, string BestFor, string Duration);
