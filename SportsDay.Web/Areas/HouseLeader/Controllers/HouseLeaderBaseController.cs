using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace SportsDay.Web.Areas.HouseLeader.Controllers;

[Area("HouseLeader")]
[Authorize]
//[Authorize(Roles = "HouseLeader,Administrator")]
public abstract class HouseLeaderBaseController : Controller
{
    /// <summary>
    /// Gets the house selected for the current House Leader session.
    /// </summary>
    protected int? SelectedHouseId
    {
        get
        {
            var claimValue = User.FindFirstValue("HouseLeaderHouseId");
            return int.TryParse(claimValue, out var houseId) && houseId > 0
                ? houseId
                : null;
        }
    }
}
