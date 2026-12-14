using System.Net;
using System.Net.Http.Json;
using Claims.Application.Claims.Dtos;
using Claims.Domain.Enums;
using Xunit;

namespace Claims.IntegrationTests;

/// <summary>End-to-end workflow through the real HTTP API and MediatR handlers.</summary>
public sealed class ClaimsWorkflowTests : ApiTestBase
{
    public ClaimsWorkflowTests(ClaimsApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Submitted_claim_can_move_through_assessment_approval_and_settlement()
    {
        var claimant = await AsUserAsync("claimant.au@chubb-demo.com");
        var officer = await AsUserAsync("officer.au@chubb-demo.com");
        var officerProfile = await ReadAsync<UserDto>(await officer.GetAsync("/api/auth/me"));

        var createResponse = await claimant.PostAsJsonAsync("/api/claims", new
        {
            market = "AU",
            claimType = "Motor",
            incidentDate = DateTime.UtcNow.AddDays(-3),
            description = "Hail damage to the roof and bonnet during a storm in western Sydney.",
            location = "Parramatta, NSW",
            estimatedLoss = 7200m
        });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<ClaimSummaryDto>(JsonOptions);
        Assert.NotNull(created);
        Assert.StartsWith($"CLM-AU-{DateTime.UtcNow.Year}-", created!.ClaimNumber);
        Assert.Equal(ClaimStatus.Submitted, created.Status);

        // Assign to the AU officer.
        var assigned = await ReadAsync<ClaimDetailDto>(await officer.PostAsJsonAsync(
            $"/api/claims/{created.Id}/assign",
            new { officerId = officerProfile.Id }));
        Assert.Equal(ClaimStatus.UnderReview, assigned.Status);
        Assert.Equal(officerProfile.Id, assigned.AssignedOfficerId);

        // Ask the claimant for the repair quote.
        var requested = await ReadAsync<ClaimDetailDto>(await officer.PostAsJsonAsync(
            $"/api/claims/{created.Id}/request-information",
            new { question = "Please upload the panel beater quote and two photos of the hail damage." }));
        Assert.Equal(ClaimStatus.InformationRequired, requested.Status);

        var pendingRequest = Assert.Single(requested.InformationRequests, r => r.Response is null);

        var answered = await ReadAsync<ClaimDetailDto>(await claimant.PostAsJsonAsync(
            $"/api/claims/{created.Id}/information-responses",
            new { informationRequestId = pendingRequest.Id, response = "Quote and photos uploaded as requested." }));
        Assert.Equal(ClaimStatus.UnderReview, answered.Status);

        // Record the assessment, then the approval, then the settlement.
        var assessed = await ReadAsync<ClaimDetailDto>(await officer.PostAsJsonAsync(
            $"/api/claims/{created.Id}/assessment",
            new
            {
                damageDescription = "Dent repairs to the bonnet and roof; no structural damage found.",
                assessedAmount = 6900m,
                recommendation = "Approve",
                remarks = "Within market repair rates."
            }));
        Assert.Equal(ClaimStatus.Assessment, assessed.Status);

        var decided = await ReadAsync<ClaimDetailDto>(await officer.PostAsJsonAsync(
            $"/api/claims/{created.Id}/decision",
            new { decisionType = "Approved", approvedAmount = 6900m, remarks = "Approved at the assessed amount." }));
        Assert.Equal(ClaimStatus.Approved, decided.Status);
        Assert.Equal(6900m, decided.ApprovedAmount);

        var settled = await ReadAsync<ClaimDetailDto>(await officer.PostAsJsonAsync(
            $"/api/claims/{created.Id}/settlement",
            new { settlementAmount = 6900m, settlementDate = DateTime.UtcNow, remarks = "Paid to the policyholder." }));
        Assert.Equal(ClaimStatus.Settled, settled.Status);
        Assert.Equal(6900m, settled.SettlementAmount);
        Assert.Contains(settled.StatusHistory, h => h.ToStatus == ClaimStatus.Settled);

        // No further settlement is possible once the claim is closed.
        var secondSettlement = await officer.PostAsJsonAsync(
            $"/api/claims/{created.Id}/settlement",
            new { settlementAmount = 100m, settlementDate = DateTime.UtcNow, remarks = "Duplicate settlement." });
        Assert.Equal(HttpStatusCode.BadRequest, secondSettlement.StatusCode);
    }

    [Fact]
    public async Task Decision_before_assessment_is_rejected_by_the_domain()
    {
        var officer = await AsUserAsync("officer.au@chubb-demo.com");
        var claim = await FindClaimAsync(officer, $"CLM-AU-{DateTime.UtcNow.Year}-00001");
        var officerProfile = await ReadAsync<UserDto>(await officer.GetAsync("/api/auth/me"));

        // The claim must be assigned first: workflow actions belong to the assigned officer.
        await ReadAsync<ClaimDetailDto>(await officer.PostAsJsonAsync(
            $"/api/claims/{claim.Id}/assign",
            new { officerId = officerProfile.Id }));

        var response = await officer.PostAsJsonAsync(
            $"/api/claims/{claim.Id}/decision",
            new { decisionType = "Approved", approvedAmount = 1000m, remarks = "Premature approval attempt." });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Approval_above_the_assessed_amount_is_rejected()
    {
        var officer = await AsUserAsync("officer.sg@chubb-demo.com");
        var claim = await FindClaimAsync(officer, $"CLM-SG-{DateTime.UtcNow.Year}-00002");

        var response = await officer.PostAsJsonAsync(
            $"/api/claims/{claim.Id}/decision",
            new { decisionType = "Approved", approvedAmount = 999_999m, remarks = "Above the assessed amount." });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Claimant_cannot_submit_a_claim_in_another_market()
    {
        var claimant = await AsUserAsync("claimant.au@chubb-demo.com");

        var response = await claimant.PostAsJsonAsync("/api/claims", new
        {
            market = "SG",
            claimType = "Property",
            incidentDate = DateTime.UtcNow.AddDays(-1),
            description = "Water damage to the living room floor after a pipe burst.",
            location = "Singapore",
            estimatedLoss = 3000m
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Invalid_submission_returns_validation_errors()
    {
        var claimant = await AsUserAsync("claimant.au@chubb-demo.com");

        var response = await claimant.PostAsJsonAsync("/api/claims", new
        {
            market = "AU",
            claimType = "Motor",
            incidentDate = DateTime.UtcNow.AddDays(-1),
            description = "Too short",
            location = "Sydney",
            estimatedLoss = -5m
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("description", body, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("estimatedLoss", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Document_upload_and_download_round_trip()
    {
        var claimant = await AsUserAsync("claimant.au@chubb-demo.com");
        var claim = await FindClaimAsync(claimant, $"CLM-AU-{DateTime.UtcNow.Year}-00001");

        var bytes = "%PDF-1.4 integration test document"u8.ToArray();
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new("application/pdf");
        form.Add(file, "file", "quote.pdf");

        var upload = await claimant.PostAsync($"/api/claims/{claim.Id}/documents", form);
        var uploaded = await ReadAsync<ClaimDocumentDto>(upload);
        Assert.Equal("quote.pdf", uploaded.FileName);
        Assert.Equal(bytes.Length, uploaded.SizeBytes);

        var download = await claimant.GetAsync($"/api/claims/{claim.Id}/documents/{uploaded.Id}/download");
        download.EnsureSuccessStatusCode();
        Assert.Equal(bytes, await download.Content.ReadAsByteArrayAsync());

        using var badForm = new MultipartFormDataContent();
        var executable = new ByteArrayContent([0x4D, 0x5A]);
        executable.Headers.ContentType = new("application/octet-stream");
        badForm.Add(executable, "file", "malware.exe");

        var rejected = await claimant.PostAsync($"/api/claims/{claim.Id}/documents", badForm);
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
    }

    [Fact]
    public async Task Manager_can_assign_a_claim_in_any_market()
    {
        var manager = await AsUserAsync("manager.apac@chubb-demo.com");
        var claim = await FindClaimAsync(manager, $"CLM-TH-{DateTime.UtcNow.Year}-00001");

        var officer = await AsUserAsync("officer.th@chubb-demo.com");
        var officerProfile = await ReadAsync<UserDto>(await officer.GetAsync("/api/auth/me"));

        var assigned = await ReadAsync<ClaimDetailDto>(await manager.PostAsJsonAsync(
            $"/api/claims/{claim.Id}/assign",
            new { officerId = officerProfile.Id }));

        Assert.Equal(ClaimStatus.UnderReview, assigned.Status);
        Assert.Equal("Somchai Preecha", assigned.AssignedOfficerName);
    }

    [Fact]
    public async Task Manager_cannot_assign_an_officer_from_another_market()
    {
        var manager = await AsUserAsync("manager.apac@chubb-demo.com");
        var claim = await FindClaimAsync(manager, $"CLM-TH-{DateTime.UtcNow.Year}-00001");

        // Priya Nair works in AU, so she cannot take a TH claim.
        var auOfficer = await AsUserAsync("officer.au@chubb-demo.com");
        var auProfile = await ReadAsync<UserDto>(await auOfficer.GetAsync("/api/auth/me"));

        var response = await manager.PostAsJsonAsync(
            $"/api/claims/{claim.Id}/assign",
            new { officerId = auProfile.Id });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }
}
