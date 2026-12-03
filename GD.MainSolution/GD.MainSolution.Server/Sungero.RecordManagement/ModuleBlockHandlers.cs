using System;
using System.Collections.Generic;
using System.Linq;
using Sungero.Core;
using Sungero.CoreEntities;
using Sungero.Workflow;

namespace GD.MainSolution.Module.RecordManagement.Server.RecordManagementBlocks
{
  partial class DocumentReviewBlockHandlers
  {

    public override void DocumentReviewBlockEnd(System.Collections.Generic.IEnumerable<Sungero.RecordManagement.IDocumentReviewAssignment> createdAssignments)
    {
      var prepareActionItemTask = GD.MainEDMS.PrepareDraftActionItemTasks.As(_obj);
      if (prepareActionItemTask != null)
      {
        var assignment = createdAssignments.OrderByDescending(a => a.Created).FirstOrDefault();
        // Если результат выполнения равен "Отправлено на исполнение" или "Утвердить проект резолюции".
        if (assignment.Result == GovernmentSolution.DocumentReviewAssignment.Result.DraftResApprove || assignment.Result == GovernmentSolution.DocumentReviewAssignment.Result.ActionItemsSent)
        {
          var actionItem = assignment.ResolutionGroup.ActionItemExecutionTasks.FirstOrDefault();
          MainSolution.Functions.ActionItemExecutionTask.TransferEndBlockActionForExecution(prepareActionItemTask.ParentActionItemTask,
                                                                                            MainSolution.ActionItemExecutionTasks.As(actionItem));
        }
      }
      base.DocumentReviewBlockEnd(createdAssignments);
    }

    public override void DocumentReviewBlockStartAssignment(Sungero.RecordManagement.IDocumentReviewAssignment assignment)
    {
      base.DocumentReviewBlockStartAssignment(assignment);
      var prepareActionItemTask = GD.MainEDMS.PrepareDraftActionItemTasks.As(_obj);
      if (prepareActionItemTask != null)
      {
        var executionAssignment =  ActionItemExecutionAssignments.GetAll().FirstOrDefault(j => Equals(j.Task, prepareActionItemTask.ParentActionItemTask) &&
                                                                                          j.Status == Sungero.Workflow.AssignmentBase.Status.InProcess &&
                                                                                          Equals(j.Performer, prepareActionItemTask.ParentActionItemTask.Assignee));
        if (executionAssignment != null)
          executionAssignment.HideAssignmentGD = true;

        if (assignment.ResolutionGroup.ActionItemExecutionTasks.Any())
          CitizenRequests.PublicFunctions.Module.AddDraftResolutionDocumentForExecution(assignment);
      }
    }

    public override void DocumentReviewBlockCompleteAssignment(Sungero.RecordManagement.IDocumentReviewAssignment assignment)
    {
      base.DocumentReviewBlockCompleteAssignment(assignment);
      var prepareActionItemTask = GD.MainEDMS.PrepareDraftActionItemTasks.As(_obj);
      if (prepareActionItemTask != null)
      {
        var executionAssignment =  ActionItemExecutionAssignments.GetAll().FirstOrDefault(j => Equals(j.Task, prepareActionItemTask.ParentActionItemTask) &&
                                                                                          j.Status == Sungero.Workflow.AssignmentBase.Status.InProcess &&
                                                                                          Equals(j.Performer, prepareActionItemTask.ParentActionItemTask.Assignee));
        if (executionAssignment != null)
        {
          if (assignment.Result == DocumentReviewAssignment.Result.Informed)
          {
            executionAssignment.Complete(MainSolution.ActionItemExecutionAssignment.Result.Done);
            executionAssignment.HideAssignmentGD = false;
          }
          
          if (assignment.Result == DocumentReviewAssignment.Result.DraftResApprove)
          {
            GD.MainSolution.PublicFunctions.ActionItemExecutionTask.Remote.StartActionItemsFromDraft(prepareActionItemTask.DraftActionItemGroup.ActionItemExecutionTasks.FirstOrDefault(), executionAssignment);
            executionAssignment.HideAssignmentGD = false;
          }
        }
      }
    }
  }
}