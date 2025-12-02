using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using Mindscape.Raygun4Net;

namespace Raygun_WPF;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private RaygunClient _raygunClient;
    private RaygunRumService _rumService;
    private DateTime _pageLoadStart;
    private int _eventCounter = 0;

    public MainWindow()
    {
        _pageLoadStart = DateTime.UtcNow;
        InitializeComponent();
        
        // Get services from App
        var app = (App)Application.Current;
        _raygunClient = app._raygunClient;
        _rumService = app._rumService;
        
        // Subscribe to RUM service events for UI updates
        _rumService.EventLogged += OnRumEventLogged;
        _rumService.ApiStatusChanged += OnApiStatusChanged;
        _rumService.ApiEventLogged += OnApiEventLogged;
        
        // Track page load time
        Loaded += MainWindow_Loaded;
        
        // Start session info timer
        var timer = new System.Windows.Threading.DispatcherTimer();
        timer.Interval = TimeSpan.FromSeconds(1);
        timer.Tick += UpdateSessionInfo;
        timer.Start();
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        var loadTime = DateTime.UtcNow - _pageLoadStart;
        await _rumService.TrackPageViewAsync("MainWindow", loadTime);
        await _rumService.TrackCustomEventAsync("AppStarted", new Dictionary<string, object>
        {
            { "LoadTime", loadTime.TotalMilliseconds },
            { "WindowTitle", this.Title }
        });
        
        // Initialize session info
        UpdateSessionInfo(null, null);
    }
    
    private void UpdateSessionInfo(object? sender, EventArgs? e)
    {
        SessionIdText.Text = $"Session ID: {_rumService.SessionId[..8]}...";
        SessionDurationText.Text = $"Duration: {_rumService.SessionDuration.TotalSeconds:F0}s";
        EventCountText.Text = $"Events: {_rumService.EventCount}";
    }
    
    private void OnRumEventLogged(object? sender, RumEventArgs e)
    {
        _eventCounter++;
        var eventInfo = $"[{DateTime.Now:HH:mm:ss}] {e.Event.Type}: {e.Event.Name}";
        if (e.Event.Duration > 0)
            eventInfo += $" ({e.Event.Duration:F0}ms)";
        eventInfo += Environment.NewLine;
        
        Dispatcher.Invoke(() =>
        {
            RumEventsLog.Text += eventInfo;
            if (RumEventsLog.Text.Length > 2000)
            {
                var lines = RumEventsLog.Text.Split(Environment.NewLine);
                RumEventsLog.Text = string.Join(Environment.NewLine, lines.Skip(lines.Length / 2));
            }
        });
    }
    
    private void OnApiStatusChanged(object? sender, ApiStatusEventArgs e)
    {
        Dispatcher.Invoke(() =>
        {
            ApiStatusText.Text = $"API: {e.Message}";
            ApiStatusText.Foreground = e.Color switch
            {
                "Green" => new SolidColorBrush(Colors.Green),
                "Red" => new SolidColorBrush(Colors.Red),
                "Orange" => new SolidColorBrush(Colors.Orange),
                _ => new SolidColorBrush(Colors.Blue)
            };
        });
    }
    
    private void OnApiEventLogged(object? sender, ApiEventLogArgs e)
    {
        Dispatcher.Invoke(() =>
        {
            var eventInfo = $"[{DateTime.Now:HH:mm:ss}] {e.Message}{Environment.NewLine}";
            RumEventsLog.Text += eventInfo;
            
            // Keep log manageable
            if (RumEventsLog.Text.Length > 5000)
            {
                var lines = RumEventsLog.Text.Split(Environment.NewLine);
                RumEventsLog.Text = string.Join(Environment.NewLine, lines.Skip(lines.Length / 3));
            }
        });
    }

    private async void ThrowExceptionButton_Click(object sender, RoutedEventArgs e)
    {
        // Track user action before throwing exception
        await _rumService.TrackUserActionAsync("Button Click", "ThrowExceptionButton");
        
        // This will throw an unhandled exception that gets caught by the global handler
        throw new InvalidOperationException("TEST UNHANDLED EXCEPTION from .NET 10 version - Raygun WPF Demo!");
    }

    private async void SendManualExceptionButton_Click(object sender, RoutedEventArgs e)
    {
        // Track user action
        await _rumService.TrackUserActionAsync("Button Click", "SendManualExceptionButton");
        
        try
        {
            // Simulate some operation that fails
            throw new ArgumentException("TEST MANUAL EXCEPTION from .NET 10 version - Raygun WPF Demo!");
        }
        catch (Exception ex)
        {
            // Track the exception event in RUM
            await _rumService.TrackCustomEventAsync("Manual Exception", new Dictionary<string, object>
            {
                { "ExceptionType", ex.GetType().Name },
                { "ExceptionMessage", ex.Message },
                { "Source", "Manual Exception Button" }
            });
            
            // Send the exception manually to Raygun using modern async API
            await _raygunClient.SendAsync(ex, new List<string> { "manual-test", "demo", "net-10" }, 
                new Dictionary<string, object> 
                { 
                    { "TestData", "Manual exception test from .NET 10" },
                    { "UserAction", "Clicked Manual Exception Button" },
                    { "Version", ".NET 10" },
                    { "Framework", "Modern .NET Core" },
                    { "Timestamp", DateTime.Now.ToString() }
                });
                
            MessageBox.Show("Manual exception sent to Raygun!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    // RUM Testing Button Handlers
    private async void TrackPageViewButton_Click(object sender, RoutedEventArgs e)
    {
        await _rumService.TrackUserActionAsync("Button Click", "TrackPageViewButton");
        var random = new Random();
        var duration = TimeSpan.FromMilliseconds(random.Next(100, 2000));
        await _rumService.TrackPageViewAsync($"TestPage_{random.Next(1, 6)}", duration);
    }

    private async void TrackCustomEventButton_Click(object sender, RoutedEventArgs e)
    {
        await _rumService.TrackUserActionAsync("POST /api/button-click", "TrackCustomEventButton");
        var random = new Random();
        await _rumService.TrackCustomEventAsync("GET /api/user-interaction", new Dictionary<string, object>
        {
            { "InteractionType", "Button Click" },
            { "Timestamp", DateTime.Now },
            { "RandomValue", random.Next(1, 100) },
            { "UserAgent", "WPF Desktop App" }
        });
    }

    private async void TrackUserActionButton_Click(object sender, RoutedEventArgs e)
    {
        await _rumService.TrackUserActionAsync("POST /api/track-action", "TrackUserActionButton");
        var methods = new[] { "GET", "POST", "PUT", "DELETE" };
        var endpoints = new[] { "/api/users", "/api/data", "/api/settings", "/api/export", "/api/login" };
        var random = new Random();
        var method = methods[random.Next(methods.Length)];
        var endpoint = endpoints[random.Next(endpoints.Length)];
        await _rumService.TrackUserActionAsync($"{method} {endpoint}", "UserAction");
    }

    private async void SimulateWorkflowButton_Click(object sender, RoutedEventArgs e)
    {
        await _rumService.TrackUserActionAsync("Button Click", "SimulateWorkflowButton");
        
        // Simulate a user workflow with multiple steps
        await _rumService.TrackCustomEventAsync("Workflow Started", new Dictionary<string, object>
        {
            { "WorkflowType", "Demo Workflow" },
            { "StartTime", DateTime.Now }
        });

        await Task.Delay(500);
        await _rumService.TrackPageViewAsync("Step1_Login", TimeSpan.FromMilliseconds(300));
        
        await Task.Delay(500);
        await _rumService.TrackUserActionAsync("Form Submit", "LoginForm");
        
        await Task.Delay(500);
        await _rumService.TrackPageViewAsync("Step2_Dashboard", TimeSpan.FromMilliseconds(800));
        
        await Task.Delay(500);
        await _rumService.TrackUserActionAsync("Data Export", "ExportButton");
        
        await _rumService.TrackCustomEventAsync("Workflow Completed", new Dictionary<string, object>
        {
            { "WorkflowType", "Demo Workflow" },
            { "EndTime", DateTime.Now },
            { "Success", true }
        });

        MessageBox.Show("Workflow simulation completed! Check the RUM events log.", "Workflow Complete", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    // Copy Button Handlers
    private void CopySessionButton_Click(object sender, RoutedEventArgs e)
    {
        var sessionData = $"Session ID: {_rumService.SessionId}\n" +
                         $"Duration: {_rumService.SessionDuration.TotalSeconds:F0}s\n" +
                         $"Events: {_rumService.EventCount}\n" +
                         $"Platform: .NET 10 WPF\n" +
                         $"Started: {_rumService.SessionStart:yyyy-MM-dd HH:mm:ss} UTC";
        
        Clipboard.SetText(sessionData);
        MessageBox.Show("Session data copied to clipboard!", "Copied", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void CopyEventsButton_Click(object sender, RoutedEventArgs e)
    {
        var eventsData = RumEventsLog.Text;
        if (string.IsNullOrWhiteSpace(eventsData) || eventsData == "Events will appear here...")
        {
            eventsData = "No events logged yet.";
        }
        
        Clipboard.SetText(eventsData);
        MessageBox.Show("Events log copied to clipboard!", "Copied", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    // Segmentation Test Button Handlers
    private async void TestCustomerAButton_Click(object sender, RoutedEventArgs e)
    {
        // Set customer A context
        _raygunClient.UserInfo = new RaygunIdentifierMessage("customer_a_12345")
        {
            IsAnonymous = false,
            FullName = "Acme Corp Enterprise",
            Email = "admin@acmecorp.com",
            FirstName = "Enterprise Customer"
        };

        // Simulate an error with customer A context
        try
        {
            throw new InvalidOperationException("SEGMENTATION TEST: Customer A (Enterprise) - Feature access error");
        }
        catch (Exception ex)
        {
            await _raygunClient.SendAsync(ex, 
                new List<string> { "segmentation-test", "customer-a", "enterprise", "net-10" },
                new Dictionary<string, object>
                {
                    { "CustomerId", "customer_a_12345" },
                    { "CustomerName", "Acme Corp" },
                    { "CustomerTier", "Enterprise" },
                    { "SubscriptionPlan", "Premium" },
                    { "MonthlyRevenue", 15000 },
                    { "Region", "North America" },
                    { "TestType", "Customer Segmentation" },
                    { "Framework", ".NET 10" }
                });
        }

        MessageBox.Show("Customer A error sent with Enterprise segmentation!", "Segmentation Test", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private async void TestCustomerBButton_Click(object sender, RoutedEventArgs e)
    {
        // Set customer B context
        _raygunClient.UserInfo = new RaygunIdentifierMessage("customer_b_67890")
        {
            IsAnonymous = false,
            FullName = "StartupCo",
            Email = "founder@startupco.com",
            FirstName = "Startup Customer"
        };

        // Simulate an error with customer B context
        try
        {
            throw new ArgumentException("SEGMENTATION TEST: Customer B (Starter) - Rate limit exceeded");
        }
        catch (Exception ex)
        {
            await _raygunClient.SendAsync(ex,
                new List<string> { "segmentation-test", "customer-b", "starter", "net-10" },
                new Dictionary<string, object>
                {
                    { "CustomerId", "customer_b_67890" },
                    { "CustomerName", "StartupCo" },
                    { "CustomerTier", "Starter" },
                    { "SubscriptionPlan", "Basic" },
                    { "MonthlyRevenue", 99 },
                    { "Region", "Europe" },
                    { "TestType", "Customer Segmentation" },
                    { "Framework", ".NET 10" }
                });
        }

        MessageBox.Show("Customer B error sent with Starter segmentation!", "Segmentation Test", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private async void TestVersion1Button_Click(object sender, RoutedEventArgs e)
    {
        // Set version 1.0.0 context
        _raygunClient.ApplicationVersion = "1.0.0";

        try
        {
            throw new NotSupportedException("VERSION TEST: Feature not available in version 1.0.0");
        }
        catch (Exception ex)
        {
            await _raygunClient.SendAsync(ex,
                new List<string> { "version-test", "v1.0.0", "legacy-version", "net-10" },
                new Dictionary<string, object>
                {
                    { "AppVersion", "1.0.0" },
                    { "VersionType", "Legacy" },
                    { "ReleaseDate", "2024-01-15" },
                    { "SupportStatus", "LTS" },
                    { "FeatureSet", "Basic" },
                    { "TestType", "Version Segmentation" },
                    { "Framework", ".NET 10" }
                });
        }

        MessageBox.Show("Version 1.0.0 error sent with legacy version data!", "Version Test", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private async void TestVersion2Button_Click(object sender, RoutedEventArgs e)
    {
        // Set version 2.1.5 context
        _raygunClient.ApplicationVersion = "2.1.5";

        try
        {
            throw new FeatureNotImplementedException("VERSION TEST: Beta feature crash in version 2.1.5");
        }
        catch (Exception ex)
        {
            await _raygunClient.SendAsync(ex,
                new List<string> { "version-test", "v2.1.5", "current-version", "beta", "net-10" },
                new Dictionary<string, object>
                {
                    { "AppVersion", "2.1.5" },
                    { "VersionType", "Current" },
                    { "ReleaseDate", "2024-11-20" },
                    { "SupportStatus", "Active" },
                    { "FeatureSet", "Full + Beta" },
                    { "BetaFeatures", new[] { "AI Assistant", "Real-time Sync", "Advanced Analytics" } },
                    { "TestType", "Version Segmentation" },
                    { "Framework", ".NET 10" }
                });
        }

        MessageBox.Show("Version 2.1.5 error sent with current version data!", "Version Test", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}

// Custom exception for demo
public class FeatureNotImplementedException : Exception
{
    public FeatureNotImplementedException(string message) : base(message) { }
}