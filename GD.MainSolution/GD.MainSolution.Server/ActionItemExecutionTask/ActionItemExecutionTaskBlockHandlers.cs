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
        // Переписка.
        _obj.Report = assignment.ActiveText;
        
        // Завершить задание на продление срока, если оно есть.
        var extendDeadlineTasks = Sungero.Docflow.DeadlineExtensionTasks.GetAll(j => Equals(j.ParentAssignment, assignment) &&
                                                                                j.Status == Sungero.Workflow.Task.Status.InProcess);
        foreach (var extendDeadlineTask in extendDeadlineTasks)
          extendDeadlineTask.Abort();
        
        // Завершить задание на продление срока, если оно есть.
        var newExtendDeadlineTasks = Sungero.Docflow.DeadlineExtensionTasks.GetAll(j => Equals(j.ParentAssignment, assignment) &&
                                                                                   j.Status == Sungero.Workflow.Task.Status.InProcess);
        foreach (var newExtendDeadlineTask in newExtendDeadlineTasks)
          newExtendDeadlineTask.Abort();
        
        // Завершить задание на запрос отчёта, если оно есть.
        var reportRequestTasks = Sungero.RecordManagement.StatusReportRequestTasks.GetAll(r => Equals(r.ParentTask, assignment.Task) &&
                                                                                          r.Status == Sungero.Workflow.Task.Status.InProcess);
        foreach (var reportRequestTask in reportRequestTasks)
          reportRequestTask.Abort();
        
        // Рекурсивно прекратить подзадачи.
        if (assignment.NeedAbortChildActionItems ?? false)
          MainSolution.Module.RecordManagement.PublicFunctions.Module.AbortSubtasksAndSendNoticesGD(_obj, assignment.Performer, ActionItemExecutionTasks.Resources.AutoAbortingReason);
        
        // Выдать права на вложенные документы.
        Functions.ActionItemExecutionTask.GrantRightsToAttachmentsGD(_obj, _obj.ResultGroup.All.ToList(), false);
        
        // Связать документы из группы "Результаты исполнения" с основным документом.
        var mainDocument = _obj.DocumentsGroup.OfficialDocuments.FirstOrDefault();
        if (mainDocument != null)
        {
          foreach (var document in _obj.ResultGroup.OfficialDocuments.Where(d => !Equals(d, mainDocument)))
          {
            document.Relations.AddFrom(Sungero.RecordManagement.Constants.Module.SimpleRelationRelationName, mainDocument);
            document.Save();
          }
        }
        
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