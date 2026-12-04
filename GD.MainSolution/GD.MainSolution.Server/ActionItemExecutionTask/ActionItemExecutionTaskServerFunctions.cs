using System;
using System.Collections.Generic;
using System.Linq;
using Sungero.Core;
using Sungero.CoreEntities;
using Sungero.Workflow;
using GD.MainSolution.ActionItemExecutionTask;

namespace GD.MainSolution.Server
{
  partial class ActionItemExecutionTaskFunctions
  {
    
    /// <summary>
    /// После выполнения ведущего задания на исполнение поручения заполнить в нем свойство "Выполнил" исполнителем задания.
    /// </summary>
    [Public, Remote]
    public override void SetCompletedByInParentAssignment()
    {
      var assignment = Sungero.RecordManagement.PublicFunctions.ActionItemExecutionTask.GetParentAssignment(_obj);
      if (assignment != null)
      {
        var currentUser = Users.Current;
        var performer = assignment.Performer;
        if (assignment.Status == Sungero.Workflow.Assignment.Status.Completed &&
            currentUser != null && currentUser.IsSystem == true && Equals(currentUser, assignment.CompletedBy))
        {
          Logger.DebugFormat("ActionItemExecutionAssignment(ID={0}) performer: {1}(ID={2}).", assignment.Id, performer.DisplayValue, performer.Id);
          Logger.DebugFormat("ActionItemExecutionAssignment(ID={0}) completed by {1}(ID={2}). Set CompletedBy to {3}(ID={4}).",
                             assignment.Id,
                             currentUser.DisplayValue, currentUser.Id,
                             performer.DisplayValue, performer.Id);
          assignment.CompletedBy = performer;
          assignment.Save();
        }
      }
    }
    
    /// <summary>
    /// Проверить возможность изменения поручения перед показом диалога корректировки.
    /// </summary>
    /// <returns>Текст ошибки или пустую строку, если ошибок нет.</returns>
    [Remote(IsPure = true)]
    public override string CheckActionItemEditBeforeDialog()
    {
      var checkResult = base.CheckActionItemEditBeforeDialog();
      if (checkResult == null)
      {
        // Найти все задания на рассмотрение проекта резолюции.
        var allReviewDraft = DocumentReviewAssignments.GetAll(x => Equals(x.Task, _obj));
        foreach (IDocumentReviewAssignment reviewDraft in allReviewDraft)
        {
          var lockInfo = Locks.GetLockInfo(reviewDraft);
          if (lockInfo.IsLocked)
            checkResult = GD.MainSolution.ActionItemExecutionTasks.Resources.DraftOrderIsBlockedFormat(lockInfo.OwnerName);

        }
      }
      return checkResult;
    }
    
    /// <summary>
    /// Вернуть помощника по задаче на исполнение поручения, который готовит проект резолюции.
    /// </summary>
    /// <param name="task">Задача на исполнение поручения.</param>
    /// <returns>Помощник.</returns>
    [ExpressionElement("AssistantPreparesActionItem", "")]
    public static Sungero.Company.IEmployee GetAssistantsWhoPrepareDraftResolution(IActionItemExecutionTask task)
    {
      return Sungero.Company.PublicFunctions.Employee.GetManagerAssistantsWhoPrepareDraftResolution(task.Assignee).Select(m => m.Assistant).FirstOrDefault();
    }
    
    /// <summary>
    /// Получить тему по умолчанию для задания "Рассмотрение проекта поручения".
    /// </summary>
    /// <param name="task">Задача на исполнение поручения.</param>
    /// <returns>Тема для задания "Рассмотрение проекта поручения".</returns>
    [ExpressionElement("DocumentReviewAssignmentDefaultSubject", "")]
    public static string GetDocumentReviewAssignmentDefaultSubject(IActionItemExecutionTask task)
    {
      return Sungero.RecordManagement.Shared.ActionItemExecutionTaskFunctions.GetActionItemExecutionSubject(task, ActionItemExecutionTasks.Resources.ReviewDraftActionItem);
    }
    
    /// <summary>
    /// Обработать перенаправление.
    /// </summary>
    /// <param name="actionItem">Поручение.</param>
    [Public]
    public virtual void TransferEndBlockActionForExecution(IActionItemExecutionTask actionItem)
    {
      var document = _obj.DocumentsGroup.OfficialDocuments.FirstOrDefault();
      if (CitizenRequests.Requests.Is(document))
      {
        // Синхронизировать пункты поручения в вопросы обращения.
        if (actionItem != null && GovernmentSolution.PublicFunctions.ActionItemExecutionTask.IsTransfer(actionItem))
        {
          CitizenRequests.PublicFunctions.Module.Remote.StartSynchronizeResolutionToRequest(CitizenRequests.Requests.As(document), actionItem);
          // Отправить задачу на отправку и регистрацию писем по перенаправлению.
          var coverLetterKind = Sungero.Docflow.PublicFunctions.DocumentKind.GetNativeDocumentKind(GD.CitizenRequests.PublicConstants.Module.CoveringLetterKind);
          var coverLetter = _obj.CoverDocumentsGroup.OfficialDocuments.Where(d => Equals(d.DocumentKind, coverLetterKind)).FirstOrDefault();
          var notificationKind = Sungero.Docflow.PublicFunctions.DocumentKind.GetNativeDocumentKind(GD.CitizenRequests.PublicConstants.Module.TransferNotificationKind);
          var notification = _obj.CoverDocumentsGroup.OfficialDocuments.Where(d => Equals(d.DocumentKind, notificationKind)).FirstOrDefault();
          CitizenRequests.PublicFunctions.Module.Remote.StartRegisterAndSendTransferDocument(CitizenRequests.Requests.As(document),
                                                                                             CitizenRequests.OutgoingRequestLetters.As(coverLetter),
                                                                                             CitizenRequests.OutgoingRequestLetters.As(notification), _obj);
        }
      }
    }
    /// <summary>
    /// Получить незавершенные подчиненные поручения по ведущему заданию.
    /// </summary>
    /// <param name="entity"> Поручение, для которого требуется получить незавершенные.</param>
    /// <returns>Список незавершенных подчиненных поручений.</returns>
    [Public, Remote(IsPure = true)]
    public static List<IActionItemExecutionTask> GetSubActionItemExecutions(IActionItemExecutionAssignment entity)
    {
      // TODO Котегов: есть бага платформы 19850.
      return ActionItemExecutionTasks.GetAll()
        .Where(t => entity != null && t.ParentAssignment == entity)
        .Where(t => t.ActionItemType == Sungero.RecordManagement.ActionItemExecutionTask.ActionItemType.Additional ||
               t.ActionItemType == Sungero.RecordManagement.ActionItemExecutionTask.ActionItemType.Main)
        .Where(t => t.Status.Value == Sungero.Workflow.Task.Status.InProcess)
        .ToList();
    }
    
    /// <summary>
    /// Переадресовать задание новому исполнителю и попытаться прекратить задание старому.
    /// </summary>
    /// <param name="assignment">Задание.</param>
    /// <param name="performer">Новый исполнитель.</param>
    /// <remarks>Если "старое задание" заблокировано, то будет выполнена только переадресация,
    /// а прекращение будет в рамках схемы подзадачи соисполнителю.</remarks>
    public override void ForwardAssignment(IAssignment assignment, IUser performer)
    {
      this.ForwardAssignmentGD(assignment, performer, null);
    }
    
    /// <summary>
    /// Переадресовать задание новому исполнителю и попытаться прекратить задание старому.
    /// </summary>
    /// <param name="assignment">Задание.</param>
    /// <param name="performer">Новый исполнитель.</param>
    /// <param name="deadline">Новый срок.</param>
    /// <remarks>Если "старое задание" заблокировано, то будет выполнена только переадресация,
    /// а прекращение будет в рамках схемы подзадачи соисполнителю.</remarks>
    public override void ForwardAssignment(IAssignment assignment, IUser performer, DateTime? deadline)
    {
      this.ForwardAssignmentGD(assignment, performer, deadline);
    }
    
    /// <summary>
    /// Переадресовать задание новому исполнителю и попытаться прекратить задание старому.
    /// Удалить проекты резолюции из заданий на подготовку и рассмотрение проекта резолюции.
    /// </summary>
    /// <param name="assignment">Задание исполнителю</param>
    /// <param name="performer">Исполнитель</param>
    /// <param name="deadline">Новый срок</param>
    public void ForwardAssignmentGD(IAssignment assignment, IUser performer, DateTime? deadline)
    {

      // Перенаправить поручение на нового исполнителя и зачитстиь область вложений "Проект резолюции".
      if (GD.MainSolution.ActionItemExecutionAssignments.Is(assignment))
      {
        _obj.DraftActionItemGD = null;
        _obj.WasCorrectionsGD = true;
        _obj.Save();
        
        // Найти задачи на подготовку проекта резолюции и удалить из областей вложений проект резолюции.
        var allPrepareDraft = GD.MainEDMS.PrepareDraftActionItemTasks.GetAll(x => Equals(x.ParentActionItemTask, assignment.Task));
        foreach (var prepareDraftTask in allPrepareDraft)
        {
          prepareDraftTask.DraftActionItemGroup.ActionItemExecutionTasks.Clear();
          prepareDraftTask.Save();
        }
        
        var assistant = GetSecretary(Sungero.Company.Employees.As(performer));
        var activePrepareDraftTask = allPrepareDraft.FirstOrDefault(x => x.Status == Sungero.Workflow.Task.Status.InProcess);
        if (activePrepareDraftTask != null)
        {
          activePrepareDraftTask.Abort();
          if (assistant != null)
            activePrepareDraftTask.Restart();
        }
        else if (assistant != null)
        {
          var newPrepareDraftTask = GD.MainEDMS.PrepareDraftActionItemTasks.CreateAsSubtask(_obj);
          newPrepareDraftTask.ParentActionItemTask = _obj;
          newPrepareDraftTask.Start();
        }
      }
      
      if (deadline != null)
        assignment.Forward(performer, deadline);
      else
        assignment.Forward(performer);
    }
    
    /// <summary>
    /// Выдать права на вложения поручения.
    /// </summary>
    /// <param name="attachmentGroup"> Группа вложения.</param>
    /// <param name="needGrantAccessRightsToPerformer"> Нужно ли выдать права исполнителю.</param>
    public virtual void GrantRightsToAttachmentsGD(List<Sungero.Domain.Shared.IEntity> attachmentGroup, bool needGrantRightToPerformer)
    {
      GrantAccessRightsToAttachments(attachmentGroup, needGrantRightToPerformer);
    }
    
    /// <summary>
    /// Отправить проект резолюции на исполнение.
    /// </summary>
    /// <param name="parentAssignment">Задание на рассмотрение.</param>
    [Remote, Public]
    public static void StartActionItemsFromDraft(Sungero.RecordManagement.IActionItemExecutionTask draftResolution, Sungero.Workflow.IAssignment parentAssignment)
    {
      if (draftResolution == null && PrepareDraftActionItemAssignments.Is(parentAssignment))
        draftResolution = PrepareDraftActionItemAssignments.As(parentAssignment).DraftActionItemGroup.ActionItemExecutionTasks.FirstOrDefault();
      
      if (draftResolution == null || draftResolution.Status != Sungero.Workflow.Task.Status.Draft)
        return;
      
      draftResolution.Save();
      ((Sungero.Domain.Shared.IExtendedEntity)draftResolution).Params[Sungero.RecordManagement.PublicConstants.ActionItemExecutionTask.CheckDeadline] = true;
      draftResolution.Start();
    }
    
    /// <summary>
    /// Проверка сроков исолнителя и соисполнителя перед стартом проекта поручения.
    /// </summary>
    [Public, Remote]
    public string CheckDeadlineInResolution()
    {
      if (Sungero.RecordManagement.PublicFunctions.ActionItemExecutionTask.CheckOverdueActionItemExecutionTask(_obj))
        return GD.MainSolution.ActionItemExecutionTasks.Resources.PerformerDeadlineLessThenTodayCorrectIt;
      else if ((_obj.CoAssignees.Any() && _obj.CoAssigneesDeadline != null &&
                ((_obj.CoAssigneesDeadline.Value.HasTime() && _obj.CoAssigneesDeadline < Calendar.Now) ||
                 (!_obj.CoAssigneesDeadline.Value.HasTime() && _obj.CoAssigneesDeadline < Calendar.Now.Date))) ||
               _obj.ActionItemParts.Any(x => x.CoAssigneesDeadline != null && ((x.CoAssigneesDeadline.Value.HasTime() &&  x.CoAssigneesDeadline < Calendar.Now) ||
                                                                               (!x.CoAssigneesDeadline.Value.HasTime() && x.CoAssigneesDeadline < Calendar.Now.Date))))
        return GD.MainSolution.ActionItemExecutionTasks.Resources.CoexecutorDeadlineLessThenTodayCorrectIt;
      return string.Empty;
    }
    
    public static Sungero.Company.IEmployee GetSecretary(Sungero.Company.IEmployee manager)
    {
      return Sungero.Company.PublicFunctions.Employee.GetManagerAssistantsWhoPrepareDraftResolution(manager).Select(m => m.Assistant).FirstOrDefault();
    }
    
    /// <summary>
    /// Прекратить задачи на подготовку проекта поручения, которые находятся в работе.
    /// </summary>
    public virtual void AbortPrepareActionItemTasks()
    {
      var prepareDraftActionItemTasks = GD.MainEDMS.PrepareDraftActionItemTasks.GetAll(x => Equals(x.ParentActionItemTask, _obj) && x.Status == GD.MainEDMS.PrepareDraftActionItemTask.Status.InProcess);
      foreach (var task in prepareDraftActionItemTasks)
        task.Abort();
    }
  }
}