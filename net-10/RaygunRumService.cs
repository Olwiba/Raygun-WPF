using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using DotNetEnv;

namespace Raygun_WPF;

public class RaygunRumService
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private readonly string _sessionId;
    private readonly DateTime _sessionStart;
    private readonly List<RumEvent> _events;
    
    public event EventHandler<RumEventArgs>? EventLogged;
    public event EventHandler<ApiStatusEventArgs>? ApiStatusChanged;
    public event EventHandler<ApiEventLogArgs>? ApiEventLogged;

    public RaygunRumService()
    {
        _httpClient = new HttpClient();
        _apiKey = Environment.GetEnvironmentVariable("RAYGUN_API_KEY") ?? "paste_your_api_key_here";
        _sessionId = Guid.NewGuid().ToString();
        _sessionStart = DateTime.UtcNow;
        _events = new List<RumEvent>();
        
        // Set up HTTP client headers (but X-ApiKey goes on content, not client)
        _httpClient.DefaultRequestHeaders.Add("User-Agent", "Raygun-WPF-RUM-NET10/1.0");
    }

    public async Task TrackPageViewAsync(string pageName, TimeSpan duration)
    {
        var rumEvent = new RumEvent
        {
            Type = "pageView",
            Name = pageName,
            Duration = duration.TotalMilliseconds,
            Timestamp = DateTime.UtcNow,
            SessionId = _sessionId,
            Platform = ".NET 10 WPF",
            CustomData = new Dictionary<string, object>
            {
                { "Framework", ".NET 10" },
                { "Platform", "WPF" },
                { "Version", "Modern .NET Core" }
            }
        };

        _events.Add(rumEvent);
        await SendEventAsync(rumEvent);
        OnEventLogged(rumEvent);
    }

    public async Task TrackCustomEventAsync(string eventName, Dictionary<string, object>? customData = null)
    {
        var rumEvent = new RumEvent
        {
            Type = "customEvent",
            Name = eventName,
            Duration = 50, // Use realistic duration for custom events
            Timestamp = DateTime.UtcNow,
            SessionId = _sessionId,
            Platform = ".NET 10 WPF",
            CustomData = customData ?? new Dictionary<string, object>()
        };

        rumEvent.CustomData.Add("Framework", ".NET 10");
        rumEvent.CustomData.Add("Platform", "WPF");
        
        _events.Add(rumEvent);
        await SendEventAsync(rumEvent);
        OnEventLogged(rumEvent);
    }

    public async Task TrackUserActionAsync(string action, string? element = null)
    {
        var rumEvent = new RumEvent
        {
            Type = "userAction",
            Name = action,
            Duration = 25, // Use realistic duration for user actions
            Timestamp = DateTime.UtcNow,
            SessionId = _sessionId,
            Platform = ".NET 10 WPF",
            CustomData = new Dictionary<string, object>
            {
                { "Framework", ".NET 10" },
                { "Platform", "WPF" },
                { "Element", element ?? "Unknown" },
                { "Action", action }
            }
        };

        _events.Add(rumEvent);
        await SendEventAsync(rumEvent);
        OnEventLogged(rumEvent);
    }

    public async Task SendSessionStartAsync()
    {
        var rumMessage = new
        {
            eventData = new[]
            {
                new
                {
                    sessionId = _sessionId,
                    timestamp = _sessionStart,
                    type = "session_start",
                    user = new
                    {
                        identifier = "wpf-demo-user",
                        isAnonymous = true
                    },
                    version = "1.0.0",
                    os = "Windows",
                    osVersion = Environment.OSVersion.ToString(),
                    platform = Environment.MachineName
                }
            }
        };

        var json = JsonSerializer.Serialize(rumMessage);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        content.Headers.Add("X-ApiKey", _apiKey);

        OnApiEventLogged($"[SESSION] Starting new session: {_sessionId[..8]}...");
        OnApiEventLogged($"[SESSION] Payload: {json}");

        try
        {
            var response = await _httpClient.PostAsync("https://api.raygun.com/events", content);
            var responseBody = await response.Content.ReadAsStringAsync();
            
            OnApiEventLogged($"[SESSION] Response: HTTP {(int)response.StatusCode} {response.StatusCode}");
            OnApiEventLogged($"[SESSION] Body: {responseBody}");
            
            if (response.IsSuccessStatusCode)
            {
                OnApiEventLogged($"[SESSION] ✓ Session started successfully");
            }
            else
            {
                OnApiEventLogged($"[SESSION] ✗ Session start failed");
            }
        }
        catch (Exception ex)
        {
            OnApiEventLogged($"[SESSION] ERROR: {ex.Message}");
        }
    }

    private async Task SendEventAsync(RumEvent rumEvent)
    {
        try
        {
            // Build RUM message using the actual Raygun RUM API format (from MAUI source)
            var rumMessage = new
            {
                eventData = new[]
                {
                    new
                    {
                        sessionId = _sessionId,
                        timestamp = rumEvent.Timestamp,
                        type = ConvertEventTypeToRaygun(rumEvent.Type),
                        user = new
                        {
                            identifier = "wpf-demo-user",
                            isAnonymous = true
                        },
                        version = "1.0.0",
                        os = "Windows",
                        osVersion = Environment.OSVersion.ToString(),
                        platform = Environment.MachineName,
                        data = JsonSerializer.Serialize(new[]
                        {
                            new
                            {
                                Name = rumEvent.Name,
                                Timing = new
                                {
                                    Type = ConvertTimingType(rumEvent.Type),
                                    Duration = (long)rumEvent.Duration
                                }
                            }
                        })
                    }
                }
            };

            var json = JsonSerializer.Serialize(rumMessage);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            
            // Add API key to content headers (as MAUI does)
            content.Headers.Add("X-ApiKey", _apiKey);
            
            // DEBUG: Log the payload being sent
            OnApiEventLogged($"[DEBUG] PAYLOAD: {json}");
            OnApiEventLogged($"[DEBUG] Endpoint: https://api.raygun.com/events");
            OnApiEventLogged($"[DEBUG] API Key: {_apiKey[..8]}...");
            
            // Send to the correct Raygun RUM API endpoint
            OnApiStatusChanged("Sending to Raygun RUM API...", "Orange");
            OnApiEventLogged($"[API] Sending {rumEvent.Type}: {rumEvent.Name}...");
            
            var response = await _httpClient.PostAsync("https://api.raygun.com/events", content);
            
            // DEBUG: Log detailed response info
            var responseBody = await response.Content.ReadAsStringAsync();
            OnApiEventLogged($"[API] Response: HTTP {(int)response.StatusCode} {response.StatusCode}");
            OnApiEventLogged($"[API] Response Body: {responseBody}");
            OnApiEventLogged($"[API] Response Headers: {string.Join(", ", response.Headers.Select(h => $"{h.Key}={string.Join(",", h.Value)}"))}");
            
            if (response.IsSuccessStatusCode)
            {
                var message = $"✓ SENT TO RUM: {rumEvent.Type}: {rumEvent.Name} ({rumEvent.Duration}ms)";
                Console.WriteLine($"[RUM] {message}");
                OnApiStatusChanged(message, "Green");
                OnApiEventLogged($"[SUCCESS] {message}");
            }
            else
            {
                var message = $"✗ RUM FAILED: {rumEvent.Type}: {rumEvent.Name} - HTTP {response.StatusCode}";
                Console.WriteLine($"[RUM] {message}");
                OnApiStatusChanged(message, "Red");
                OnApiEventLogged($"[FAILED] {message}");
                OnApiEventLogged($"[FAILED] Response: {responseBody}");
            }
        }
        catch (Exception ex)
        {
            var message = $"ERROR: {ex.Message}";
            Console.WriteLine($"[RUM Error] {message}");
            OnApiStatusChanged(message, "Red");
        }
    }

    public string SessionId => _sessionId;
    public DateTime SessionStart => _sessionStart;
    public TimeSpan SessionDuration => DateTime.UtcNow - _sessionStart;
    public int EventCount => _events.Count;
    
    private void OnEventLogged(RumEvent rumEvent)
    {
        EventLogged?.Invoke(this, new RumEventArgs { Event = rumEvent });
    }
    
    private void OnApiStatusChanged(string message, string color)
    {
        ApiStatusChanged?.Invoke(this, new ApiStatusEventArgs { Message = message, Color = color });
    }
    
    private void OnApiEventLogged(string message)
    {
        ApiEventLogged?.Invoke(this, new ApiEventLogArgs { Message = message });
    }
    
    private string ConvertEventTypeToRaygun(string type)
    {
        return type switch
        {
            "pageView" => "mobile_event_timing",
            "customEvent" => "mobile_event_timing", 
            "userAction" => "mobile_event_timing",
            _ => "mobile_event_timing"
        };
    }
    
    private string ConvertTimingType(string type)
    {
        return type switch
        {
            "pageView" => "p",    // page timing - WORKS
            "customEvent" => "n", // try as network timing
            "userAction" => "n",  // try as network timing  
            _ => "p"
        };
    }

    public void Dispose()
    {
        _httpClient?.Dispose();
    }
}

public class RumEvent
{
    public string Type { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public double Duration { get; set; }
    public DateTime Timestamp { get; set; }
    public string SessionId { get; set; } = string.Empty;
    public string Platform { get; set; } = string.Empty;
    public Dictionary<string, object> CustomData { get; set; } = new();
}

public class RumEventArgs : EventArgs
{
    public RumEvent Event { get; set; } = new();
}

public class ApiStatusEventArgs : EventArgs
{
    public string Message { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
}

public class ApiEventLogArgs : EventArgs
{
    public string Message { get; set; } = string.Empty;
}
