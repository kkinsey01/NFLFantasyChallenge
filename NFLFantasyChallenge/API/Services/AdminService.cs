using Microsoft.EntityFrameworkCore;
using NFLFantasyChallenge.API.DTOs.Admin;
using NFLFantasyChallenge.API.DTOs.Admin.EditScores;
using NFLFantasyChallenge.API.DTOs.Admin.ManageUsers;
using NFLFantasyChallenge.API.DTOs.Auth;
using NFLFantasyChallenge.API.DTOs.Lineup;
using NFLFantasyChallenge.API.Enums;
using NFLFantasyChallenge.API.Services.Interfaces;
using NFLFantasyChallenge.Middleware;
using NFLFantasyChallenge.Models;
using ScoreUpdater.Services;

namespace NFLFantasyChallenge.API.Services;

public class AdminService : IAdminService
{
    private readonly FantasyDbContext _context;
    private readonly IEmailService _emailService;
    private readonly ScoreService _scoreService;

    public AdminService(FantasyDbContext context, IEmailService emailService, ScoreService scoreService)
    {
        _context = context;
        _emailService = emailService;
        _scoreService = scoreService;
    }

    public async Task<EditScoresDropdownDTO> GetEditScoresDropdownInfo()
    {
        var result = new EditScoresDropdownDTO();

        var dbTeams = await _context.Players
                                    .Select(s => s.Team)
                                    .Distinct()
                                    .OrderBy(o => o)
                                    .ToListAsync();

        result.Teams = dbTeams;

        var weeks = new List<string>()
        {
            "Wildcard",
            "Divisional",
            "Conference",
            "Super Bowl"
        };

        result.Weeks = weeks;

        return result;
    }

    public async Task<List<EditScoresPlayersByPositionDTO>> GetEditScoresPlayerInfo(string Team, string Week)
    {
        var teamPlayers = await _context.Players
                                        .Where(w => w.Team == Team)
                                        .ToListAsync();

        var result = new List<EditScoresPlayersByPositionDTO>();

        var positionOrder = new List<string>{ "QB", "RB", "WR", "TE", "K", "D" };
        var positions = teamPlayers.Select(s => s.Position)
                                   .Distinct()                                   
                                   .OrderBy(o => positionOrder.IndexOf(o))
                                   .ToList();

        foreach (var position in positions)
        {
            var playersByPosition = teamPlayers.Where(w => w.Position == position).ToList();

            result.Add(new EditScoresPlayersByPositionDTO()
            {
                Position = Enum.Parse<PlayerPosition>(position),
                Players = playersByPosition
                    .Select(s => new EditScoresPlayerDTO()
                    {
                        PlayerId = s.PlayerId,
                        PlayerName = s.Name,
                        Score = GetScore(s, Week)
                    })
                    .ToList()
            });
        }                

        return result;
    }

    private double? GetScore(Player player, string week)
    {
        if (week.Equals("Wildcard", StringComparison.CurrentCultureIgnoreCase))
        {
            return player.WildcardScore;
        }
        if (week.Equals("Divisional", StringComparison.CurrentCultureIgnoreCase))
        {
            return player.DivisionalScore;
        }
        if (week.Equals("Conference", StringComparison.CurrentCultureIgnoreCase))
        {
            return player.ConferenceScore;
        }
        if (week.Equals("Super Bowl", StringComparison.CurrentCultureIgnoreCase))
        {
            return player.SuperBowlScore;
        }

        return null;
    }

    public async Task EditPlayerScores(AllEditScoresPlayersDTO allPlayers)
    {
        var team = allPlayers.Team;
        var week = allPlayers.Week;

        var playerIds = allPlayers.Players.Select(s => s.PlayerId).ToList();
        var dbPlayers = await _context.Players
                                      .Where(w => playerIds.Contains(w.PlayerId))
                                      .ToListAsync();

        foreach (var player in allPlayers.Players)
        {
            var dbPlayer = dbPlayers.Where(w => w.PlayerId == player.PlayerId).FirstOrDefault();
            if (dbPlayer == null)
            {
                throw new FantasyAPIException("Invalid Player");
            }
            if (week == "Wildcard")
            {
                dbPlayer.WildcardScore = player.NewScore;
            }
            else if (week == "Divisional")
            {
                dbPlayer.DivisionalScore = player.NewScore;
            }
            else if (week == "Conference")
            {
                dbPlayer.ConferenceScore = player.NewScore;
            }
            else if (week == "Super Bowl")
            {
                dbPlayer.SuperBowlScore = player.NewScore;
            }
        }

        await _context.SaveChangesAsync();
    }

    public async Task<List<RoleDTO>> GetRoles()
    {
        return await _context.Roles
            .Select(s => new RoleDTO()
            {
                RoleID = s.RoleId,
                RoleName = s.RoleName
            })
            .ToListAsync();
    }

    public async Task<List<UserDTO>> GetUsers()
    {
        return await _context.Users
            .Select(s => new UserDTO()
            {
                UserID = s.UserId,
                UserName = s.Username,
                Password = "",
                FullName = s.FullName,
                PhoneNumber = s.Email ?? "",
                Balance = s.Balance,
                RoleID = s.RoleId,
                RoleName = s.Role.RoleName,
            })
            .OrderBy(o => o.FullName)
            .ToListAsync();
    }

    public async Task UpdateUser(UserDTO user)
    {
        var dbUser = await _context.Users
            .Include(i => i.Role)
            .Where(w => w.UserId == user.UserID)
            .FirstOrDefaultAsync();

        if (dbUser == null)
        {
            throw new FantasyAPIException("Invalid User");
        }

        if (dbUser.Username != user.UserName)
        {
            if (await _context.Users.AnyAsync(a => a.Username == user.UserName))
            {
                throw new FantasyAPIException("Username already taken");
            }
            dbUser.Username = user.UserName;
        }

        if (!string.IsNullOrEmpty(user.Password))
        {
            var hashedPassword = BCrypt.Net.BCrypt.HashPassword(user.Password);
            dbUser.Password = hashedPassword;
        }

        if (dbUser.FullName != user.FullName)
        {
            dbUser.FullName = user.FullName;
        }

        if (dbUser.Email != user.PhoneNumber)
        {
            dbUser.Email = user.PhoneNumber;
        }

        if (dbUser.Balance != user.Balance)
        {
            dbUser.Balance = user.Balance;
        }

        if (dbUser.RoleId != user.RoleID)
        {
            dbUser.RoleId = user.RoleID;
        }

        await _context.SaveChangesAsync();
    }

    public async Task DeleteUser(int userId)
    {
        var dbUser = await _context.Users.FindAsync(userId);

        if (dbUser == null)
        {
            throw new FantasyAPIException("Invalid User");
        }

        var userLineups = await _context.Lineups.Where(w => w.UserId == userId).ToListAsync();

        if (userLineups.Count != 0)
        {
            foreach (var lineup in userLineups)
            {
                _context.Lineups.Remove(lineup);
            }
        }

        _context.Users.Remove(dbUser);

        await _context.SaveChangesAsync();
    }

    public async Task<List<ManageUserDTO>> GetUserBalances()
    {
        var userResults = await _context.Users
            .Select(s => new ManageUserDTO()
            {
                UserId = s.UserId,
                Name = s.FullName,
                Balance = s.Balance,
                LineupStatus = ""
            })
            .OrderByDescending(o => o.Balance)
            .ThenBy(t => t.Name)
            .ToListAsync();

        var lineupStatuses = await _context.Lineups
            .Select(s => new
            {
                s.LineupId,
                s.UserId,
                s.LineupStatus.StatusName
            })
            .ToListAsync();

        foreach (var user in userResults)
        {
            user.LineupStatus = lineupStatuses
                .Where(w => w.UserId == user.UserId)
                .Select(s => s.StatusName)
                .FirstOrDefault() ?? "Creating";
        }

        return userResults;
    }

    public async Task UpdateUserBalance(ManageUserDTO manageBalanceDTO)
    {
        var user = await _context.Users           
            .Where(w => w.UserId == manageBalanceDTO.UserId).FirstOrDefaultAsync();

        if (user == null)
        {
            throw new FantasyAPIException("Invalid User");
        }

        var userLineup = await _context.Lineups
            .Include(i => i.LineupStatus)
            .Where(w => w.UserId == manageBalanceDTO.UserId)
            .FirstOrDefaultAsync();

        if (user.Balance != manageBalanceDTO.Balance)
        {
            user.Balance = manageBalanceDTO.Balance;

            if (userLineup != null && userLineup.LineupStatus.StatusName != "Creation" && userLineup.LineupStatus.StatusName != "Approval")
            {
                LineupStatus? newStatus = null;
                if (user.Balance > 0)
                {
                    newStatus = await _context.LineupStatuses
                        .Where(w => w.StatusName == "Payment")
                        .FirstOrDefaultAsync();
                }
                else
                {
                    newStatus = await _context.LineupStatuses
                        .Where(w => w.StatusName == "Finalized")
                        .FirstOrDefaultAsync();
                }

                if (newStatus != null)
                {
                    userLineup.LineupStatus = newStatus;
                }                
            }

            await _context.SaveChangesAsync();
        }        
    }

    public async Task<List<PendingRegistrationDTO>> GetPendingRegistrations()
    {
        var result = await _context.PendingRegistrations
            .Select(s => new PendingRegistrationDTO()
            {
                PendingRegistrationId = s.PendingRegistrationId,
                Username = s.Username,
                FullName = s.FullName,
                Email = s.Email ?? "",
                CreationDate = s.RegistrationTime
            })
            .OrderBy(o => o.CreationDate)
            .ToListAsync();

        return result;
    }
    
    public async Task ApprovePendingRegistration(int regsitrationId)
    {
        var pendingRegistration = await _context.PendingRegistrations
            .FindAsync(regsitrationId);

        if (pendingRegistration == null)
        {
            throw new FantasyAPIException("Registration not found");
        }

        var role = await _context.Roles.FirstAsync(w => w.RoleName == "Player");

        var newUser = new User()
        {
            Username = pendingRegistration.Username,
            Password = pendingRegistration.Password,
            FullName = pendingRegistration.FullName,
            Email = pendingRegistration.Email,
            Balance = 20,
            Role = role
        };

        _context.Users.Add(newUser);

        _context.PendingRegistrations.Remove(pendingRegistration);

        await _context.SaveChangesAsync();

        //await _emailService.SendApprovedRegistrationMessage(newUser);
    }

    public async Task DenyPendingRegistration(int registrationId)
    {
        var pendingRegistration = await _context.PendingRegistrations
            .FindAsync(registrationId);

        if (pendingRegistration == null)
        {
            throw new FantasyAPIException("Registration not found");
        }

        _context.PendingRegistrations.Remove(pendingRegistration);

        await _context.SaveChangesAsync();
    }

    public async Task<string> UpdateScoresForWeek(string week)
    {
        // go through a specific week 
        // have to get the gameID, and use each player's playerID to get their fantasy scores. 
        // Unfortunately it looks like it's a seperate API call for each individual player
       
        // start with getting all the games for a week
        var weeksGames = await _scoreService.GetWeeksGames(week);

        // list of all players in a lineup
        var playersInALineup = await _context.Slots
            .Where(w => w.Player != null)
            .Select(s => s.Player)
            .Distinct()
            .ToListAsync();

        foreach (var game in weeksGames)
        {
            var playersToUpdate = playersInALineup
                .Where(w => w.RapidApiTeamId.ToString() == game.TeamIDAway || w.RapidApiTeamId.ToString() == game.TeamIDHome)
                .ToList();

            foreach (var player in playersToUpdate)
            {
                double scoreForWeek = 0;
                if (player.Position == "D")
                {
                    scoreForWeek = await _scoreService.GetScoresForTeamForWeek(game.GameId, player.RapidApiTeamId.ToString());
                } 
                else
                {                   
                    scoreForWeek = await _scoreService.GetScoresForPlayerForWeek(game.GameId, player.RapidApiPlayerId.ToString());
                }                    

                switch (week)
                {
                    case "1":
                        player.WildcardScore = scoreForWeek;
                        break;
                    case "2":
                        player.DivisionalScore = scoreForWeek;
                        break;
                    case "3":
                        player.ConferenceScore = scoreForWeek;
                        break;
                    case "4":
                        player.SuperBowlScore = scoreForWeek;
                        break;
                }               
            }
        }

        await _context.SaveChangesAsync();

        return "";
    }

    public async Task<List<LineupViewDTO>> GetLineupForApproval(int userId)
    {
        var userLineup = await _context.Lineups
            .Include(i => i.LineupStatus)
            .Include(i => i.Slots)
            .ThenInclude(t => t.Player)
            .Where(w => w.UserId == userId)
            .FirstOrDefaultAsync();

        if (userLineup == null)
        {
            throw new FantasyAPIException("Lineup not found");
        }

        if (userLineup.LineupStatus.StatusName != "Approval")
        {
            throw new FantasyAPIException("Lineup is not up for approval");
        }

        var players = userLineup.Slots
            .Select(s => new LineupViewDTO()
            {
                PlayerId = s.PlayerId ?? 0,
                SlotIndex = s.SlotIndex,
                PlayerName = s.Player.Name,
                Position = s.Player.Position,
                Team = s.Player.Team,
                TotalScore = (s.Player.WildcardScore + s.Player.DivisionalScore + s.Player.ConferenceScore + s.Player.SuperBowlScore) ?? 0
            })
            .ToList();

        return players;
    }

    public async Task ApproveLineup(int userId)
    {
        var userLineup = await _context.Lineups
            .Include(i => i.User)
            .Include(i => i.LineupStatus)
            .Where(w => w.UserId == userId)
            .FirstOrDefaultAsync();

        if (userLineup == null)
        {
            throw new FantasyAPIException("Lineup not found");
        }

        if (userLineup.LineupStatus.StatusName != "Approval")
        {
            throw new FantasyAPIException("Lineup is not up for approval");
        }

        LineupStatus? newStatus = null;
        if (userLineup.User.Balance > 0)
        {
            newStatus = await _context.LineupStatuses
                .Where(w => w.StatusName == "Payment")
                .FirstOrDefaultAsync();
        }
        else
        {
            newStatus = await _context.LineupStatuses
                .Where(w => w.StatusName == "Finalized")
                .FirstOrDefaultAsync();
        }

        if (newStatus == null)
        {
            throw new FantasyAPIException("Invalid status");
        }

        userLineup.LineupStatus = newStatus;

        await _context.SaveChangesAsync();
    }

    public async Task DenyLineup(int userId)
    {
        var userLineup = await _context.Lineups
            .Include(i => i.LineupStatus)
            .Where(w => w.UserId == userId)
            .FirstOrDefaultAsync();

        if (userLineup == null)
        {
            throw new FantasyAPIException("Lineup not found");
        }

        if (userLineup.LineupStatus.StatusName != "Approval")
        {
            throw new FantasyAPIException("Lineup is not up for approval");
        }

        var newStatus = await _context.LineupStatuses
            .Where(w => w.StatusName == "Creation")
            .FirstOrDefaultAsync();

        if (newStatus == null)
        {
            throw new FantasyAPIException("Invalid status");
        }

        userLineup.LineupStatus = newStatus;

        await _context.SaveChangesAsync();
    }
}
