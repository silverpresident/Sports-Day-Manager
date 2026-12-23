using System.ComponentModel;
using ModelContextProtocol.Server;
using SportsDay.Lib.Models;
using SportsDay.Lib.Services.Interfaces;
using SportsDay.Lib.ViewModels;

namespace SportsDay.Web.McpTools
{
    [McpServerToolType]
    public class HouseMcpTools
    {
        private readonly IHouseService _houseService;
        private readonly IHouseLeaderService _houseLeaderService;
        private readonly McpUserContext _userContext;
        private readonly McpAuthorizationService _authorizationService;

        public HouseMcpTools(
            IHouseService houseService,
            IHouseLeaderService houseLeaderService,
            McpUserContext userContext,
            McpAuthorizationService authorizationService)
        {
            _houseService = houseService;
            _houseLeaderService = houseLeaderService;
            _userContext = userContext;
            _authorizationService = authorizationService;
        }

        [McpServerTool(Name = "list_houses")]
        [Description("Lists all houses in the system.")]
        public async Task<IEnumerable<House>> ListHousesAsync()
        {
            return await _houseService.GetAllAsync();
        }

        [McpServerTool(Name = "get_house_rankings")]
        [Description("Gets house rankings and point totals for the active tournament.")]
        public async Task<IEnumerable<HouseRankingViewModel>> GetHouseRankingsAsync()
        {
            return await _houseService.GetAllHouseRankingsForActiveTournamentAsync();
        }

        [McpServerTool(Name = "get_house_details")]
        [Description("Gets details for a specific house including events and points.")]
        public async Task<HouseDetailsViewModel?> GetHouseDetailsAsync(int houseId)
        {
            return await _houseService.GetHouseDetailsForActiveTournamentAsync(houseId);
        }

        [McpServerTool(Name = "list_house_leaders")]
        [Description("Lists all house leaders.")]
        public async Task<IEnumerable<HouseLeader>> ListHouseLeadersAsync()
        {
            _authorizationService.RequireAdministrator("list_house_leaders");
            return await _houseLeaderService.GetAllAsync();
        }

        [McpServerTool(Name = "assign_house_leader")]
        [Description("Assigns a user as a leader for a house. Requires Administrator role.")]
        public async Task<HouseLeader> AssignHouseLeaderAsync(int houseId, string userId)
        {
            _authorizationService.RequireAdministrator("assign_house_leader");

            var leader = new HouseLeader
            {
                Id = Guid.NewGuid(),
                HouseId = houseId,
                UserId = userId,
                CreatedBy = _userContext.UserName,
                CreatedAt = DateTime.Now
            };

            return await _houseLeaderService.CreateAsync(leader);
        }

        [McpServerTool(Name = "update_house")]
        [Description("Updates a house's name, colours, and optional logo URL. Requires Administrator role.")]
        public async Task<House> UpdateHouseAsync(
            int houseId,
            string name,
            string color,
            string colorName,
            string? logoUrl = null)
        {
            _authorizationService.RequireAdministrator("update_house");

            var house = await _houseService.GetByIdAsync(houseId)
                ?? throw new KeyNotFoundException("House not found.");

            house.Name = name;
            house.Color = color;
            house.ColorName = colorName;
            house.LogoUrl = logoUrl;
            house.UpdatedBy = _userContext.UserName;

            await _houseService.UpdateAsync(house);
            return house;
        }
    }
}
