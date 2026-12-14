using Claims.Application.Common.Interfaces;
using Claims.Domain.Claims;
using Claims.Domain.Enums;
using Claims.Domain.Users;
using Claims.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Claims.Infrastructure.Seed;

/// <summary>
/// Idempotent demonstration data. All people, policies and incidents are fictional.
/// Claims are driven through the real domain methods, so seeded history is consistent
/// with the lifecycle rules and produces genuine outbox events.
/// </summary>
public static class DatabaseSeeder
{
    public const string DemoPassword = "Chubb@2026";

    public static async Task SeedAsync(
        ClaimsDbContext db,
        IPasswordHasher hasher,
        IDateTimeProvider clock,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        if (await db.Users.AnyAsync(cancellationToken))
        {
            logger.LogInformation("Seed data already present. Skipping.");
            return;
        }

        var now = clock.UtcNow;
        var hash = hasher.Hash(DemoPassword);

        var alice = User.Create("claimant.au@chubb-demo.com", hash, "Alice Tan", UserRole.Claimant, MarketCode.AU, now);
        var marcus = User.Create("claimant.sg@chubb-demo.com", hash, "Marcus Lee", UserRole.Claimant, MarketCode.SG, now);
        var sophia = User.Create("claimant.hk@chubb-demo.com", hash, "Sophia Wong", UserRole.Claimant, MarketCode.HK, now);
        var daniel = User.Create("claimant.my@chubb-demo.com", hash, "Daniel Lim", UserRole.Claimant, MarketCode.MY, now);
        var niran = User.Create("claimant.th@chubb-demo.com", hash, "Niran Chai", UserRole.Claimant, MarketCode.TH, now);
        var rina = User.Create("claimant.id@chubb-demo.com", hash, "Rina Putri", UserRole.Claimant, MarketCode.ID, now);

        var priya = User.Create("officer.au@chubb-demo.com", hash, "Priya Nair", UserRole.ClaimsOfficer, MarketCode.AU, now);
        var weiLing = User.Create("officer.sg@chubb-demo.com", hash, "Wei Ling Tan", UserRole.ClaimsOfficer, MarketCode.SG, now);
        var kenji = User.Create("officer.hk@chubb-demo.com", hash, "Kenji Ito", UserRole.ClaimsOfficer, MarketCode.HK, now);
        var ahmad = User.Create("officer.my@chubb-demo.com", hash, "Ahmad Rahman", UserRole.ClaimsOfficer, MarketCode.MY, now);
        var somchai = User.Create("officer.th@chubb-demo.com", hash, "Somchai Preecha", UserRole.ClaimsOfficer, MarketCode.TH, now);
        var budi = User.Create("officer.id@chubb-demo.com", hash, "Budi Santoso", UserRole.ClaimsOfficer, MarketCode.ID, now);
        var grace = User.Create("manager.apac@chubb-demo.com", hash, "Grace Lim", UserRole.Manager, null, now);

        db.Users.AddRange(alice, marcus, sophia, daniel, niran, rina, priya, weiLing, kenji, ahmad, somchai, budi, grace);

        var claims = new List<Claim>();
        var year = now.Year;

        Claim NewClaim(
            string number,
            User claimant,
            ClaimType type,
            decimal estimatedLoss,
            string description,
            string location,
            int daysAgo)
        {
            var created = now.AddDays(-daysAgo);
            var claim = Claim.Create(
                number,
                claimant.Id,
                claimant.Market!.Value,
                type,
                created.AddDays(-2),
                created,
                description,
                location,
                estimatedLoss);
            claims.Add(claim);
            return claim;
        }

        // 1. Submitted, unassigned (AU motor).
        NewClaim(
            $"CLM-AU-{year}-00001", alice, ClaimType.Motor, 8500m,
            "Rear bumper and tail-light damaged in a low-speed collision in a shopping centre car park.",
            "Chatswood Chase car park, Sydney NSW", 1);

        // 2. Settled (AU motor).
        var settledAu = NewClaim(
            $"CLM-AU-{year}-00002", alice, ClaimType.Motor, 12000m,
            "Front-end collision at a roundabout. Bonnet, grille and headlamp assemblies are damaged.",
            "Pacific Highway, North Sydney NSW", 45);
        var t2 = now.AddDays(-45);
        settledAu.Assign(priya.Id, priya.Id, t2.AddHours(6));
        settledAu.RequestInformation(priya.Id, "Please upload the police incident report and two photos of the damaged bonnet.", t2.AddDays(1));
        settledAu.RespondToInformation(settledAu.InformationRequests.First().Id, alice.Id, "Police report and photos uploaded as requested.", t2.AddDays(2));
        settledAu.RecordAssessment(priya.Id, "Panel damage consistent with the described collision. Repair quote from approved panel shop received.", 10900m, AssessmentRecommendation.Approve, "Quote within market rates.", t2.AddDays(3));
        settledAu.RecordDecision(priya.Id, DecisionType.Approved, 11000m, "Repair cost approved in line with the independent quote.", t2.AddDays(4));
        settledAu.Settle(priya.Id, 11000m, t2.AddDays(5), "Paid to approved repairer.", t2.AddDays(5));

        // 3. Under review, assigned (AU property).
        var underReviewAu = NewClaim(
            $"CLM-AU-{year}-00003", alice, ClaimType.Property, 42000m,
            "Storm water entered the ground floor during heavy rain and damaged timber flooring and cabinetry.",
            "Riverside Avenue, Brisbane QLD", 3);
        underReviewAu.Assign(priya.Id, priya.Id, now.AddDays(-3).AddHours(8));

        // 4. Awaiting information (SG motor).
        var awaitingSg = NewClaim(
            $"CLM-SG-{year}-00001", marcus, ClaimType.Motor, 15000m,
            "Rear-ended by a taxi on the expressway. Boot lid and rear panel are damaged.",
            "Ayer Rajah Expressway, Singapore", 6);
        awaitingSg.Assign(weiLing.Id, weiLing.Id, now.AddDays(-6).AddHours(5));
        awaitingSg.RequestInformation(weiLing.Id, "Please provide the other driver's insurance details and a photo of the vehicle damage.", now.AddDays(-5));

        // 5. In assessment (SG property).
        var assessingSg = NewClaim(
            $"CLM-SG-{year}-00002", marcus, ClaimType.Property, 68000m,
            "Water leak from the unit above damaged the ceiling, walls and built-in wardrobe.",
            "Tampines Street 42, Singapore", 10);
        assessingSg.Assign(weiLing.Id, weiLing.Id, now.AddDays(-9));
        assessingSg.RecordAssessment(weiLing.Id, "Loss adjuster confirms ceiling and wardrobe damage. Drying works completed, reinstatement quote received.", 60000m, AssessmentRecommendation.Approve, "Awaiting final decision on betterment.", now.AddDays(-4));

        // 6. Submitted, unassigned (SG motor).
        NewClaim(
            $"CLM-SG-{year}-00003", marcus, ClaimType.Motor, 5000m,
            "Windscreen cracked by road debris while driving on the Pan-Island Expressway.",
            "Pan-Island Expressway, Singapore", 2);

        // 7. Submitted, unassigned (HK motor).
        NewClaim(
            $"CLM-HK-{year}-00001", sophia, ClaimType.Motor, 9500m,
            "Side mirror and driver door scratched while parked in a public car park.",
            "Quarry Bay, Hong Kong", 4);

        // 8. Approved, awaiting settlement (HK property).
        var approvedHk = NewClaim(
            $"CLM-HK-{year}-00002", sophia, ClaimType.Property, 55000m,
            "Typhoon damage to the balcony glazing and outdoor furniture.",
            "Repulse Bay, Hong Kong", 20);
        var t8 = now.AddDays(-20);
        approvedHk.Assign(kenji.Id, kenji.Id, t8.AddHours(4));
        approvedHk.RecordAssessment(kenji.Id, "Glazing replaced by emergency contractor. Damage consistent with the typhoon warning period.", 48000m, AssessmentRecommendation.Approve, "Emergency works invoice attached.", t8.AddDays(2));
        approvedHk.RecordDecision(kenji.Id, DecisionType.Approved, 48000m, "Approved for the emergency glazing replacement.", t8.AddDays(4));

        // 9. Rejected (MY motor).
        var rejectedMy = NewClaim(
            $"CLM-MY-{year}-00001", daniel, ClaimType.Motor, 22000m,
            "Engine damage reported after driving through flood water on a service road.",
            "Jalan Klang Lama, Kuala Lumpur", 30);
        var t9 = now.AddDays(-30);
        rejectedMy.Assign(ahmad.Id, ahmad.Id, t9.AddHours(6));
        rejectedMy.RecordAssessment(ahmad.Id, "Workshop inspection found pre-existing engine corrosion and no water ingress evidence.", 0m, AssessmentRecommendation.Reject, "Independent inspection contradicts the reported cause.", t9.AddDays(3));
        rejectedMy.RecordDecision(ahmad.Id, DecisionType.Rejected, null, "Damage is pre-existing and not caused by the reported incident.", t9.AddDays(5));

        // 10. Settled (MY property).
        var settledMy = NewClaim(
            $"CLM-MY-{year}-00002", daniel, ClaimType.Property, 33000m,
            "Kitchen fire damaged cabinets, ceiling and wiring. Fire brigade report available.",
            "Subang Jaya, Selangor", 60);
        var t10 = now.AddDays(-60);
        settledMy.Assign(ahmad.Id, ahmad.Id, t10.AddHours(5));
        settledMy.RequestInformation(ahmad.Id, "Please provide the fire brigade report and the repair quotation from your contractor.", t10.AddDays(1));
        settledMy.RespondToInformation(settledMy.InformationRequests.First().Id, daniel.Id, "Both documents are uploaded. The contractor quote is for 29,500 ringgit.", t10.AddDays(2));
        settledMy.RecordAssessment(ahmad.Id, "Fire damage verified against the brigade report. Repair quote is reasonable for the affected area.", 29500m, AssessmentRecommendation.Approve, "Recommend settlement at the quoted amount.", t10.AddDays(3));
        settledMy.RecordDecision(ahmad.Id, DecisionType.Approved, 30000m, "Approved up to 30,000 ringgit, settlement at the verified quote.", t10.AddDays(4));
        settledMy.Settle(ahmad.Id, 29500m, t10.AddDays(5), "Settled with the policyholder's contractor.", t10.AddDays(5));

        // 11. Submitted, unassigned (TH motor).
        NewClaim(
            $"CLM-TH-{year}-00001", niran, ClaimType.Motor, 7000m,
            "Motorbike knocked over in a car park. Fuel tank dented and mirror broken.",
            "Sukhumvit Road, Bangkok", 5);

        // 12. Under review, assigned (TH property).
        var underReviewTh = NewClaim(
            $"CLM-TH-{year}-00002", niran, ClaimType.Property, 28000m,
            "Ceiling collapsed in the living room after heavy rain. Furniture and electrical items damaged.",
            "Lat Phrao, Bangkok", 7);
        underReviewTh.Assign(somchai.Id, somchai.Id, now.AddDays(-7).AddHours(10));

        // 13. In assessment (ID motor).
        var assessingId = NewClaim(
            $"CLM-ID-{year}-00001", rina, ClaimType.Motor, 19000m,
            "Collision with a delivery truck at a junction. Front bumper and radiator damaged.",
            "Jalan Sudirman, Jakarta", 12);
        assessingId.Assign(budi.Id, budi.Id, now.AddDays(-11));
        assessingId.RecordAssessment(budi.Id, "Surveyor confirms bumper and radiator damage. Repair estimate from authorised workshop received.", 17500m, AssessmentRecommendation.Approve, "Repair estimate consistent with survey.", now.AddDays(-6));

        // 14. Awaiting information (ID property).
        var awaitingId = NewClaim(
            $"CLM-ID-{year}-00002", rina, ClaimType.Property, 26000m,
            "Flooding during monsoon season damaged flooring and lower wall panels.",
            "Bekasi, West Java", 9);
        awaitingId.Assign(budi.Id, budi.Id, now.AddDays(-9).AddHours(8));
        awaitingId.RequestInformation(budi.Id, "Please upload photos of the flood line on the walls and the contractor's repair estimate.", now.AddDays(-8));

        db.Claims.AddRange(claims);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Seeded {Users} users and {Claims} claims across six markets.",
            db.Users.Local.Count,
            claims.Count);
    }
}
