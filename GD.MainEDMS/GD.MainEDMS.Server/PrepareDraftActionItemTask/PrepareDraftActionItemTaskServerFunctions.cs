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
      var subject = task.DraftActionItemGroup.ActionItemExecutionTasks.FirstOrDefault() != null ?
        PrepareDraftActionItemTasks.Resources.FinalizeDraftOrderActionItem :
        PrepareDraftActionItemTasks.Resources.PrepareDraftOrder;
      return GD.MainSolution.PublicFunctions.ActionItemExecutionTask.GetActionItemExecutionSubjectGD(task.ParentActionItemTask, subject);
    }
  }
}