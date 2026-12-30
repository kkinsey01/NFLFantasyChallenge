using Microsoft.EntityFrameworkCore;
using NFLFantasyChallenge.API.DTOs;
using NFLFantasyChallenge.API.Services.Interfaces;
using NFLFantasyChallenge.Models;

namespace NFLFantasyChallenge.API.Services;

public class WebService : IWebService
{
    private readonly FantasyDbContext _context;

    public WebService(FantasyDbContext context)
    {
        _context = context;
    }

    public async Task<AccountStatusDTO> GetAccountStatus(int userId)
    {
        var lineupStatus = await _context.Lineups
            .Where(w => w.UserId == userId)
            .Select(s => s.LineupStatus.StatusName)
            .FirstOrDefaultAsync() ?? "Creation";

        var balance = await _context.Users
            .Where(w => w.UserId == userId)
            .Select(s => s.Balance)
            .FirstOrDefaultAsync();

        return new AccountStatusDTO()
        {
            UserId = userId,
            Lineup1Status = lineupStatus,
            Balance = balance
        };
    }
}
