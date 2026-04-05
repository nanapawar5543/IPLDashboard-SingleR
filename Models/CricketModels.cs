namespace IPLDashboard_SingleR_.Models
{
    public class SeriesApiResponse
    {
        public SeriesData Data { get; set; }
        public string Status { get; set; }
    }

    public class SeriesData
    {
        public SeriesInfo Info { get; set; }
        public List<Match> MatchList { get; set; }
    }

    public class SeriesInfo
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Startdate { get; set; }
        public string Enddate { get; set; }
        public int Matches { get; set; }
    }

    public class Match
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string MatchType { get; set; }
        public string Status { get; set; }
        public string Venue { get; set; }
        public string Date { get; set; }
        public string DateTimeGMT { get; set; }
        public List<string> Teams { get; set; }
        public List<Score> Score { get; set; }
        public string TossWinner { get; set; }
        public string TossChoice { get; set; }
        public string MatchWinner { get; set; }
        public bool MatchStarted { get; set; }
        public bool MatchEnded { get; set; }
    }

    public class Score
    {
        public int R { get; set; }
        public int W { get; set; }
        public double O { get; set; }
        public string Inning { get; set; }
    }

    public class MatchInfoResponse
    {
        public Match Data { get; set; }
        public string Status { get; set; }
    }

    public class DashboardData
    {
        public Match LiveMatch { get; set; }
        public List<Match> RecentResults { get; set; }
        public List<Match> UpcomingMatches { get; set; }
    }
}