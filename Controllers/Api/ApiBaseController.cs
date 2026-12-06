using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NekoDash.Models;
using NekoDash.Services;

namespace NekoDash.Controllers.Api;

/// <summary>База для всех JSON-контроллеров: доступ к хранилищу и текущему пользователю.</summary>
[ApiController]
[Authorize]
public abstract class ApiBaseController : ControllerBase
{
    protected readonly Store Store;

    protected ApiBaseController(Store store) => Store = store;

    protected Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    protected User? CurrentUser(AppData data) => data.Users.FirstOrDefault(u => u.Id == UserId);
}
