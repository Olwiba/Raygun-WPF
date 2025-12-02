using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Net;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using Mindscape.Raygun4Net;
using DotNetEnv;

namespace Raygun_WPF_Framework
{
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
            
            // Initialize Raygun with API key from environment
            string apiKey = Environment.GetEnvironmentVariable("RAYGUN_API_KEY") ?? "paste_your_api_key_here";
            _raygunClient = new RaygunClient(apiKey);
            
            // Initialize RUM service
            _rumService = new RaygunRumService();
            
            // Send session start event
            Task.Run(async () => await _rumService.SendSessionStartAsync());
            
            // Enable TLS 1.2 
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            
            // Hook up to unhandled exception events
            DispatcherUnhandledException += OnDispatcherUnhandledException;
        }

        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            _raygunClient.SendInBackground(e.Exception, new List<string> { "unhandled", "net-framework" }, 
                new Dictionary<string, object> 
                { 
                    { "Version", ".NET Framework 4.8" },
                    { "Framework", "Legacy .NET Framework" },
                    { "ExceptionType", "Unhandled" },
                    { "Timestamp", DateTime.Now.ToString() }
                });
        }
    }
}

