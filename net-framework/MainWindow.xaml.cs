using System;
using System.Collections.Generic;
using System.Text;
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

namespace Raygun_WPF_Framework
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
    private RaygunClient _raygunClient;

    public MainWindow()
    {
        InitializeComponent();
        
        // Get the RaygunClient instance from App
        _raygunClient = ((App)Application.Current)._raygunClient;
    }

    private void ThrowExceptionButton_Click(object sender, RoutedEventArgs e)
    {
        // This will throw an unhandled exception that gets caught by the global handler
        throw new InvalidOperationException("TEST UNHANDLED EXCEPTION from .NET Framework version - Raygun WPF Demo!");
    }

    private void SendManualExceptionButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            // Simulate some operation that fails
            throw new ArgumentException("TEST MANUAL EXCEPTION from .NET Framework version - Raygun WPF Demo!");
        }
        catch (Exception ex)
        {
            // Send the exception manually to Raygun
            _raygunClient.SendInBackground(ex, new List<string> { "manual-test", "demo", "net-framework" }, 
                new Dictionary<string, object> 
                { 
                    { "TestData", "Manual exception test from .NET Framework" },
                    { "UserAction", "Clicked Manual Exception Button" },
                    { "Version", ".NET Framework 4.8" },
                    { "Framework", "Legacy .NET Framework" },
                    { "Timestamp", DateTime.Now.ToString() }
                });
                
            MessageBox.Show("Manual exception sent to Raygun!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
    }
}