using System.Text.Json;
using NeyeIhtiyacVar.Api.Domain;
using NeyeIhtiyacVar.Api.Infrastructure.Membership;

namespace NeyeIhtiyacVar.Api.Tests;

public sealed class MembershipWorkLimitTests
{
    [Theory]
    [InlineData("kobi", 5)]
    [InlineData("avantaj", 5)]
    [InlineData("profesyonel", null)]
    public void Missing_snapshot_or_work_limit_uses_plan_default(
        string code, int? expected)
    {
        Assert.Equal(expected,
            MembershipWorkLimitService.GetSnapshotLimit("{}", code));

        Assert.Equal(expected,
            MembershipWorkLimitService.GetSnapshotLimit(null, code));
    }

    [Theory]
    [InlineData("kobi", 3)]
    [InlineData("kobi", 5)]
    [InlineData("avantaj", 8)]
    [InlineData("profesyonel", 10)]
    [InlineData("kobi", null)]
    [InlineData("avantaj", null)]
    [InlineData("profesyonel", null)]
    public void Snapshot_limit_overrides_legacy_limit(
        string code, int? expected)
    {
        var snapshot = JsonSerializer.Serialize(
            new { WorkLimit = expected });

        Assert.Equal(expected,
            MembershipWorkLimitService.GetSnapshotLimit(snapshot, code));
    }

    [Theory]
    [InlineData("{\"WorkLimit\":0}")]
    [InlineData("{\"WorkLimit\":-1}")]
    [InlineData("{\"WorkLimit\":\"5\"}")]
    [InlineData("{\"WorkLimit\":2.5}")]
    [InlineData("{\"WorkLimit\":2147483648}")]
    [InlineData("{\"WorkLimit\":true}")]
    [InlineData("{")]
    [InlineData("[]")]
    [InlineData("null")]
    public void Invalid_snapshot_does_not_grant_unlimited_access(
        string snapshot)
    {
        Assert.Equal<int?>(0,
            MembershipWorkLimitService.GetSnapshotLimit(
                snapshot, "kobi"));
        Assert.Equal<int?>(0,
            MembershipWorkLimitService.GetSnapshotLimit(
                snapshot, "profesyonel"));
    }

    [Theory]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(10)]
    [InlineData(null)]
    public void Created_snapshot_preserves_purchased_limit(
        int? limit)
    {
        var plan = new MembershipPlan
        {
            Code = "kobi",
            Name = "KOBI",
            Description = "Test",
            ServiceLimit = 2,
            WorkLimit = limit
        };

        var snapshot =
            MembershipFeaturesSnapshotService.Create(plan);

        Assert.True(
            MembershipFeaturesSnapshotService.IsValid(snapshot));

        plan.WorkLimit = 99;

        Assert.Equal(limit,
            MembershipWorkLimitService.GetSnapshotLimit(
                snapshot, plan.Code));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("2.5")]
    [InlineData("\"5\"")]
    [InlineData("true")]
    [InlineData("2147483648")]
    public void Feature_snapshot_rejects_invalid_work_limit(
        string value)
    {
        var plan = new MembershipPlan
        {
            Code = "kobi",
            Name = "KOBI",
            Description = "Test",
            ServiceLimit = 2,
            WorkLimit = 5
        };

        var snapshot =
            MembershipFeaturesSnapshotService.Create(plan);

        var invalid = snapshot.Replace(
            "\"WorkLimit\":5",
            "\"WorkLimit\":" + value);

        Assert.NotEqual(snapshot, invalid);

        Assert.False(
            MembershipFeaturesSnapshotService.IsValid(invalid));
    }

    [Fact]
    public void Legacy_feature_snapshot_remains_valid()
    {
        var plan = new MembershipPlan
        {
            Code = "kobi",
            Name = "KOBI",
            Description = "Test",
            ServiceLimit = 2,
            WorkLimit = 5
        };

        var snapshot =
            MembershipFeaturesSnapshotService.Create(plan);

        var legacy = snapshot.Replace("\"WorkLimit\":5,", "");

        Assert.NotEqual(snapshot, legacy);

        Assert.True(
            MembershipFeaturesSnapshotService.IsValid(legacy));

        Assert.Equal<int?>(5,
            MembershipWorkLimitService.GetSnapshotLimit(
                legacy, plan.Code));
    }
}
