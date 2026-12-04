using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;
using Windows.ApplicationModel.Core;
using Windows.System;
using Windows.UI;
using Windows.UI.Composition;
using Windows.UI.Core;
using Windows.UI.ViewManagement;
using Windows.UI.WindowManagement;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace CharacterMap.Services;

public class FacadeLaunchArgs : ILaunchActivatedEventArgs
{
    public ActivationKind Kind => ActivationKind.Launch;

    public ApplicationExecutionState PreviousExecutionState => ApplicationExecutionState.Running;

    public SplashScreen SplashScreen => null;

    public string Arguments => string.Empty;

    public string TileId => string.Empty;
}

public interface IWindowContent
{
    void Cleanup();
}

public interface IViewInformation
{
    Task RunOnAsync(Action a);
    WeakReferenceMessenger Messenger { get; }
    bool HasThreadAccess { get; }
    Compositor Compositor { get; }
    UIElement Content { get; }
    CoreVirtualKeyStates GetKeyState(VirtualKey key);
    CoreCursor PointerCursor { get; set; }
    Rect Bounds { get; }
}


public class UWPWindowInformation : IViewInformation
{
    private UWPWindowInformation(CoreApplicationView coreView, ApplicationView view, Window window)
    {
        CoreView = coreView;
        View = view;
        Window = window;
        Manager = ViewLifetimeManager.CreateForCurrentView();
    }

    public static UWPWindowInformation CreateForCurrentView()
    {
        var info = new UWPWindowInformation(
            CoreApplication.GetCurrentView(),
            ApplicationView.GetForCurrentView(),
            Window.Current);

        info.CoreView.CoreWindow.CustomProperties["Info"] = info;
        return info;
    }

    public CoreApplicationView CoreView { get; }

    public ApplicationView View { get; }
    public Window Window { get; }
    public ViewLifetimeManager Manager { get; }

    public UIElement Content => Window.Content;
    public Compositor Compositor => Window.Current.Compositor;

    public Task RunOnAsync(Action a) => CoreView.DispatcherQueue.EnqueueAsync(a);
    public CoreVirtualKeyStates GetKeyState(VirtualKey key) => CoreView.CoreWindow.GetKeyState(key);
    public WeakReferenceMessenger Messenger => field ??= CoreView.CoreWindow.GetMessenger();
    public bool HasThreadAccess => CoreView.DispatcherQueue.HasThreadAccess;

    public CoreCursor PointerCursor
    {
        get => CoreView.CoreWindow.PointerCursor;
        set => CoreView.CoreWindow.PointerCursor = value;
    }
    public Rect Bounds => CoreView.CoreWindow.Bounds;
}

public static class ViewService
{
#if DEBUG
    /// <summary>
    /// The current View
    /// </summary>
    public static IViewInformation Current => DesignMode.DesignModeEnabled ? null : Ioc.Default.ViewService().CurrentView;
#else
    public static IViewInformation Current => Ioc.Default.ViewService().CurrentView;
#endif


    public static IViewService Service => Ioc.Default.ViewService();
}

public interface IViewService
{
    /// <summary>
    /// Create and show a new window
    /// </summary>
    /// <param name="a"></param>
    /// <param name="mainView"></param>
    /// <returns></returns>
    Task<IViewInformation> CreateViewAsync(Func<FrameworkElement> a, bool mainView);
    
    /// <summary>
    /// Attempt to bring an existing window to the forefront
    /// </summary>
    /// <param name="iinfo"></param>
    /// <param name="main"></param>
    /// <returns></returns>
    Task TrySwitchToViewAsync(IViewInformation iinfo, bool main);

    /// <summary>
    /// Reopen the primary CharacterMap window view
    /// </summary>
    /// <returns></returns>
    Task ReactivateMainAsync();

    //Task RunOnViewsAsync(Action<UIElement> a);

    IViewInformation MainView { get; }

    Task TryShowAsync(IViewInformation info);

    void CloseCurrentView();

    IViewInformation CurrentView { get; }

    Dictionary<int, IViewInformation> ChildViews { get; }
}

public static class ViewServiceExtensions
{
    extension (IViewInformation view)
    {
        public void Enqueue(Action a)
        {
            view.Content.Enqueue(a);
        }
    }

    extension (CoreWindow window)
    {
        public IViewInformation GetViewInformation()
        {
            return (IViewInformation)window.CustomProperties["Info"];
        }

        public WeakReferenceMessenger GetMessenger()
        {
            if ((window.CustomProperties.TryGetValue("__Messenger", out object value) && value is WeakReferenceMessenger messenger) is false)
            {
                messenger = new WeakReferenceMessenger();
                window.CustomProperties["__Messenger"] = messenger;
            }

            return messenger;
        }
    }

    extension(IViewService service)
    {
        public Task ActivateMainWindowAsync()
        {
            return service.MainView.RunOnAsync(async () =>
            {
                await App.Current.ActivationService.ActivateAsync(new FacadeLaunchArgs());
            });
        }

        public Task RunOnViewsAsync(Action<UIElement> a)
        {
            List<Task> t = new();

            if (service.MainView is IViewInformation wi)
                t.Add(wi.RunOnAsync(() => a(wi.Content)));

            List<Task> tasks = new();
            foreach (var info in service.ChildViews.ToList())
            {
                try
                {
                    tasks.Add(info.Value.RunOnAsync(() => a(info.Value.Content)));
                }
                catch (Exception ex)
                {
                    Utils.AppendDiagnostics("WindowService RunOnViewsAsync", ex);
                    service.ChildViews.Remove(info.Key);
                }
            }

            t.AddRange(tasks);
            return Task.WhenAll(t);
        }
    }
}

public class UWPWindowService : IViewService
{
    /*
     * Our multi-window logic is based upon that of the Windows Photo app.
     * 
     * 1 - The first view to open, whether it is the main window or a secondary
     *     window claims the MainView.
     * 2 - If the next new view is a secondary window, it opens it's own view.
     * 3 - If the next new view is the *main* window, it replaces the view originally 
     *     created in step 1. That original view is now killed off.
     */

    public IViewInformation MainView { get; private set; }

    public Dictionary<int, IViewInformation> ChildViews => _childWindows;

    private readonly object _childWindowsLock = new();

    private Dictionary<int, IViewInformation> _childWindows { get; } = [];

    public bool HasWindows
    {
        get
        {
            lock (_childWindowsLock)
                return MainView != null || _childWindows.Count > 0;
        }
    }

    public void AddChildWindow(UWPWindowInformation information)
    {
        if (!information.CoreView.IsMain)
        {
            lock (_childWindowsLock)
                _childWindows[information.View.Id] = information;
        }
    }

    private List<UWPWindowInformation> GetChildWindowsSnapshot()
    {
        lock (_childWindowsLock)
            return _childWindows.Values.OfType<UWPWindowInformation>().ToList();
    }

    public async Task<IViewInformation> CreateViewAsync(Func<FrameworkElement> a, bool mainView)
    {
        CoreApplicationView callerView = null;
        try
        {
            callerView = CoreApplication.GetCurrentView();
        }
        catch
        {
            // Called from a non-view thread
        }

        UWPWindowInformation info = null;
        CoreApplicationView view = null;
        if (mainView)
        {
            view = CoreApplication.MainView;
            view.CoreWindow.SizeChanged -= Current_SizeChanged;
            view.CoreWindow.SizeChanged += Current_SizeChanged;
        }
        else
        {
            void ResolveView()
            {
                if (CoreApplication.MainView.DispatcherQueue.HasThreadAccess &&
                    CoreApplication.MainView.Properties.ContainsKey(nameof(MainView)))
                    view = CoreApplication.CreateNewView();
                else
                    view = CoreApplication.MainView;
            }

            if (CoreApplication.MainView.DispatcherQueue.HasThreadAccess)
                ResolveView();
            else
                await CoreApplication.MainView.DispatcherQueue.EnqueueAsync(ResolveView);

            if (view == null)
                return null;
        }

        FrameworkElement Create()
        {
            info = UWPWindowInformation.CreateForCurrentView();
            DispatcherQueueExtensions.RegisterCurrentThread(info.CoreView);
            FrameworkElement content = a();

            if (!mainView)
                info.View.SetDesiredBoundsMode(ApplicationViewBoundsMode.UseVisible);

            if (view != CoreApplication.MainView)
            {
                info.Manager.StartViewInUse();
                info.Manager.Released += Manager_Released;
                AddChildWindow(info);
            }
            else
            {
                view.Properties[nameof(MainView)] = info;

                if (mainView)
                    MainView = info;
            }

            AppSettings settings = ResourceHelper.AppSettings;
            settings.UpdateTransparency(settings.IsTransparencyEnabled);
            return content;
        }

        async Task DoCreateAsync()
        {
            Window.Current.Content = Create();
            Window.Current.Activate();

            if (Window.Current.Content is FrameworkElement f)
                f.RequestedTheme = ResourceHelper.GetEffectiveTheme();

            await TrySwitchToViewAsync(info, mainView, callerView);
        }

        if (view.DispatcherQueue.HasThreadAccess)
            await DoCreateAsync();
        else
            await view.DispatcherQueue.EnqueueAsync(DoCreateAsync, CoreDispatcherPriority.High);

        return info;
    }

    public async Task ReactivateMainAsync()
    {
        if (!CoreApplication.MainView.DispatcherQueue.HasThreadAccess)
        {
            // Awaiter here is screwed without a *PROPER* dispatcher awaiter
            await CoreApplication.MainView.DispatcherQueue.EnqueueAsync(
                () => ReactivateMainAsync());

            await Task.Delay(250);
            return;
        }
        var info = ((UWPWindowInformation)MainView);
        await ApplicationViewSwitcher.TryShowAsStandaloneAsync(info.View.Id);
        await Task.Delay(100);
        await ApplicationViewSwitcher.TryShowAsStandaloneAsync(info.View.Id);
        await Task.Delay(100);

        info.CoreView.CoreWindow.Activate();
        info.CoreView.CoreWindow.SizeChanged -= Current_SizeChanged;
        info.CoreView.CoreWindow.SizeChanged += Current_SizeChanged;
    }

    public Task TrySwitchToViewAsync(IViewInformation iinfo, bool main)
        => TrySwitchToViewAsync(iinfo, main, null);

    private async Task TrySwitchToViewAsync(IViewInformation iinfo, bool main, CoreApplicationView preferredHostView)
    {
        UWPWindowInformation info = (UWPWindowInformation)iinfo;

        if (main && !CoreApplication.MainView.DispatcherQueue.HasThreadAccess)
        {
            // Awaiter here is screwed without a *PROPER* dispatcher awaiter
            await CoreApplication.MainView.DispatcherQueue.EnqueueAsync(
                () => TrySwitchToViewAsync(info, main, preferredHostView));

            return;
        }

        if (main && CoreApplication.MainView.CoreWindow.Visible)
        {
            await ApplicationViewSwitcher.SwitchAsync(
                info.View.Id,
                ((UWPWindowInformation)CoreApplication.MainView.Properties[nameof(MainView)]).View.Id,
                ApplicationViewSwitchingOptions.ConsolidateViews).AsTask();

            return;
        }

        if (iinfo == MainView)
            await this.ActivateMainWindowAsync();

        async Task<bool> TryShowOnViewAsync(CoreApplicationView candidate, bool requireVisible)
        {
            if (candidate == null)
                return false;

            bool shown = false;

            async Task ShowCoreAsync()
            {
                if (requireVisible && candidate.CoreWindow is not { Visible: true })
                    return;

                shown = await ApplicationViewSwitcher.TryShowAsStandaloneAsync(info.View.Id, ViewSizePreference.Default);
            }

            try
            {
                if (candidate.DispatcherQueue.HasThreadAccess)
                    await ShowCoreAsync();
                else
                    await candidate.DispatcherQueue.EnqueueAsync(ShowCoreAsync);
            }
            catch (Exception ex)
            {
                Utils.AppendDiagnostics("WindowService TryShowOnViewAsync", ex);
            }

            return shown;
        }

        // Build ordered list of host candidates, preferring the active caller view, then MainView, then live child views.
        List<CoreApplicationView> candidates = [];
        void AddCandidate(CoreApplicationView v)
        {
            if (v != null && v != info.CoreView && !candidates.Contains(v))
                candidates.Add(v);
        }

        AddCandidate(preferredHostView);
        AddCandidate(CoreApplication.MainView);
        foreach (UWPWindowInformation child in GetChildWindowsSnapshot())
            AddCandidate(child.CoreView);

        // Pass 1: prefer a currently visible host view (required by ApplicationViewSwitcher when other windows are open).
        foreach (CoreApplicationView candidate in candidates)
        {
            if (await TryShowOnViewAsync(candidate, requireVisible: true))
                return;
        }

        // Pass 2: fallback when no existing view is visible (e.g. cold file activation).
        if (await TryShowOnViewAsync(CoreApplication.MainView, requireVisible: false))
            return;

        if (await TryShowOnViewAsync(info.CoreView, requireVisible: false))
            return;

        // Avoid leaving an invisible orphaned view in CoreApplication.Views.
        if (info.CoreView != CoreApplication.MainView)
            info.Manager.StopViewInUse();
    }

    public async Task TryShowAsync(IViewInformation info)
    {
        UWPWindowInformation window = ((UWPWindowInformation)info);
        _ = ApplicationViewSwitcher.TryShowAsStandaloneAsync(window.View.Id);
        window.CoreView.CoreWindow.Activate();
    }


    public void CloseCurrentView()
    {
        var view = CoreApplication.GetCurrentView();

        CoreApplication.MainView.DispatcherQueue.Enqueue(() =>
        {
            if (CoreApplication.Views.Count == 1)
                Application.Current.Exit();
            else if (CoreApplication.Views.Count == 2 && !CoreApplication.MainView.CoreWindow.Visible)
                Application.Current.Exit();
            else
            {
                view.DispatcherQueue.Enqueue(Window.Current.Close, CoreDispatcherPriority.High);
            }
        }, CoreDispatcherPriority.High);
    }

    public IViewInformation CurrentView => Window.Current.CoreWindow.GetViewInformation();






    private static void CoreView_Activated(CoreApplicationView sender, IActivatedEventArgs args)
    {
        sender.Activated -= CoreView_Activated;
        sender.CoreWindow.DispatcherQueue.EnqueueAsync(async () =>
        {
            sender.CoreWindow.SizeChanged -= Current_SizeChanged;
            sender.CoreWindow.SizeChanged += Current_SizeChanged;
            await ApplicationViewSwitcher.SwitchAsync(ApplicationView.GetForCurrentView().Id);
        });
    }

    private static void Current_SizeChanged(object sender, WindowSizeChangedEventArgs e)
    {
        if (sender is CoreWindow window)
            window.GetMessenger().Send(new WindowResizingMessage(window.DispatcherQueue));
    }

    private void Manager_Released(object sender, EventArgs e)
    {
        ViewLifetimeManager manager = (ViewLifetimeManager)sender;
        manager.Released -= Manager_Released;

        UWPWindowInformation info = null;
        lock (_childWindowsLock)
        {
            if (_childWindows.TryGetValue(manager.Id, out IViewInformation value))
            {
                info = (UWPWindowInformation)value;
                _childWindows.Remove(manager.Id);
            }
        }

        if (info == null)
            return;

        info.CoreView.Activated -= CoreView_Activated;

        info.CoreView.DispatcherQueue.ShutdownStarting += (s, args) =>
        {
            var deferral = args.GetDeferral();
            var finalizer = new Thread(() =>
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                deferral.Complete();
            });
            finalizer.Start();
        };

        info.CoreView.DispatcherQueue.EnqueueAsync(async () =>
        {
            info.Messenger.Reset();

            if (Window.Current.Content is IWindowContent c)
                c.Cleanup();

            if (Window.Current.Content is UserControl page)
                page.Content = null;

            Window.Current.Content = null;

            // Await GC on background thread while UI thread message loop is alive & pumping
            await Task.Run(() =>
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
            });

            Composition.ReleaseCache(Window.Current.Compositor);
            CompositionDeviceManager.ReleaseGraphicsDevice(Window.Current.Compositor);

            // Allow dispatcher to process all marshaled COM releases
            await Task.Delay(250);

            GC.Collect();

            info.CoreView.CoreWindow.CustomProperties.Clear();
            NativeInterop.PrepareCoreWindowForClose(Window.Current.CoreWindow);
            Window.Current.Close();
        });
    }
}

