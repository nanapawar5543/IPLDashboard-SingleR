using Microsoft.AspNetCore.SignalR;
using IPLDashboard_SingleR_.Services;

namespace IPLDashboard_SingleR_.Hubs
{
    public class ScoreHub : Hub
    {
        private readonly ScoreUpdaterService _scoreUpdaterService;

        public ScoreHub(ScoreUpdaterService scoreUpdaterService)
        {
            _scoreUpdaterService = scoreUpdaterService;
        }

        public override async Task OnConnectedAsync()
        {
            await _scoreUpdaterService.BroadcastCurrentData(Clients.Caller);
            await base.OnConnectedAsync();
        }
        public async Task RequestData()
        {
            await _scoreUpdaterService.BroadcastCurrentData(Clients.Caller);
        }
    }
}