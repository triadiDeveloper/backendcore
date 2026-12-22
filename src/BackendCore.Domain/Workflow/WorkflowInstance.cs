using System.Collections.ObjectModel;

namespace BackendCore.Domain.Workflow;

public enum ApprovalRule { All, Any, Quorum }
public enum WorkflowStatus { Pending, Approved, Rejected, Cancelled }
public enum BusinessExecutionStatus { NotEligible, Pending, Completed, Failed }
public sealed record ApprovalStage
{
    public string Name { get; }
    public ApprovalRule Rule { get; }
    public int RequiredApprovals { get; }
    public IReadOnlyList<Guid> Approvers { get; }
    public ApprovalStage(string name, ApprovalRule rule, IEnumerable<Guid> approvers, int quorum = 0)
    {
        Name = Common.DomainText.Required(name, 100, nameof(name));
        if (!Enum.IsDefined(rule)) throw new ArgumentException("Unknown approval rule.");
        var actors = approvers.ToArray();
        if (actors.Length is < 1 or > 100 || actors.Any(x => x == Guid.Empty) || actors.Distinct().Count() != actors.Length)
            throw new ArgumentException("Approvers must be distinct nonempty identifiers, maximum 100.");
        Rule = rule;
        RequiredApprovals = rule switch { ApprovalRule.All => actors.Length, ApprovalRule.Any => 1, _ => quorum };
        if (RequiredApprovals < 1 || RequiredApprovals > actors.Length) throw new ArgumentException("Invalid quorum.");
        Approvers = Array.AsReadOnly(actors);
    }
}

public sealed record WorkflowDefinition
{
    public Guid Id { get; }
    public int Version { get; }
    public IReadOnlyList<ApprovalStage> Stages { get; }
    public WorkflowDefinition(Guid id, int version, IEnumerable<ApprovalStage> stages)
    {
        if (id == Guid.Empty || version < 1) throw new ArgumentException("Published workflow identity and version required.");
        var selected = stages.ToArray();
        if (selected.Length is < 1 or > 20) throw new ArgumentException("Workflow must have 1 to 20 stages.");
        Id = id;
        Version = version;
        Stages = Array.AsReadOnly(selected);
    }
}

public sealed record ApprovalDecision(Guid ActionId, int Stage, Guid ActorId, bool Approved, DateTime OccurredDate);

public sealed class WorkflowInstance
{
    private readonly List<ApprovalDecision> decisions = [];
    public Guid Id { get; } = Guid.CreateVersion7();
    public Guid TenantId { get; }
    public Guid CompanyId { get; }
    public Guid SubmittedBy { get; }
    public WorkflowDefinition Definition { get; }
    public WorkflowStatus Status { get; private set; } = WorkflowStatus.Pending;
    public BusinessExecutionStatus ExecutionStatus { get; private set; } = BusinessExecutionStatus.NotEligible;
    public int CurrentStage { get; private set; }
    public ReadOnlyCollection<ApprovalDecision> History => decisions.AsReadOnly();

    public WorkflowInstance(Guid tenantId, Guid companyId, Guid submitter, WorkflowDefinition publishedDefinition)
    {
        if (tenantId == Guid.Empty || companyId == Guid.Empty || submitter == Guid.Empty)
            throw new ArgumentException("Tenant, company and submitter required.");
        if (publishedDefinition.Stages.Any(s => s.Approvers.Contains(submitter)))
            throw new InvalidOperationException("Submitter cannot approve their own request.");
        TenantId = tenantId;
        CompanyId = companyId;
        SubmittedBy = submitter;
        Definition = publishedDefinition;
    }

    public void Decide(Guid actionId, Guid actor, bool approve, DateTime businessTime)
    {
        if (businessTime.Kind != DateTimeKind.Unspecified || actionId == Guid.Empty || actor == Guid.Empty)
            throw new ArgumentException("Action, actor and explicit local business timestamp required.");
        if (Status != WorkflowStatus.Pending) throw new InvalidOperationException("Workflow is no longer pending.");
        if (actor == SubmittedBy || !Definition.Stages[CurrentStage].Approvers.Contains(actor))
            throw new UnauthorizedAccessException("Actor is not an eligible stage approver.");
        if (decisions.Any(d => d.ActionId == actionId || (d.Stage == CurrentStage && d.ActorId == actor)))
            throw new InvalidOperationException("Duplicate approval action.");
        var stage = Definition.Stages[CurrentStage];
        decisions.Add(new(actionId, CurrentStage, actor, approve, businessTime));
        var approvals = decisions.Count(d => d.Stage == CurrentStage && d.Approved);
        var rejections = decisions.Count(d => d.Stage == CurrentStage && !d.Approved);
        if (stage.Approvers.Count - rejections < stage.RequiredApprovals) { Status = WorkflowStatus.Rejected; return; }
        if (approvals < stage.RequiredApprovals) return;
        if (CurrentStage + 1 < Definition.Stages.Count) { CurrentStage++; return; }
        Status = WorkflowStatus.Approved;
        ExecutionStatus = BusinessExecutionStatus.Pending;
    }

    public void Cancel(Guid actor)
    {
        if (actor != SubmittedBy) throw new UnauthorizedAccessException("Only submitter may cancel through this command.");
        if (Status != WorkflowStatus.Pending) throw new InvalidOperationException("Only pending workflow may be cancelled.");
        Status = WorkflowStatus.Cancelled;
    }

    public void RecordBusinessExecution(bool succeeded)
    {
        if (Status != WorkflowStatus.Approved || ExecutionStatus != BusinessExecutionStatus.Pending)
            throw new InvalidOperationException("Business execution is not eligible.");
        ExecutionStatus = succeeded ? BusinessExecutionStatus.Completed : BusinessExecutionStatus.Failed;
    }
}
