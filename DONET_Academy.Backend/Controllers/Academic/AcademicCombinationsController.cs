using DONET_Academy.Core.Contracts;
using DONET_Academy.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DONET_Academy.Backend.Controllers.Academic;

/// <summary>TV2 — Tổ hợp môn của học sinh: chọn/bỏ chọn, đặt tổ hợp chính, tạo/sửa/xóa tổ hợp tự tạo.</summary>
[ApiController, Route("api/academic/combinations"), Authorize(Roles = AppRoles.Student)]
public sealed class AcademicCombinationsController(ICombinationService combinations, ICurrentUserService currentUser) : AcademicControllerBase
{
    private int StudentId => currentUser.GetCurrentStudentId();
    private int UserId => currentUser.GetCurrentUserId();

    [HttpGet]
    public async Task<ActionResult<MyCombinationsPageDto>> GetMine(CancellationToken ct) =>
        Ok(await combinations.GetMyCombinationsAsync(StudentId, UserId, ct));

    [HttpPost("{id:int}/select")]
    public async Task<IActionResult> Select(int id, CancellationToken ct) =>
        FromMessage(await combinations.SelectAsync(StudentId, UserId, id, ct));

    [HttpDelete("{id:int}/select")]
    public async Task<IActionResult> Unselect(int id, CancellationToken ct) =>
        FromMessage(await combinations.UnselectAsync(StudentId, id, ct));

    [HttpPost("{id:int}/primary")]
    public async Task<IActionResult> SetPrimary(int id, CancellationToken ct) =>
        FromMessage(await combinations.SetPrimaryAsync(StudentId, id, ct));

    [HttpPost]
    public async Task<IActionResult> CreateCustom([FromBody] SaveCustomCombinationRequest request, CancellationToken ct) =>
        FromResult(await combinations.CreateCustomAsync(StudentId, UserId, request, ct));

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateCustom(int id, [FromBody] SaveCustomCombinationRequest request, CancellationToken ct) =>
        FromResult(await combinations.UpdateCustomAsync(StudentId, UserId, id, request, ct));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteCustom(int id, CancellationToken ct) =>
        FromMessage(await combinations.DeleteCustomAsync(StudentId, UserId, id, ct));
}
