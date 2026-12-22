using BackendCore.Domain.Workflow;

namespace BackendCore.Tests;

public sealed class WorkflowTests
{
    private static readonly DateTime BusinessTime = new(2026, 12, 21, 8, 0, 0);
    private static WorkflowInstance Create(params ApprovalStage[] stages) => new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
        new WorkflowDefinition(Guid.NewGuid(), 3, stages));

    [Fact]
    public void All_requires_each_approver_and_completion_is_not_business_success()
    {
        var a = Guid.NewGuid(); var b = Guid.NewGuid();
        var workflow = Create(new ApprovalStage("Review", ApprovalRule.All, [a, b]));
        workflow.Decide(Guid.NewGuid(), a, true, BusinessTime);
        Assert.Equal(WorkflowStatus.Pending, workflow.Status);
        workflow.Decide(Guid.NewGuid(), b, true, BusinessTime);
        Assert.Equal(WorkflowStatus.Approved, workflow.Status);
        Assert.Equal(BusinessExecutionStatus.Pending, workflow.ExecutionStatus);
        Assert.Equal(3, workflow.Definition.Version);
        workflow.RecordBusinessExecution(true);
        Assert.Equal(BusinessExecutionStatus.Completed, workflow.ExecutionStatus);
    }

    [Fact]
    public void Quorum_remains_pending_until_success_or_impossible_threshold()
    {
        var approvers = Enumerable.Range(0, 3).Select(_ => Guid.NewGuid()).ToArray();
        var workflow = Create(new ApprovalStage("Review", ApprovalRule.Quorum, approvers, 2));
        workflow.Decide(Guid.NewGuid(), approvers[0], false, BusinessTime);
        Assert.Equal(WorkflowStatus.Pending, workflow.Status);
        workflow.Decide(Guid.NewGuid(), approvers[1], false, BusinessTime);
        Assert.Equal(WorkflowStatus.Rejected, workflow.Status);
        Assert.Throws<InvalidOperationException>(() => workflow.RecordBusinessExecution(true));
    }

    [Fact]
    public void Sequential_stages_reject_future_approver_and_repeated_votes()
    {
        var a = Guid.NewGuid(); var b = Guid.NewGuid();
        var workflow = Create(new ApprovalStage("First", ApprovalRule.All, [a]), new ApprovalStage("Second", ApprovalRule.Any, [b]));
        Assert.Throws<UnauthorizedAccessException>(() => workflow.Decide(Guid.NewGuid(), b, true, BusinessTime));
        var action = Guid.NewGuid();
        workflow.Decide(action, a, true, BusinessTime);
        Assert.Equal(1, workflow.CurrentStage);
        Assert.Throws<InvalidOperationException>(() => workflow.Decide(action, b, true, BusinessTime));
        workflow.Decide(Guid.NewGuid(), b, true, BusinessTime);
        Assert.Equal(WorkflowStatus.Approved, workflow.Status);
    }

    [Fact]
    public void Submitter_cannot_be_an_approver()
    {
        var submitter = Guid.NewGuid();
        Assert.Throws<InvalidOperationException>(() => new WorkflowInstance(Guid.NewGuid(), Guid.NewGuid(), submitter,
            new WorkflowDefinition(Guid.NewGuid(), 1, [new ApprovalStage("Self", ApprovalRule.Any, [submitter])])));
    }

    [Fact]
    public void Definition_and_history_collections_are_not_mutable()
    {
        var approver = Guid.NewGuid();
        var actors = new[] { approver };
        var stage = new ApprovalStage("Review", ApprovalRule.Any, actors);
        actors[0] = Guid.NewGuid();
        Assert.Equal(approver, stage.Approvers[0]);
        var workflow = Create(stage);
        Assert.Throws<NotSupportedException>(() => ((IList<ApprovalDecision>)workflow.History).Add(new(Guid.NewGuid(), 0, approver, true, BusinessTime)));
    }
}
