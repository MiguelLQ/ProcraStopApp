using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using AndroidX.Work;
using Java.Util.Concurrent;
using ProcraStop.Maui11.Navigation;
using ProcraStop.Maui11.Platforms.Android.Services;
using ProcraStop.Maui11.Platforms.Android.Workers;

namespace ProcraStop.Maui11;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    private Guid? _pendingTaskId;
    private Guid? _pendingAcademicHelpId;
    private int _navigationScheduled;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        CaptureNotificationIntent(Intent);
        AndroidReminderDiagnosticsService.EnsureChannels();
        _ = ReminderRuntime.GetRequired<AndroidTaskReminderService>().ReconcileAsync(false);

        var work = new PeriodicWorkRequest.Builder(
            Java.Lang.Class.FromType(typeof(ReminderReconciliationWorker)),
            12,
            TimeUnit.Hours).Build();
        WorkManager.GetInstance(this).EnqueueUniquePeriodicWork(
            ReminderReconciliationWorker.UniqueWorkName,
            ExistingPeriodicWorkPolicy.Keep,
            work);
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        if (intent is null) return;
        CaptureNotificationIntent(intent);
        TryOpenPendingTask();
    }

    protected override void OnPostResume()
    {
        base.OnPostResume();
        TryOpenPendingTask();
    }

    private void CaptureNotificationIntent(Intent? intent)
    {
        var data = intent?.Data;
        if (data?.Scheme == "procrastop" && data.Host == "task" &&
            Guid.TryParse(data.LastPathSegment, out var taskId))
            _pendingTaskId = taskId;
        else if (data?.Scheme == "procrastop" && data.Host == "academic-help" &&
                 Guid.TryParse(data.LastPathSegment, out var requestId))
            _pendingAcademicHelpId = requestId;
    }

    private void TryOpenPendingTask()
    {
        var taskId = _pendingTaskId;
        var helpId = _pendingAcademicHelpId;
        if ((taskId is null && helpId is null) || Interlocked.Exchange(ref _navigationScheduled, 1) != 0)
            return;

        Microsoft.Maui.ApplicationModel.MainThread.BeginInvokeOnMainThread(async () =>
        {
            try
            {
                if (Shell.Current is null) return;
                if (helpId.HasValue)
                {
                    if (await ShellNavigation.GoToAsync(Routes.OpenAcademicHelpDetail(helpId.Value)))
                        _pendingAcademicHelpId = null;
                }
                else if (taskId.HasValue && await ShellNavigation.GoToAsync(Routes.EditTaskEditor(taskId.Value)))
                    _pendingTaskId = null;
            }
            finally
            {
                Interlocked.Exchange(ref _navigationScheduled, 0);
            }
        });
    }
}
