using System.Security.Claims;
using Hrms.Modules.Suggestion.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Mvc;

namespace Hrms.Modules.Suggestion.Endpoints;

public static class SuggestionEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/sugg").WithTags("Suggestion");

        g.MapGet("/projects/{projectId:guid}/candidates", async (
                Guid projectId, DateOnly from, DateOnly to,
                int? limit, decimal? allocationPct, [FromQuery] Guid[]? requiredSkillIds,
                HttpContext http, SuggestionService svc, CancellationToken ct) =>
        {
            var scope = ReadScope(http.User);

            var outcome = await svc.SuggestAsync(
                projectId, from, to, limit ?? 10, allocationPct, scope, ct, requiredSkillIds);

            if (outcome.Error is { } err)
                return Results.Problem(
                    title: err.Code, detail: err.Message, statusCode: err.Status);

            return Results.Ok(outcome.Response);
        })
            .WithName("SuggestCandidates")
            .WithSummary("Goi y nhan su cho mot du an trong khoang ngay, co diem va giai thich")
            .RequireAuthorization("ManagerOrAdmin");
    }

    // Admin kiem truoc: tai khoan co ca hai role van khong bi gioi han.
    // Vai tro lay tu role, khong suy ra tu viec co emp_id.
    private static SuggestionScope ReadScope(ClaimsPrincipal user)
    {
        if (user.IsInRole("Admin"))
            return new SuggestionScope(true, null);

        Guid? empId = Guid.TryParse(user.FindFirstValue("emp_id"), out var id) ? id : null;
        return new SuggestionScope(false, empId);
    }
}
