using System;
using System.Collections.Generic;
using System.Linq;
using Sungero.Core;
using Sungero.CoreEntities;
using Sungero.Workflow;
using Sungero.Company;
using GD.MainSolution.ActionItemExecutionTask;

namespace GD.MainSolution.Server.ActionItemExecutionTaskBlocks
{
  partial class PrepareDraftActionItemBlockHandlers
  {

    public override void PrepareDraftActionItemBlockExecute()
    {
      base.PrepareDraftActionItemBlockExecute();
      
      if (_obj.DraftActionItemGD == null)
        _obj.DraftActionItemGD = Sungero.RecordManagement.PublicFunctions.Module.GetDraftActionItemForTask(_obj, _obj.Assignee, Sungero.RecordManagement.ActionItemPredictionInfo.TaskType.ActionItem);
    }
  }

  partial class AcceptWorkBySupervisorBlockHandlers
  {

    public override void AcceptWorkBySupervisorBlockEnd(System.Collections.Generic.IEnumerable<Sungero.RecordManagement.IActionItemSupervisorAssignment> createdAssignments)
    {
      base.AcceptWorkBySupervisorBlockEnd(createdAssignments);
      
      // Если контроллер отправил на доработку, а проект поручения уже не в состоянии "Черновик", то очищаем свойство с проектом поручения.
      var assignment = createdAssignments.OrderByDescending(a => a.Created).FirstOrDefault();
      if (assignment != null && assignment.Result == Sungero.RecordManagement.ActionItemSupervisorAssignment.Result.ForRework &&
          _obj.DraftActionItemGD != null && _obj.DraftActionItemGD.Status !=  Sungero.RecordManagement.ActionItemExecutionTask.Status.Draft)
      {
        _obj.DraftActionItemGD = null;
      }
    }
  }

  partial class ExecuteActionItemBlockHandlers
  {

    public override void ExecuteActionItemBlockCompleteAssignment(Sungero.RecordManagement.IActionItemExecutionAssignment assignment)
    {
      if (Functions.ActionItemExecutionTask.GetSecretary(Employees.As(assignment.Performer)) != null)
      {
        Logger.DebugFormat("ExecuteActionItemBlockCompleteAssignment with secretaries as task id {0}", _obj.Id.ToString());
        
        base.ExecuteActionItemBlockCompleteAssignment(assignment);
        
        if (assignment.Result == MainSolution.ActionItemExecutionAssignment.Result.Done)
        {
          var prepareDraftActionItemTasks = GD.MainEDMS.PrepareDraftActionItemTasks.GetAll(x => Equals(_obj, x.ParentActionItemTask) &&
                                                                                           x.Status == Sungero.Workflow.Task.Status.InProcess);
          foreach (var prepareDraftActionItemTask in prepareDraftActionItemTasks)
            prepareDraftActionItemTask.Abort();
        }
      }
      else
      {
        Logger.DebugFormat("ExecuteActionItemBlockCompleteAssignment without secretaries as task id {0}", _obj.Id.ToString());
        base.ExecuteActionItemBlockCompleteAssignment(assignment);
      }
    }

    public override void ExecuteActionItemBlockStartAssignment(Sungero.RecordManagement.IActionItemExecutionAssignment assignment)
    {
      if (Functions.ActionItemExecutionTask.GetSecretary(Employees.As(assignment.Performer)) != null)
      {
        ActionItemExecutionAssignments.As(assignment).HideAssignmentGD = true;
        assignment.IsRead = true;
      }
      
      base.ExecuteActionItemBlockStartAssignment(assignment);
    }
  }
}