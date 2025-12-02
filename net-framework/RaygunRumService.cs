using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace Raygun_WPF_Framework
{
    public class RaygunRumService
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiKey;
        private readonly string _sessionId;
        private readonly DateTime _sessionStart;
        private readonly List<RumEvent> _events;
        
        public event EventHandler<RumEventArgs> EventLogged;
        public event EventHandler<ApiStatusEventArgs> ApiStatusChanged;
        public event EventHandler<ApiEventLogArgs> ApiEventLogged;

        public RaygunRumService()
        {
            _httpClient = new HttpClient();
            _apiKey = Environment.GetEnvironmentVariable("RAYGUN_API_KEY") ?? "paste_your_api_key_here";
            _sessionId = Guid.NewGuid().ToString();
            _sessionStart = DateTime.UtcNow;
            _events = new List<RumEvent>();

            // Set up HTTP client headers (but X-ApiKey goes on content, not client)
            _httpClient.DefaultRequestHeaders.Add("User-Agent", "Raygun-WPF-RUM-Framework/1.0");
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
                Platform = ".NET Framework WPF",
                CustomData = new Dictionary<string, object>
                {
                    { "Framework", ".NET Framework 4.8" },
                    { "Platform", "WPF" },
                    { "Version", "Legacy .NET Framework" }
                }
            };

            _events.Add(rumEvent);
            await SendEventAsync(rumEvent);
            OnEventLogged(rumEvent);
        }

        public async Task TrackCustomEventAsync(string eventName, Dictionary<string, object> customData = null)
        {
            var rumEvent = new RumEvent
            {
                Type = "customEvent",
                Name = eventName,
                Duration = 50, // Use realistic duration for custom events
                Timestamp = DateTime.UtcNow,
                SessionId = _sessionId,
                Platform = ".NET Framework WPF",
                CustomData = customData ?? new Dictionary<string, object>()
            };

            rumEvent.CustomData.Add("Framework", ".NET Framework 4.8");
            rumEvent.CustomData.Add("Platform", "WPF");

            _events.Add(rumEvent);
            await SendEventAsync(rumEvent);
            OnEventLogged(rumEvent);
        }

        public async Task TrackUserActionAsync(string action, string element = null)
        {
            var rumEvent = new RumEvent
            {
                Type = "userAction",
                Name = action,
                Duration = 25, // Use realistic duration for user actions
                Timestamp = DateTime.UtcNow,
                SessionId = _sessionId,
                Platform = ".NET Framework WPF",
                CustomData = new Dictionary<string, object>
                {
                    { "Framework", ".NET Framework 4.8" },
                    { "Platform", "WPF" },
                    { "Element", element ?? "Unknown" },
                    { "Action", action }
                }
            };

            _events.Add(rumEvent);
            await SendEventAsync(rumEvent);
            OnEventLogged(rumEvent);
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
                            data = JsonConvert.SerializeObject(new[]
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

                var json = JsonConvert.SerializeObject(rumMessage);
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                
                // Add API key to content headers (as MAUI does)
                content.Headers.Add("X-ApiKey", _apiKey);
                
                // DEBUG: Log the payload being sent
                OnApiEventLogged(string.Format("[DEBUG] PAYLOAD: {0}", json));
                OnApiEventLogged("[DEBUG] Endpoint: https://api.raygun.com/events");
                OnApiEventLogged(string.Format("[DEBUG] API Key: {0}...", _apiKey.Substring(0, 8)));
                
                // Send to the correct Raygun RUM API endpoint
                OnApiStatusChanged("Sending to Raygun RUM API...", "Orange");
                OnApiEventLogged(string.Format("[API] Sending {0}: {1}...", rumEvent.Type, rumEvent.Name));
                
                var response = await _httpClient.PostAsync("https://api.raygun.com/events", content);
                
                // DEBUG: Log detailed response info
                var responseBody = await response.Content.ReadAsStringAsync();
                OnApiEventLogged(string.Format("[API] Response: HTTP {0} {1}", (int)response.StatusCode, response.StatusCode));
                OnApiEventLogged(string.Format("[API] Response Body: {0}", responseBody));
                OnApiEventLogged(string.Format("[API] Response Headers: {0}", string.Join(", ", response.Headers.Select(h => string.Format("{0}={1}", h.Key, string.Join(",", h.Value))))));
                
                if (response.IsSuccessStatusCode)
                {
                    var message = string.Format("✓ SENT TO RUM: {0}: {1} ({2}ms)", rumEvent.Type, rumEvent.Name, rumEvent.Duration);
                    Console.WriteLine($"[RUM] {message}");
                    OnApiStatusChanged(message, "Green");
                    OnApiEventLogged(string.Format("[SUCCESS] {0}", message));
                }
                else
                {
                    var message = string.Format("✗ RUM FAILED: {0}: {1} - HTTP {2}", rumEvent.Type, rumEvent.Name, response.StatusCode);
                    Console.WriteLine($"[RUM] {message}");
                    OnApiStatusChanged(message, "Red");
                    OnApiEventLogged(string.Format("[FAILED] {0}", message));
                    OnApiEventLogged(string.Format("[FAILED] Response: {0}", responseBody));
                }
            }
            catch (Exception ex)
            {
                var message = string.Format("ERROR: {0}", ex.Message);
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
            return "mobile_event_timing"; // All events are timing events in MAUI
        }
        
        private string ConvertTimingType(string type)
        {
            switch (type)
            {
                case "pageView":
                    return "p";    // page timing - WORKS
                case "customEvent":
                    return "n";    // network timing
                case "userAction":
                    return "n";    // network timing  
                default:
                    return "p";
            }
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

            var json = JsonConvert.SerializeObject(rumMessage);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            content.Headers.Add("X-ApiKey", _apiKey);

            OnApiEventLogged(string.Format("[SESSION] Starting new session: {0}...", _sessionId.Substring(0, 8)));
            OnApiEventLogged(string.Format("[SESSION] Payload: {0}", json));

            try
            {
                var response = await _httpClient.PostAsync("https://api.raygun.com/events", content);
                var responseBody = await response.Content.ReadAsStringAsync();
                
                OnApiEventLogged(string.Format("[SESSION] Response: HTTP {0} {1}", (int)response.StatusCode, response.StatusCode));
                OnApiEventLogged(string.Format("[SESSION] Body: {0}", responseBody));
                
                if (response.IsSuccessStatusCode)
                {
                    OnApiEventLogged("[SESSION] ✓ Session started successfully");
                }
                else
                {
                    OnApiEventLogged("[SESSION] ✗ Session start failed");
                }
            }
            catch (Exception ex)
            {
                OnApiEventLogged(string.Format("[SESSION] ERROR: {0}", ex.Message));
            }
        }

        public void Dispose()
        {
            _httpClient?.Dispose();
        }
    }

    public class RumEvent
    {
        public string Type { get; set; }
        public string Name { get; set; }
        public double Duration { get; set; }
        public DateTime Timestamp { get; set; }
        public string SessionId { get; set; }
        public string Platform { get; set; }
        public Dictionary<string, object> CustomData { get; set; } = new Dictionary<string, object>();
    }

    public class RumEventArgs : EventArgs
    {
        public RumEvent Event { get; set; }
    }

    public class ApiStatusEventArgs : EventArgs
    {
        public string Message { get; set; }
        public string Color { get; set; }
    }

    public class ApiEventLogArgs : EventArgs
    {
        public string Message { get; set; }
    }
}
