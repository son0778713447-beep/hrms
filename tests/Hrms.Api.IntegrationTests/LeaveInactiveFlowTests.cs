using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Hrms.Modules.Organization.Data;
using Hrms.Sql.IntegrationTests;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit.Abstractions;

namespace Hrms.Api.IntegrationTests;

public sealed class LeaveInactiveFlowTests(ITestOutputHelper output)
{
    [Fact]
    public async Task Inactive_employee_is_blocked_from_new_leave_but_old_requests_can_be_rejected_or_deleted()
    {
        await using var database = new SqlDatabase(output);
        await database.CreateAsync();
        await using var factory = new ApiFactory(database.ConnectionString);
        await factory.InitializeAsync();
        await factory.SeedScopeAsync();
        using var admin = await factory.LoginAsync(TestRole.Admin);
        using var pm = await factory.LoginAsync(TestRole.ProjectManager);
        using var employee = await factory.LoginAsync(TestRole.Employee);

        var self = factory.EmployeeIds[TestRole.Employee];
        var today = factory.Today;

        var createdApprove = await employee.PostAsJsonAsync("/api/org/leave-requests",
            new { employeeId = self, fromDate = today.AddDays(200), toDate = today.AddDays(201) });
        Assert.Equal(HttpStatusCode.Created, createdApprove.StatusCode);
        var pendingApproveId = await IdAsync(createdApprove);

        var createdDelete = await employee.PostAsJsonAsync("/api/org/leave-requests",
            new { employeeId = self, fromDate = today.AddDays(204), toDate = today.AddDays(205) });
        Assert.Equal(HttpStatusCode.Created, createdDelete.StatusCode);
        var pendingDeleteId = await IdAsync(createdDelete);

        using (var scope = factory.Services.CreateScope())
        {
            var org = scope.ServiceProvider.GetRequiredService<OrgDbContext>();
            var row = await org.Employees.SingleAsync(e => e.Id == self);
            row.IsActive = false;
            await org.SaveChangesAsync();
        }

        // Admin and PM may not open new requests for a former employee.
        var adminCreate = await admin.PostAsJsonAsync("/api/org/leave-requests",
            new { employeeId = self, fromDate = today.AddDays(208), toDate = today.AddDays(209) });
        Assert.Equal(HttpStatusCode.Conflict, adminCreate.StatusCode);
        Assert.Equal("EMPLOYEE_INACTIVE", await TitleAsync(adminCreate));

        var pmCreate = await pm.PostAsJsonAsync("/api/org/leave-requests",
            new { employeeId = self, fromDate = today.AddDays(208), toDate = today.AddDays(209) });
        Assert.Equal(HttpStatusCode.Conflict, pmCreate.StatusCode);
        Assert.Equal("EMPLOYEE_INACTIVE", await TitleAsync(pmCreate));

        var selfCreate = await employee.PostAsJsonAsync("/api/org/leave-requests",
            new { employeeId = self, fromDate = today.AddDays(208), toDate = today.AddDays(209) });
        Assert.Equal(HttpStatusCode.Conflict, selfCreate.StatusCode);
        Assert.Equal("EMPLOYEE_INACTIVE", await TitleAsync(selfCreate));

        var update = await admin.PutAsJsonAsync($"/api/org/leave-requests/{pendingDeleteId}",
            new { employeeId = self, fromDate = today.AddDays(210), toDate = today.AddDays(211) });
        Assert.Equal(HttpStatusCode.Conflict, update.StatusCode);
        Assert.Equal("EMPLOYEE_INACTIVE", await TitleAsync(update));

        // Moving the request to an active employee does not launder the inactive owner.
        var transfer = await admin.PutAsJsonAsync($"/api/org/leave-requests/{pendingDeleteId}",
            new { employeeId = factory.EmployeeIds[TestRole.ProjectManager], fromDate = today.AddDays(210), toDate = today.AddDays(211) });
        Assert.Equal(HttpStatusCode.Conflict, transfer.StatusCode);
        Assert.Equal("EMPLOYEE_INACTIVE", await TitleAsync(transfer));

        // Approval is blocked, rejection and deletion still clean up history.
        var approve = await admin.PostAsync($"/api/org/leave-requests/{pendingApproveId}/approve", null);
        Assert.Equal(HttpStatusCode.Conflict, approve.StatusCode);
        Assert.Equal("EMPLOYEE_INACTIVE", await TitleAsync(approve));

        var reject = await admin.PostAsync($"/api/org/leave-requests/{pendingApproveId}/reject", null);
        Assert.Equal(HttpStatusCode.OK, reject.StatusCode);
        Assert.Equal("TuChoi",
            (await reject.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString());

        var delete = await admin.DeleteAsync($"/api/org/leave-requests/{pendingDeleteId}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        var list = await admin.GetFromJsonAsync<JsonElement>($"/api/org/leave-requests?employeeId={self}");
        Assert.Equal(JsonValueKind.Array, list.ValueKind);
        var ids = list.EnumerateArray().Select(r => r.GetProperty("id").GetGuid()).ToList();
        Assert.Contains(pendingApproveId, ids);
        Assert.DoesNotContain(pendingDeleteId, ids);
    }

    private static async Task<Guid> IdAsync(HttpResponseMessage response)
        => (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

    private static async Task<string?> TitleAsync(HttpResponseMessage response)
        => (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("title").GetString();
}
