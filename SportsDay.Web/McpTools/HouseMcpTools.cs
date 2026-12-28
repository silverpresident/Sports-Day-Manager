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
        private readonly McpUserContext _userContext;
        private readonly McpAuthorizationService _authorizationService;

        public HouseMcpTools(
            IHouseService houseService,
            McpUserContext userContext,
            McpAuthorizationService authorizationService)
        {
            _houseService = houseService;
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

        [McpServerTool(Name = "create_house")]
        [Description("Creates a house. Requires Administrator role.")]
        public async Task<House> CreateHouseAsync(string name, string color, string colorName, string? logoUrl = null)
        {
            _authorizationService.RequireAdministrator("create_house");
            return await _houseService.CreateAsync(new House
            {
                Name = name, Color = color, ColorName = colorName, LogoUrl = logoUrl, CreatedBy = _userContext.UserName
            });
        }

        [McpServerTool(Name = "delete_house")]
        [Description("Deletes an empty house. Requires Administrator role.")]
        public async Task<string> DeleteHouseAsync(int houseId)
        {
            _authorizationService.RequireAdministrator("delete_house");
            await _houseService.DeleteAsync(houseId);
            return $"House {houseId} deleted.";
        }
    }
}
