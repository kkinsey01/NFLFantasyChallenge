using NFLFantasyChallenge.API.DTOs;

namespace NFLFantasyChallenge.API.Services.Interfaces;

public interface IWebService
{
    public Task<AccountStatusDTO> GetAccountStatus(int userId);
}
