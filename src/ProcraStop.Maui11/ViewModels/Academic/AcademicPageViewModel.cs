using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ProcraStop.Application.Academic.DTOs;
using ProcraStop.Application.Academic.Facade;
using System.Collections.ObjectModel;
using System.Globalization;
using ProcraStop.Maui11.Navigation;

namespace ProcraStop.Maui11.ViewModels.Academic;

public partial class AcademicPageViewModel : ObservableObject
{
    private static readonly CultureInfo SpanishCulture = CultureInfo.GetCultureInfo("es-ES");
    private readonly ICoursesFacade _coursesFacade;
    private readonly IAcademicScheduleFacade _scheduleFacade;
    private readonly List<ClassScheduleDto> _allSchedules = [];
    private readonly SemaphoreSlim _saveGate = new(1, 1);
    private Guid? _editingCourseId;
    private Guid? _editingScheduleId;

    [RelayCommand]
    private Task OpenAcademicHelpAsync(CourseDto course) =>
        ShellNavigation.GoToAsync(Routes.OpenAcademicHelp(courseId: course.Id));

    public ObservableCollection<CourseDto> Courses { get; } = [];
    public ObservableCollection<ClassScheduleDto> DaySchedules { get; } = [];
    public ObservableCollection<AcademicDayOption> Days { get; } = [];
    public IReadOnlyList<CourseColorOption> Colors { get; } =
    [
        new("#4075FF"), new("#46C771"), new("#F59E0B"),
        new("#8B5CF6"), new("#06B6D4"), new("#EC4899")
    ];
    public IReadOnlyList<int> ReminderOptions { get; } = [0, 5, 10, 15, 30, 45, 60];

    [ObservableProperty] public partial bool IsLoading { get; set; }
    [ObservableProperty] public partial bool IsRefreshing { get; set; }
    [ObservableProperty] public partial string? ErrorMessage { get; set; }
    [ObservableProperty] public partial string? ActionMessage { get; set; }
    [ObservableProperty] public partial bool IsCoursesSelected { get; set; } = true;
    [ObservableProperty] public partial bool IsCourseFormOpen { get; set; }
    [ObservableProperty] public partial bool IsScheduleFormOpen { get; set; }
    [ObservableProperty] public partial AcademicDayOption? SelectedDay { get; set; }

    [ObservableProperty] public partial string CourseName { get; set; } = string.Empty;
    [ObservableProperty] public partial string? CourseDescription { get; set; }
    [ObservableProperty] public partial CourseColorOption SelectedColor { get; set; }

    [ObservableProperty] public partial CourseDto? SelectedCourse { get; set; }
    [ObservableProperty] public partial TimeSpan StartTime { get; set; } = new(8, 0, 0);
    [ObservableProperty] public partial TimeSpan EndTime { get; set; } = new(9, 0, 0);
    [ObservableProperty] public partial string? Classroom { get; set; }
    [ObservableProperty] public partial string? Instructor { get; set; }
    [ObservableProperty] public partial int SelectedReminder { get; set; } = 15;

    public bool IsScheduleSelected => !IsCoursesSelected;
    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public bool HasActionMessage => !string.IsNullOrWhiteSpace(ActionMessage);
    public bool HasCourses => !IsLoading && !HasError && Courses.Count > 0;
    public bool IsCoursesEmpty => !IsLoading && !HasError && Courses.Count == 0;
    public bool HasSchedules => !IsLoading && !HasError && DaySchedules.Count > 0;
    public bool IsScheduleEmpty => !IsLoading && !HasError && DaySchedules.Count == 0;
    public int CourseCount => Courses.Count;
    public int WeeklyClassCount => _allSchedules.Count;
    public string CourseFormTitle => _editingCourseId.HasValue ? "Editar curso" : "Nuevo curso";
    public string ScheduleFormTitle => _editingScheduleId.HasValue ? "Editar clase" : "Programar clase";
    public string SelectedDayTitle => SelectedDay?.IsToday == true
        ? "Clases de hoy"
        : $"Clases del {SelectedDay?.DisplayName}";
    public string DaySummary => DaySchedules.Count == 1
        ? "1 clase programada"
        : $"{DaySchedules.Count} clases programadas";

    public AcademicPageViewModel(ICoursesFacade coursesFacade, IAcademicScheduleFacade scheduleFacade)
    {
        _coursesFacade = coursesFacade;
        _scheduleFacade = scheduleFacade;
        SelectedColor = Colors[0];
        BuildWeek();
    }

    [RelayCommand] public Task LoadAsync() => LoadCoreAsync(true);
    [RelayCommand] private Task RefreshAsync() => LoadCoreAsync(false);

    [RelayCommand]
    private void SelectSection(string? section)
    {
        IsCoursesSelected = !string.Equals(section, "schedule", StringComparison.Ordinal);
        CloseForms();
    }

    [RelayCommand]
    private void SelectDay(AcademicDayOption? day)
    {
        if (day is null) return;
        foreach (var option in Days)
            option.IsSelected = option.DayOfWeek == day.DayOfWeek;
        SelectedDay = day;
        FilterSchedules();
    }

    [RelayCommand]
    private void OpenCourseForm()
    {
        ResetCourseForm();
        IsCourseFormOpen = true;
    }

    [RelayCommand]
    private void EditCourse(CourseDto? course)
    {
        if (course is null) return;
        _editingCourseId = course.Id;
        CourseName = course.Name;
        CourseDescription = course.Description;
        SelectedColor = Colors.FirstOrDefault(x => x.Hex.Equals(course.Color, StringComparison.OrdinalIgnoreCase)) ?? Colors[0];
        IsCourseFormOpen = true;
        OnPropertyChanged(nameof(CourseFormTitle));
    }

    [RelayCommand]
    private async Task SaveCourseAsync()
    {
        if (string.IsNullOrWhiteSpace(CourseName))
        {
            ActionMessage = "Escribe un nombre para el curso.";
            return;
        }
        if (!await _saveGate.WaitAsync(0)) return;
        try
        {
            if (_editingCourseId.HasValue)
                await _coursesFacade.UpdateCourseAsync(new UpdateCourseRequest
                {
                    Id = _editingCourseId.Value, Name = CourseName.Trim(),
                    Description = Clean(CourseDescription), Color = SelectedColor.Hex
                });
            else
                await _coursesFacade.CreateCourseAsync(new CreateCourseRequest
                {
                    Name = CourseName.Trim(), Description = Clean(CourseDescription), Color = SelectedColor.Hex
                });
            ResetCourseForm();
            IsCourseFormOpen = false;
            await LoadCoreAsync(false);
        }
        catch (Exception ex) { ReportActionError("No pudimos guardar el curso.", ex); }
        finally { _saveGate.Release(); }
    }

    [RelayCommand]
    private void OpenScheduleForm()
    {
        ResetScheduleForm();
        IsScheduleFormOpen = true;
    }

    [RelayCommand]
    private void EditSchedule(ClassScheduleDto? schedule)
    {
        if (schedule is null) return;
        _editingScheduleId = schedule.Id;
        SelectedCourse = Courses.FirstOrDefault(x => x.Id == schedule.CourseId);
        StartTime = schedule.StartTime;
        EndTime = schedule.EndTime;
        Classroom = schedule.Classroom;
        Instructor = schedule.Instructor;
        SelectedReminder = schedule.ReminderMinutesBefore;
        IsScheduleFormOpen = true;
        OnPropertyChanged(nameof(ScheduleFormTitle));
    }

    [RelayCommand]
    private async Task SaveScheduleAsync()
    {
        if (SelectedCourse is null || SelectedDay is null)
        {
            ActionMessage = "Selecciona un curso y un día.";
            return;
        }
        if (EndTime <= StartTime)
        {
            ActionMessage = "La hora final debe ser posterior al inicio.";
            return;
        }
        if (!await _saveGate.WaitAsync(0)) return;
        try
        {
            if (_editingScheduleId.HasValue)
                await _scheduleFacade.UpdateScheduleAsync(new UpdateClassScheduleRequest
                {
                    Id = _editingScheduleId.Value, CourseId = SelectedCourse.Id,
                    DayOfWeek = SelectedDay.DayOfWeek, StartTime = StartTime, EndTime = EndTime,
                    Classroom = Clean(Classroom), Instructor = Clean(Instructor),
                    ReminderMinutesBefore = SelectedReminder
                });
            else
                await _scheduleFacade.CreateScheduleAsync(new CreateClassScheduleRequest
                {
                    CourseId = SelectedCourse.Id, DayOfWeek = SelectedDay.DayOfWeek,
                    StartTime = StartTime, EndTime = EndTime, Classroom = Clean(Classroom),
                    Instructor = Clean(Instructor), ReminderMinutesBefore = SelectedReminder
                });
            ResetScheduleForm();
            IsScheduleFormOpen = false;
            await LoadCoreAsync(false);
        }
        catch (Exception ex) { ReportActionError("No pudimos guardar la clase.", ex); }
        finally { _saveGate.Release(); }
    }

    [RelayCommand]
    private void CloseForms()
    {
        IsCourseFormOpen = false;
        IsScheduleFormOpen = false;
        ActionMessage = null;
    }

    private async Task LoadCoreAsync(bool showLoading)
    {
        if (IsLoading || IsRefreshing) return;
        if (showLoading) IsLoading = true; else IsRefreshing = true;
        ErrorMessage = null;
        ActionMessage = null;
        NotifyStates();
        try
        {
            var coursesTask = _coursesFacade.GetCoursesAsync();
            var schedulesTask = _scheduleFacade.GetScheduleAsync();
            await Task.WhenAll(coursesTask, schedulesTask);

            Courses.Clear();
            foreach (var course in (await coursesTask).OrderBy(x => x.Name)) Courses.Add(course);
            _allSchedules.Clear();
            _allSchedules.AddRange(await schedulesTask);
            SelectedCourse = Courses.FirstOrDefault(x => x.Id == SelectedCourse?.Id) ?? Courses.FirstOrDefault();
            UpdateDayCounts();
            FilterSchedules();
        }
        catch (Exception ex)
        {
            ErrorMessage = "No pudimos cargar tus cursos y horarios.";
            System.Diagnostics.Trace.WriteLine($"[PS-ACADEMIC] load: {ex}");
        }
        finally
        {
            IsLoading = false;
            IsRefreshing = false;
            NotifyStates();
        }
    }

    private void FilterSchedules()
    {
        DaySchedules.Clear();
        if (SelectedDay is not null)
            foreach (var item in _allSchedules.Where(x => x.DayOfWeek == SelectedDay.DayOfWeek).OrderBy(x => x.StartTime))
                DaySchedules.Add(item);
        OnPropertyChanged(nameof(SelectedDayTitle));
        OnPropertyChanged(nameof(DaySummary));
        NotifyStates();
    }

    private void BuildWeek()
    {
        var today = DateTime.Today;
        var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        for (var index = 0; index < 7; index++)
        {
            var date = monday.AddDays(index);
            Days.Add(new(date.DayOfWeek, date.ToString("ddd", SpanishCulture).TrimEnd('.'),
                date.Day.ToString(CultureInfo.InvariantCulture), date.ToString("dddd", SpanishCulture),
                date.Date == today, date.Date == today));
        }
        SelectedDay = Days.First(x => x.IsToday);
    }

    private void UpdateDayCounts()
    {
        foreach (var day in Days)
            day.ClassCount = _allSchedules.Count(x => x.DayOfWeek == day.DayOfWeek);
        OnPropertyChanged(nameof(CourseCount));
        OnPropertyChanged(nameof(WeeklyClassCount));
    }

    private void ResetCourseForm()
    {
        _editingCourseId = null;
        CourseName = string.Empty;
        CourseDescription = null;
        SelectedColor = Colors[0];
        ActionMessage = null;
        OnPropertyChanged(nameof(CourseFormTitle));
    }

    private void ResetScheduleForm()
    {
        _editingScheduleId = null;
        SelectedCourse = Courses.FirstOrDefault();
        StartTime = new(8, 0, 0);
        EndTime = new(9, 0, 0);
        Classroom = null;
        Instructor = null;
        SelectedReminder = 15;
        ActionMessage = null;
        OnPropertyChanged(nameof(ScheduleFormTitle));
    }

    partial void OnIsCoursesSelectedChanged(bool value) => OnPropertyChanged(nameof(IsScheduleSelected));
    partial void OnErrorMessageChanged(string? value) => NotifyStates();
    partial void OnActionMessageChanged(string? value) => OnPropertyChanged(nameof(HasActionMessage));

    private void NotifyStates()
    {
        OnPropertyChanged(nameof(HasError));
        OnPropertyChanged(nameof(HasCourses));
        OnPropertyChanged(nameof(IsCoursesEmpty));
        OnPropertyChanged(nameof(HasSchedules));
        OnPropertyChanged(nameof(IsScheduleEmpty));
    }

    private void ReportActionError(string message, Exception exception)
    {
        ActionMessage = message;
        System.Diagnostics.Trace.WriteLine($"[PS-ACADEMIC] action: {exception}");
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed partial class AcademicDayOption : ObservableObject
{
    public DayOfWeek DayOfWeek { get; }
    public string ShortName { get; }
    public string DayNumber { get; }
    public string DisplayName { get; }
    public bool IsToday { get; }
    [ObservableProperty] public partial bool IsSelected { get; set; }
    [ObservableProperty] public partial int ClassCount { get; set; }
    public bool HasClasses => ClassCount > 0;

    public AcademicDayOption(DayOfWeek dayOfWeek, string shortName, string dayNumber,
        string displayName, bool isToday, bool isSelected)
        => (DayOfWeek, ShortName, DayNumber, DisplayName, IsToday, IsSelected) =
            (dayOfWeek, shortName, dayNumber, displayName, isToday, isSelected);

    partial void OnClassCountChanged(int value) => OnPropertyChanged(nameof(HasClasses));
}

public sealed record CourseColorOption(string Hex);
