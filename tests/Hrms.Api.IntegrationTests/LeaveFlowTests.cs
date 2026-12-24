using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit.Abstractions;

namespace Hrms.Api.IntegrationTests;

public sealed class LeaveFlowTests(ITestOutputHelper output)
{
    private static JsonContent Json(object body) => JsonContent.Create(body);

    [Fact]
    public async Task Employee_submits_own_leave_and_cannot_approve_or_touch_foreign_requests()
    {
        await using var database = new Hrms.Sql.IntegrationTests.SqlDatabase(output);
        await database.CreateAsync();
        await using var factory = new ApiFactory(database.ConnectionString);
        await factory.InitializeAsync();
        await factory.SeedScopeAsync();

        using var employee = await factory.LoginAsync(TestRole.Employee);
        using var pm = await factory.LoginAsync(TestRole.ProjectManager);
        using var admin = await factory.LoginAsync(TestRole.Admin);

        var self = factory.EmployeeIds[TestRole.Employee];
        var from = factory.Today.AddDays(30);
        var to = factory.Today.AddDays(32);

        // Employee creates own pending request.
        var created = await employee.PostAsync("/api/org/leave-requests", Json(new { employeeId = self, fromDate = from, toDate = to }));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var mine = await created.Content.ReadFromJsonAsync<JsonElement>();
        var leaveId = mine.GetProperty("id").GetGuid();
        Assert.Equal("ChoDuyet", mine.GetProperty("status").GetString());

        // Employee cannot create for someone else.
        Assert.Equal(HttpStatusCode.Forbidden, (await employee.PostAsync("/api/org/leave-requests",
            Json(new { employeeId = factory.OutsiderId, fromDate = from, toDate = to }))).StatusCode);

        // Employee list contains only own request.
        var list = await employee.GetFromJsonAsync<JsonElement>("/api/org/leave-requests");
        Assert.All(list.EnumerateArray(), row => Assert.Equal(self, row.GetProperty("employeeId").GetGuid()));

        // Employee cannot approve own request; manager in scope can.
        Assert.Equal(HttpStatusCode.Forbidden, (await employee.PostAsync($"/api/org/leave-requests/{leaveId}/approve", null)).StatusCode);
        var approved = await pm.PostAsync($"/api/org/leave-requests/{leaveId}/approve", null);
        Assert.Equal(HttpStatusCode.OK, approved.StatusCode);
        Assert.Equal("DaDuyet", (await approved.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString());

        // Approved requests are locked for the employee; manager can still change them.
        Assert.Equal(HttpStatusCode.Conflict, (await employee.PutAsync($"/api/org/leave-requests/{leaveId}",
            Json(new { employeeId = self, fromDate = from, toDate = to.AddDays(1) }))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await employee.DeleteAsync($"/api/org/leave-requests/{leaveId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await pm.PutAsync($"/api/org/leave-requests/{leaveId}",
            Json(new { employeeId = self, fromDate = from, toDate = to.AddDays(1) }))).StatusCode);

        // A manager cannot read or approve a request outside their scope; Admin can.
        var outsider = await admin.PostAsJsonAsync("/api/org/leave-requests",
            new { employeeId = factory.OutsiderId, fromDate = from, toDate = to });
        Assert.Equal(HttpStatusCode.Created, outsider.StatusCode);
        var outsiderId = (await outsider.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.Forbidden, (await pm.PostAsync($"/api/org/leave-requests/{outsiderId}/approve", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await pm.GetAsync($"/api/org/leave-requests/{outsiderId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"/api/org/leave-requests/{outsiderId}/approve", null)).StatusCode);
    }

    [Fact]
    public async Task Manager_cannot_approve_own_request_but_admin_can()
    {
        await using var database = new Hrms.Sql.IntegrationTests.SqlDatabase(output);
        await database.CreateAsync();
        await using var factory = new ApiFactory(database.ConnectionString);
        await factory.InitializeAsync();
        await factory.SeedScopeAsync();

        using var pm = await factory.LoginAsync(TestRole.ProjectManager);
        using var admin = await factory.LoginAsync(TestRole.Admin);
        var pmEmployeeId = factory.EmployeeIds[TestRole.ProjectManager];
        var from = factory.Today.AddDays(60);

        var created = await pm.PostAsJsonAsync("/api/org/leave-requests",
            new { employeeId = pmEmployeeId, fromDate = from, toDate = from.AddDays(1) });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var leaveId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var selfDecision = await pm.PostAsync($"/api/org/leave-requests/{leaveId}/approve", null);
        Assert.Equal(HttpStatusCode.Forbidden, selfDecision.StatusCode);
        Assert.Equal("SELF_APPROVAL", (await selfDecision.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("title").GetString());

        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"/api/org/leave-requests/{leaveId}/approve", null)).StatusCode);
    }

    [Fact]
    public async Task Employee_can_edit_and_cancel_pending_request_and_overlap_is_blocked()
    {
        await using var database = new Hrms.Sql.IntegrationTests.SqlDatabase(output);
        await database.CreateAsync();
        await using var factory = new ApiFactory(database.ConnectionString);
        await factory.InitializeAsync();
        await factory.SeedScopeAsync();

        using var employee = await factory.LoginAsync(TestRole.Employee);
        var self = factory.EmployeeIds[TestRole.Employee];
        var from = factory.Today.AddDays(40);
        var to = factory.Today.AddDays(41);

        var created = await employee.PostAsJsonAsync("/api/org/leave-requests",
            new { employeeId = self, fromDate = from, toDate = to });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var leaveId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        // Overlap against the pending request is rejected.
        var overlap = await employee.PostAsJsonAsync("/api/org/leave-requests",
            new { employeeId = self, fromDate = from, toDate = to });
        Assert.Equal(HttpStatusCode.Conflict, overlap.StatusCode);
        Assert.Equal("LEAVE_OVERLAP", (await overlap.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("title").GetString());

        // Edit pending request to a new range, then cancel it.
        var edited = await employee.PutAsJsonAsync($"/api/org/leave-requests/{leaveId}",
            new { employeeId = self, fromDate = from.AddDays(1), toDate = to.AddDays(1) });
        Assert.Equal(HttpStatusCode.OK, edited.StatusCode);
        var editedBody = await edited.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(to.AddDays(1).ToString("yyyy-MM-dd"), editedBody.GetProperty("toDate").GetString());

        Assert.Equal(HttpStatusCode.NoContent, (await employee.DeleteAsync($"/api/org/leave-requests/{leaveId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await employee.GetAsync($"/api/org/leave-requests/{leaveId}")).StatusCode);
    }
}
