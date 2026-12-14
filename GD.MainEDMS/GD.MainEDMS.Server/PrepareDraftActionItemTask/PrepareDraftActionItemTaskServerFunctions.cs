using System;
using System.Collections.Generic;
using System.Linq;
using Sungero.Core;
using Sungero.CoreEntities;
using GD.MainEDMS.PrepareDraftActionItemTask;

namespace GD.MainEDMS.Server
{
  partial class PrepareDraftActionItemTaskFunctions
  {
    /// <summary>
    /// Получить тему по умолчанию для задания "Подготовка проекта поручения".
    /// </summary>
    /// <param name="task">Задача на исполнение поручения.</param>
    /// <returns>Тема для задания "Подготовка проекта поручения".</returns>
    [ExpressionElement("PrepareDraftActionItemAssignmentDefaultSubject", "")]
    public static string GetPrepareDraftActionItemAssignmentDefaultSubject(IPrepareDraftActionItemTask task)
    {
      var subject = task.DraftActionItemGroup.ActionItemExecutionTasks.Any() ?
        PrepareDraftActionItemTasks.Resources.FinalizeDraftOrderActionItem :
        PrepareDraftActionItemTasks.Resources.PrepareDraftOrder;
      return GD.MainSolution.PublicFunctions.ActionItemExecutionTask.GetActionItemExecutionSubjectGD(task.ParentActionItemTask, subject);
    }
    
    /// <summary>
    /// Синхронизировать вложения из родительской задачи на исполнение поручения в задачу на подготовку проекта поручения.
    /// </summary>
    /// <param name="parentActionItem">Родительская задача на исполнение поручения.</param>
    public virtual void SynchronizeAttachmentsToPrepareActionItemDraftTask(GD.MainSolution.IActionItemExecutionTask parentActionItem)
    {
      if (parentActionItem == null)
        return;
      
      _obj.MainDocumentGroup.All.Clear();
      var mainDocument = parentActionItem.DocumentsGroup.OfficialDocuments.FirstOrDefault();
      if (mainDocument != null)
        _obj.MainDocumentGroup.OfficialDocuments.Add(mainDocument);
      
      _obj.AddendumGroup.All.Clear();
      foreach (var addendum in parentActionItem.AddendaGroup.OfficialDocuments)
        _obj.AddendumGroup.OfficialDocuments.Add(addendum);
      
      _obj.OtherGroup.All.Clear();
      foreach (var otherDoc in parentActionItem.OtherGroup.All)
        _obj.OtherGroup.All.Add(otherDoc);
      
      _obj.CoverDocumentsGroup.All.Clear();
      foreach (var coverDoc in parentActionItem.CoverDocumentsGroup.OfficialDocuments)
        _obj.CoverDocumentsGroup.OfficialDocuments.Add(coverDoc);
      
      if (parentActionItem.DraftActionItemGD != null)
      {
        _obj.DraftActionItemGroup.ActionItemExecutionTasks.Clear();
        _obj.DraftActionItemGroup.ActionItemExecutionTasks.Add(parentActionItem.DraftActionItemGD);
      }
    }
  }
}