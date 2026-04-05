
using IPLDashboard_SingleR_.Hubs;
using IPLDashboard_SingleR_.Models;
using Microsoft.AspNetCore.SignalR;
using System.Globalization;
using System.Text.Json;

namespace IPLDashboard_SingleR_.Services
{
    public class ScoreUpdaterService : BackgroundService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IHubContext<ScoreHub> _hubContext;
        private readonly string _apiKey;
        private DashboardData _lastDashboard = null;

        private const string IPL_SERIES_ID = "87c62aac-bc3c-4738-ab93-19da0690488f";

        public ScoreUpdaterService(IHttpClientFactory httpClientFactory,IHubContext<ScoreHub> hubContext, IConfiguration configuration)
        {
            _httpClientFactory = httpClientFactory;
            _hubContext = hubContext;
            _apiKey = configuration["CricApiKey"];
        }

        public async Task BroadcastCurrentData(IClientProxy caller)
        {
            if (_lastDashboard == null)
            {
                _lastDashboard = await FetchSchedule();
            }
            if (_lastDashboard != null)
            {
                await caller.SendAsync("ReceiveScore", _lastDashboard);
            }
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // Step 1 — fetch schedule (used rarely)
            var dashboard = await FetchSchedule();
            await _hubContext.Clients.All.SendAsync("ReceiveScore", dashboard);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    if (dashboard.LiveMatch != null)
                    {
                        // Step 2 — match is live, poll score every 2 min
                        while (!stoppingToken.IsCancellationRequested)
                        {
                            var liveDetail = await FetchLiveMatchDetails(dashboard.LiveMatch.Id);

                            if (liveDetail != null)
                            {
                                dashboard.LiveMatch = liveDetail;
                                _lastDashboard = dashboard; 
                                await _hubContext.Clients.All.SendAsync("ReceiveScore", dashboard);

                                if (liveDetail.MatchEnded)
                                {
                                    Console.WriteLine("Match ended. Refreshing schedule.");
                                    dashboard = await FetchSchedule();
                                    await _hubContext.Clients.All.SendAsync("ReceiveScore", dashboard);
                                    break;
                                }
                            }

                            await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken);
                        }
                    }
                    else if (dashboard.UpcomingMatches?.Count > 0)
                    {
                        // Step 3 — no live match, wait until next match starts
                        var nextMatch = dashboard.UpcomingMatches.First();
                        var matchTime = DateTime.ParseExact(nextMatch.DateTimeGMT,
                            "yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);

                        var waitTime = matchTime - DateTime.UtcNow;

                        if (waitTime.TotalMinutes > 0)
                        {
                            Console.WriteLine($"Next match in {waitTime.TotalMinutes:F0} minutes. Waiting...");
                            await Task.Delay(waitTime, stoppingToken);
                        }
                        // 👈 after wait, refresh schedule to pick up live match
                        dashboard = await FetchSchedule();
                        await _hubContext.Clients.All.SendAsync("ReceiveScore", dashboard);
                    }
                    else
                    {
                        // No matches — check again in 1 hour
                        Console.WriteLine("No upcoming matches. Sleeping 1 hour.");
                        await Task.Delay(TimeSpan.FromHours(1), stoppingToken);

                        // 👈 refresh after sleep
                        dashboard = await FetchSchedule();
                        await _hubContext.Clients.All.SendAsync("ReceiveScore", dashboard);
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error: {ex.Message}");
                    await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
                }
            }
        }

        private async Task<DashboardData> FetchSchedule()
        {
            var dashboard = new DashboardData();
            try
            {
                var client = _httpClientFactory.CreateClient();
                var url = $"https://api.cricapi.com/v1/series_info?apikey={_apiKey}&id={IPL_SERIES_ID}";
                var response = await client.GetStringAsync(url);

                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var result = JsonSerializer.Deserialize<SeriesApiResponse>(response, options);

                var allMatches = result?.Data?.MatchList;
                var matchEnded = allMatches?
                    .Where(a => a.MatchEnded)
                    .OrderByDescending(b => DateTime.ParseExact(b.DateTimeGMT, "yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture))
                    .ToList();

                var liveMatch = allMatches
                    .FirstOrDefault(m => m.MatchStarted && !m.MatchEnded);

                var upcomingMatches = allMatches?
                    .Where(a => !a.MatchStarted && !a.MatchEnded)
                    .OrderBy(b => DateTime.ParseExact(b.DateTimeGMT, "yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture))
                    .ToList();

                dashboard = new DashboardData
                {
                    LiveMatch = liveMatch,
                    RecentResults = matchEnded,
                    UpcomingMatches = upcomingMatches
                };
                _lastDashboard = dashboard;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
            }
            return dashboard;
        }

        private async Task<Match> FetchLiveMatchDetails(string liveMatchID)
        {
            var liveMatchDetail = new Match();
            try
            {
                var client = _httpClientFactory.CreateClient();
                var url = $"https://api.cricapi.com/v1/match_info?apikey={_apiKey}&id={liveMatchID}";
                var response = await client.GetStringAsync(url);

                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var result = JsonSerializer.Deserialize<MatchInfoResponse>(response, options);

                liveMatchDetail= result?.Data;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
            }
            return liveMatchDetail;
        }
    }
}
