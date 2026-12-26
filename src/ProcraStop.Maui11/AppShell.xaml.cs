using ProcraStop.Maui11.Navigation;

namespace ProcraStop.Maui11;

public partial class AppShell : Shell
{
    private static bool _routesRegistered;

    public AppShell()
    {
        InitializeComponent();
        RegisterRoutes();
    }

    /// <summary>
    /// Registra las rutas globales (páginas apilables que NO viven en la
    /// jerarquía del Shell). El registro es idempotente y jamás duplica rutas
    /// de ShellContent — ver skill procra-uiux → shell-navigation.md §2.
    /// </summary>
    private static void RegisterRoutes()
    {
        if (_routesRegistered)
            return;

        // El Bottom Sheet solo selecciona el tipo. El editor es una ruta
        // global única para creación rápida, opciones avanzadas y edición.
        Routing.RegisterRoute(Routes.TaskEditor, typeof(Views.Tasks.TaskEditorPage));
        Routing.RegisterRoute(Routes.CreateHabit, typeof(Views.Habits.CreateHabitPage));
        Routing.RegisterRoute(Routes.HabitDetail, typeof(Views.Habits.HabitDetailPage));
        Routing.RegisterRoute(Routes.NotificationCenter, typeof(Views.Notifications.NotificationCenterPage));
        Routing.RegisterRoute(Routes.Academic, typeof(Views.Academic.AcademicPage));
        Routing.RegisterRoute(Routes.AcademicHelp, typeof(Views.StudyTechniques.AcademicHelpPage));
        Routing.RegisterRoute(Routes.AcademicHelpDetail, typeof(Views.StudyTechniques.AcademicHelpDetailPage));
        Routing.RegisterRoute(Routes.StudyTools, typeof(Views.StudyTechniques.StudyToolsPage));
        Routing.RegisterRoute(Routes.Pomodoro, typeof(Views.StudyTechniques.PomodoroPage));
        Routing.RegisterRoute(Routes.TechniqueLibrary, typeof(Views.StudyTechniques.TechniqueLibraryPage));
        Routing.RegisterRoute(Routes.StudyHistory, typeof(Views.StudyTechniques.StudyHistoryPage));
        Routing.RegisterRoute(Routes.ExamPreparation, typeof(Views.StudyTechniques.ExamPreparationPage));
        Routing.RegisterRoute(Routes.Motivation, typeof(Views.Motivation.MotivationPage));
        Routing.RegisterRoute(Routes.DesignSystem, typeof(Views.DesignSystem.DesignSystemPage));
        _routesRegistered = true;
    }

    // Blindaje de eventos del pipeline de Shell: una excepción dentro de
    // estos handlers rompe la navegación (patrón de seguridad del proyecto).
    // Se añaden cuando se suscriban.
}
