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
        throw new InvalidOperationException("This is a test unhandled exception from Raygun WPF Demo!");
    }

    private void SendManualExceptionButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            // Simulate some operation that fails
            throw new ArgumentException("This is a test handled exception from Raygun WPF Demo!");
        }
        catch (Exception ex)
        {
            // Send the exception manually to Raygun
            _raygunClient.SendInBackground(ex, new List<string> { "manual-test", "demo" }, 
                new Dictionary<string, object> 
                { 
                    { "TestData", "Manual exception test" },
                    { "UserAction", "Clicked Manual Exception Button" },
                    { "Timestamp", DateTime.Now.ToString() }
                });
                
            MessageBox.Show("Manual exception sent to Raygun!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
    }
}