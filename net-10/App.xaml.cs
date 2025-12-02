using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Net;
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
        
        // Hook up to unhandled exception events
        DispatcherUnhandledException += OnDispatcherUnhandledException;
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        _ = _raygunClient.SendAsync(e.Exception, new List<string> { "unhandled", "net-10" }, 
            new Dictionary<string, object> 
            { 
                { "Version", ".NET 10" },
                { "Framework", "Modern .NET Core" },
                { "ExceptionType", "Unhandled" },
                { "Timestamp", DateTime.Now.ToString() }
            });
    }
}

