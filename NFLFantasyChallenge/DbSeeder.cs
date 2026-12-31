using NFLFantasyChallenge.API.DTOs.JSON;
using NFLFantasyChallenge.Models;
using ScoreUpdater.Services;
using System.Data.Common;
using System.Text.Json;

namespace NFLFantasyChallenge;

public class DbSeeder
{
    private readonly ScoreService _scoreService;

    public DbSeeder(ScoreService scoreService)
    {
        _scoreService = scoreService;
    }

    public async Task Seed(FantasyDbContext db)
    {
        if (!db.Roles.Any())
        {
            var roles = new List<Role>()
            {
                new Role() {RoleName = "Player"},
                new Role() {RoleName = "Admin"},
                new Role() {RoleName = "DevAdmin"}
            };

            db.Roles.AddRange(roles);
            db.SaveChanges();
        } 

        //if (!db.Players.Any())
        //{
        //    await AddPlayers(db);
        //}        

        if (!db.ChallengeRules.Any())
        {
            var challengeRules = new List<ChallengeRule>()
            {
                new ChallengeRule() { Name = "QbCount", Description = "2" },
                new ChallengeRule() { Name = "RbCount", Description = "4" },
                new ChallengeRule() { Name = "WrCount", Description = "4" },
                new ChallengeRule() { Name = "TeCount", Description = "2" },
                new ChallengeRule() { Name = "KCount", Description = "1" },
                new ChallengeRule() { Name = "DCount", Description = "1" }
            };

            db.ChallengeRules.AddRange(challengeRules);
            db.SaveChanges();
        }

        if (!db.LineupStatuses.Any())
        {
            var lineupStatuses = new List<LineupStatus>()
            {
                new LineupStatus() { StatusName = "Creation" },
                new LineupStatus() { StatusName = "Approval" },
                new LineupStatus() { StatusName = "Payment" },
                new LineupStatus() { StatusName = "Finalized" }
            };

            db.LineupStatuses.AddRange(lineupStatuses);
            db.SaveChanges();
        }
    }

    private async Task AddPlayers(FantasyDbContext db)
    {
        var positions = new List<string>() { "QB", "RB", "WR", "TE", "PK" };

        //var teamAbbreviations = new List<string>() { "DEN" };

        var teamAbbreviations = new List<string>() { "DEN", "PIT", "HOU", "JAX", "BUF", "NE", "LAC",
                                         "SEA", "CAR", "LAR", "PHI", "SF", "CHI", "GB" };

        var teamLookups = new Dictionary<string, string>()
        {
            { "DEN", "Broncos" },
            { "PIT", "Steelers" },
            { "HOU", "Texans" },
            { "JAX", "Jaguars" },
            { "BUF", "Bills" },
            { "NE", "Patriots"},
            { "LAC", "Chargers" },
            { "SEA", "Seahawks" },
            { "CAR", "Panthers" },
            { "LAR", "Rams" },
            { "PHI", "Eagles" },
            { "SF", "49ers" },
            { "CHI", "Bears" },
            { "GB", "Packers" }
        };

        foreach (var teamAbv in teamAbbreviations)
        {
            var teamPlayers = await _scoreService.GetTeamsPlayers(teamAbv);
            foreach (var position in positions)
            {
                var playersForPosition = teamPlayers
                    .Where(w => w.Pos == position)
                    .OrderBy(o => o.LongName)
                    .ToList();

                foreach (var player in playersForPosition)
                {                    
                    var newPlayer = new Player()
                    {
                        Name = player.LongName,
                        Team = teamAbv,
                        Position = position == "PK" ? "K" : position,
                        Year = DateTime.Now.Year.ToString(),
                        WildcardScore = 0,
                        DivisionalScore = 0,
                        ConferenceScore = 0,
                        SuperBowlScore = 0,
                        RapidApiPlayerId = int.TryParse(player.PlayerId, out var apiPlayerId) ? apiPlayerId : 0,
                        RapidApiTeamId = int.TryParse(player.TeamId, out var apiTeamId) ? apiTeamId : 0
                    };

                    db.Players.Add(newPlayer);
                }
            }
            var defense = new Player()
            {
                Name = teamLookups[teamAbv],
                Team = teamAbv,
                Position = "D",
                Year = DateTime.Now.Year.ToString(),
                WildcardScore = 0,
                DivisionalScore = 0,
                ConferenceScore = 0,
                SuperBowlScore = 0,
                RapidApiPlayerId = 0,
                RapidApiTeamId = int.TryParse(teamPlayers.Select(s => s.TeamId).First(), out var defenseTeamId) ? defenseTeamId : 0
            };
            db.Players.Add(defense);
        }

        await db.SaveChangesAsync();
    }
}
