using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Net;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using Mindscape.Raygun4Net;
using Mindscape.Raygun4Net.NetCore;
using DotNetEnv;

namespace Raygun_WPF;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    public RaygunClient _raygunClient;
    public RaygunRumService _rumService;

    public App()
    {
        // Load environment variables from .env file
        Env.Load();
        
        // Initialize Raygun with modern API
        string apiKey = Environment.GetEnvironmentVariable("RAYGUN_API_KEY") ?? "paste_your_api_key_here";
        var settings = new RaygunSettings 
        { 
            ApiKey = apiKey 
        };
        _raygunClient = new RaygunClient(settings);
        
        // Initialize RUM service
        _rumService = new RaygunRumService();
        
        // Send session start event
        _ = Task.Run(async () => await _rumService.SendSessionStartAsync());
        
        // Hook up to unhandled exception events
        DispatcherUnhandledException += OnDispatcherUnhandledException;
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        try
        {
            // For unhandled exceptions, we need to send synchronously 
            // because the app will terminate before async operations complete
            var task = _raygunClient.SendAsync(e.Exception, new List<string> { "unhandled", "net-10" }, 
                new Dictionary<string, object> 
                { 
                    { "Version", ".NET 10" },
                    { "Framework", "Modern .NET Core" },
                    { "ExceptionType", "Unhandled" },
                    { "Timestamp", DateTime.Now.ToString() }
                });
            
            // Wait for the async operation to complete before allowing app to terminate
            task.Wait(TimeSpan.FromSeconds(5)); // Give it 5 seconds to send
        }
        catch
        {
            // If sending to Raygun fails, don't prevent the original exception from propagating
        }
    }
}

