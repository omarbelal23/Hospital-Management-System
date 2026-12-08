using Hospital.Infrastructure.Seeding;
using Xunit;

namespace Hospital.Tests;

public sealed class ForwardMigrationGuardTests
{
    private static readonly string[] AppliedBaseline =
    [
        "20260813091357_InitialCreate",
        "20260817110936_AddDoctorRelationShips",
        "20260817111304_MakeDoctorOptional",
        "20261101125228_Login",
        "20261121155408_AddPatientPortal",
        "20261121162314_ReleaseRejectedAppointmentSlots"
    ];

    private static readonly string[] Pending =
    [
        "20261130125236_AddPatientEmailVerification",
        "20261130151206_AddAdminManagement",
        "20261130155759_AddPatientClinicalProfile",
        "20261130160247_AddDoctorAvailability"
    ];

    [Fact]
    public void ReviewedMigrationState_AcceptsConfirmedProductionBaseline()
    {
        Assert.True(ForwardDatabaseMigrationHostedService.IsReviewedMigrationState(AppliedBaseline, Pending));
    }

    [Fact]
    public void ReviewedMigrationState_AllowsRecoveryAfterCommittedMigrationPrefix()
    {
        var applied = AppliedBaseline.Concat(Pending.Take(2)).ToArray();
        Assert.True(ForwardDatabaseMigrationHostedService.IsReviewedMigrationState(applied, Pending.Skip(2).ToArray()));
    }

    [Fact]
    public void ReviewedMigrationState_AcceptsCompletedHistoryForStaleMarkerCleanup()
    {
        Assert.True(ForwardDatabaseMigrationHostedService.IsReviewedMigrationState(AppliedBaseline.Concat(Pending).ToArray(), []));
    }

    [Fact]
    public void ReviewedMigrationState_RejectsFreshOrUnexpectedMigrationHistory()
    {
        Assert.False(ForwardDatabaseMigrationHostedService.IsReviewedMigrationState([], AppliedBaseline.Concat(Pending).ToArray()));
        Assert.False(ForwardDatabaseMigrationHostedService.IsReviewedMigrationState(AppliedBaseline, ["unreviewed"]));
        Assert.False(ForwardDatabaseMigrationHostedService.IsReviewedMigrationState([.. AppliedBaseline, "unreviewed"], Pending));
    }
}
