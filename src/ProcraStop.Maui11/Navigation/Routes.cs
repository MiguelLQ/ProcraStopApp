namespace ProcraStop.Maui11.Navigation;

/// <summary>
/// Contratos de rutas de Shell (kebab-case, estables). Fuente única:
/// skill procra-uiux → shell-navigation.md §10.6 (nada de strings mágicos
/// dispersos).
/// </summary>
public static class Routes
{
    // ---- Rutas de jerarquía (ShellContent en AppShell.xaml) ----
    public const string Dashboard = "DashboardPage";
    public const string Tasks = "TasksPage";
    public const string Habits = "HabitsPage";
    public const string Settings = "SettingsPage";
    public const string CollaborativeProjects = "CollaborativeProjectsPage";
    public const string AppUsage = "AppUsagePage";

    // ---- Rutas globales (Routing.RegisterRoute; páginas apilables/modales) ----
    public const string TaskEditor = "task-editor";
    public const string CreateHabit = "create-habit";
    public const string HabitDetail = "habit-detail";
    public const string NotificationCenter = "notification-center";
    public const string Academic = "courses-schedule";
    public const string AcademicHelp = "academic-help";
    public const string AcademicHelpDetail = "academic-help-detail";
    public const string StudyTools = "study-tools";
    public const string Pomodoro = "study-pomodoro";
    public const string TechniqueLibrary = "study-techniques";
    public const string StudyHistory = "study-history";
    public const string ExamPreparation = "exam-preparation";
    public const string Motivation = "motivation-progress";
    public const string DesignSystem = "design-system";

    public static string CreateTaskEditor(string activityType)
        => $"{TaskEditor}?activityType={Uri.EscapeDataString(activityType)}";

    public static string EditTaskEditor(Guid taskId)
        => $"{TaskEditor}?taskId={taskId:D}";

    public static string OpenHabitDetail(Guid habitId)
        => $"{HabitDetail}?habitId={habitId:D}";

    public static string OpenAcademicHelpDetail(Guid requestId)
        => $"{AcademicHelpDetail}?id={requestId:D}";

    public static string OpenAcademicHelp(Guid? courseId = null, Guid? taskId = null)
    {
        var values = new List<string>();
        if (courseId.HasValue) values.Add($"courseId={courseId:D}");
        if (taskId.HasValue) values.Add($"taskId={taskId:D}");
        return values.Count == 0 ? AcademicHelp : $"{AcademicHelp}?{string.Join('&', values)}";
    }

    public static string OpenExamPreparation(Guid? taskId = null) =>
        taskId.HasValue ? $"{ExamPreparation}?taskId={taskId:D}" : ExamPreparation;
}
