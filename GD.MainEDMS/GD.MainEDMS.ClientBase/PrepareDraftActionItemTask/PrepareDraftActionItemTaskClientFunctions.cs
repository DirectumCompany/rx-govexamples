using System;
using System.Collections.Generic;
using System.Linq;
using Sungero.Core;
using Sungero.CoreEntities;
using GD.MainEDMS.PrepareDraftActionItemTask;
using System.Text;

namespace GD.MainEDMS.Client
{
  partial class PrepareDraftActionItemTaskFunctions
  {
    /// <summary>
    /// Создать диалог для формирования сопроводительных документов.
    /// </summary>
    /// <param name="task">Задача.</param>
    /// <param name="errorLetter">Ошибки для сопроводительного письма.</param>
    /// <param name="errorNotice">Ошибки для уведомления.</param>
    /// <param name="eventArgs">Аргумент обработчика вызова.</param>
    /// <returns>True, если диалог был, иначе false.</returns>
    public virtual GD.GovernmentSolution.Structures.RecordManagement.DocumentReviewTask.ICoverDocuments CreateTransferDocumentsForReview(string errorCoverLetter,
                                                                                                                                         string errorNotification,
                                                                                                                                         Sungero.Domain.Client.ExecuteActionArgs eventArgs)
    {
      var coverDocuments = GD.GovernmentSolution.Structures.RecordManagement.DocumentReviewTask.CoverDocuments.Create();
      coverDocuments.SuccessfullyChecked = false;
      // Сформировать текст диалога.
      var dialogText = new StringBuilder();
      if (!string.IsNullOrEmpty(errorCoverLetter))
        dialogText.AppendLine(errorCoverLetter);
      if (!string.IsNullOrEmpty(errorNotification))
        dialogText.AppendLine(errorNotification);
      dialogText.AppendLine(Environment.NewLine);
      dialogText.AppendLine(GD.CitizenRequests.Resources.GenerateCoverLetters);
      
      var dialog = Dialogs.CreateTaskDialog(GD.CitizenRequests.Resources.NecessaryToGenerateCoverLetters,
                                            dialogText.ToString(),
                                            MessageType.Question);
      var onReviewButton = dialog.Buttons.AddCustom(GD.CitizenRequests.Resources.GenerateTransferLetter);
      var cancelButton = dialog.Buttons.AddCancel();
      var result = dialog.Show();
      if (result == onReviewButton)
        return CreateUpdateCoverLetterAndTransferNotification(eventArgs,
                                                              !string.IsNullOrEmpty(errorCoverLetter),
                                                              !string.IsNullOrEmpty(errorNotification));
      
      return coverDocuments;
    }
    
    /// <summary>
    /// Сформировать сопроводительное письмо и уведомление о перенаправлении.
    /// </summary>
    /// <param name="eventArgs">Аргумент обработчика вызова.</param>
    /// <param name="needUpdateCoverLetter">Создать/обновить сопроводительное письмо.</param>
    /// <param name="needUpdateTransferNotification">Создать/обновить уведомление о перенаправлении.</param>
    /// <returns>Cтруктура с созданными/измененными документами.</returns>
    [Public]
    public virtual GD.GovernmentSolution.Structures.RecordManagement.DocumentReviewTask.ICoverDocuments CreateUpdateCoverLetterAndTransferNotification(Sungero.Domain.Client.ExecuteActionArgs eventArgs,
                                                                                                                                                       bool needUpdateCoverLetter,
                                                                                                                                                       bool needUpdateTransferNotification)
    {
      var coverDocuments = GD.GovernmentSolution.Structures.RecordManagement.DocumentReviewTask.CoverDocuments.Create();
      coverDocuments.SuccessfullyChecked = false;
      
      if (!needUpdateCoverLetter && !needUpdateTransferNotification)
        return coverDocuments;
      
      var request = CitizenRequests.Requests.As(_obj.MainDocumentGroup.OfficialDocuments.FirstOrDefault());
      var actionItemTasks = _obj.DraftActionItemGroup.ActionItemExecutionTasks;
      var resolution = actionItemTasks.Any() ? MainSolution.ActionItemExecutionTasks.As(actionItemTasks.FirstOrDefault()) :
        MainSolution.Module.CitizenRequests.PublicFunctions.Module.Remote.GetActualActionItemExecutionTask(_obj.ParentActionItemTask);
      var requestSetting = CitizenRequests.PublicFunctions.Module.Remote.GetSetting(request.BusinessUnit);
      
      var error = CitizenRequests.PublicFunctions.Module.CheckCreateTransferDocuments(request, resolution, requestSetting);
      if (!string.IsNullOrEmpty(error))
      {
        eventArgs.AddError(error);
        return coverDocuments;
      }
      
      if (needUpdateCoverLetter)
      {
        error = CitizenRequests.PublicFunctions.Module.CheckCreateCoverLetter(request, requestSetting.CoverLetterTemplate);
        if (!string.IsNullOrEmpty(error))
        {
          eventArgs.AddError(error);
          return coverDocuments;
        }
      }
      
      // Для анонимных обращений не нужно формировать уведомления.
      needUpdateTransferNotification = needUpdateTransferNotification && request.RequestType != CitizenRequests.Request.RequestType.Anonymous;
      if (needUpdateTransferNotification)
      {
        error = CitizenRequests.PublicFunctions.Module.CheckCreateNotification(request, requestSetting.TransferNotificationTemplate);
        if (!string.IsNullOrEmpty(error))
        {
          eventArgs.AddError(error);
          return coverDocuments;
        }
      }
      
      var isProblemCreatingCoverLetter = false;
      var isProblemCreatingNotification = false;
      var employee = Sungero.Company.Employees.As(resolution.Author);
      var documentTemplates = CitizenRequests.PublicFunctions.Module.GetCoverLetterAndTransferNotificationTemplates(employee, requestSetting);
      if (needUpdateCoverLetter)
      {
        var coveringLetterKind = Sungero.Docflow.PublicFunctions.DocumentKind.Remote.GetNativeDocumentKindRemote(CitizenRequests.PublicConstants.Module.CoveringLetterKind);
        var coverLetter = CitizenRequests.OutgoingRequestLetters.As(_obj.CoverDocumentsGroup.OfficialDocuments.Where(d => Equals(d.DocumentKind, coveringLetterKind)).FirstOrDefault());
        coverLetter = CitizenRequests.PublicFunctions.Module.Remote.CreateOrUpdateCoverLetter(resolution, coverLetter, documentTemplates.CoverLetterTemplate);
        if (coverLetter != null)
        {
          coverDocuments.CoverLetter = coverLetter;
          Dialogs.NotifyMessage(GD.CitizenRequests.Resources.TransferCoverLetterGeneratedSuccessfully);
        }
        isProblemCreatingCoverLetter = coverLetter == null;
      }
      
      if (needUpdateTransferNotification)
      {
        var notificationKind = Sungero.Docflow.PublicFunctions.DocumentKind.Remote.GetNativeDocumentKindRemote(CitizenRequests.PublicConstants.Module.TransferNotificationKind);
        var notification = CitizenRequests.OutgoingRequestLetters.As(_obj.CoverDocumentsGroup.OfficialDocuments.Where(d => Equals(d.DocumentKind, notificationKind)).FirstOrDefault());
        notification = CitizenRequests.PublicFunctions.Module.Remote.CreateOrUpdateTransferNotification(resolution, notification, documentTemplates.TransferNotificationTemplate);
        if (notification != null)
        {
          coverDocuments.CoverNotification = notification;
          Dialogs.NotifyMessage(GD.CitizenRequests.Resources.NotificationTransferSuccessfullyGenerated);
        }
        isProblemCreatingNotification = notification == null;
      }
      
      coverDocuments.SuccessfullyChecked = !isProblemCreatingCoverLetter && !isProblemCreatingNotification;
      return coverDocuments;
    }
    
    /// <summary>
    /// Сформировать сопроводительное письмо и уведомление о перенаправлении.
    /// </summary>
    /// <param name="eventArgs">Аргумент обработчика вызова.</param>
    /// <returns>Cтруктура с созданными/измененными документами.</returns>
    [Public]
    public virtual GD.GovernmentSolution.Structures.RecordManagement.DocumentReviewTask.ICoverDocuments CreateUpdateCoverLetterAndTransferNotification(Sungero.Domain.Client.ExecuteActionArgs eventArgs)
    {
      return CreateUpdateCoverLetterAndTransferNotification(eventArgs, true, true);
    }
    
    /// <summary>
    /// Проверить актуальность сопроводительного письма и уведомления.
    /// </summary>
    /// <param name="resolution">Задача на исполнение поручений.</param>
    /// <param name="eventArgs">Аргумент обработчика вызова.</param>
    /// <returns>Cтруктура с созданными/измененными документами.</returns>
    [Public]
    public virtual GD.GovernmentSolution.Structures.RecordManagement.DocumentReviewTask.ICoverDocuments CheckActualityLettersForExecution(GovernmentSolution.IActionItemExecutionTask resolution,
                                                                                                                                          Sungero.Domain.Client.ExecuteActionArgs eventArgs)
    {
      var coveringLetterKind = Sungero.Docflow.PublicFunctions.DocumentKind.Remote.GetNativeDocumentKindRemote(GD.CitizenRequests.PublicConstants.Module.CoveringLetterKind);
      var notificationKind = Sungero.Docflow.PublicFunctions.DocumentKind.Remote.GetNativeDocumentKindRemote(GD.CitizenRequests.PublicConstants.Module.TransferNotificationKind);
      
      var letter = CitizenRequests.OutgoingRequestLetters.As(_obj.CoverDocumentsGroup.OfficialDocuments.Where(d => Equals(d.DocumentKind, coveringLetterKind)).FirstOrDefault());
      var notification = CitizenRequests.OutgoingRequestLetters.As(_obj.CoverDocumentsGroup.OfficialDocuments.Where(d => Equals(d.DocumentKind, notificationKind)).FirstOrDefault());

      // Проверить актуальность сопроводительного письма.
      var errorCoverLetter = CitizenRequests.PublicFunctions.Module.CheckActualityCoverLetter(resolution, letter);
      // Проверить актуальность уведомления.
      var errorNotification = CitizenRequests.PublicFunctions.Module.CheckActualityNotification(resolution, notification);
      
      // Вызвать диалог.
      return !string.IsNullOrEmpty(errorCoverLetter) || !string.IsNullOrEmpty(errorNotification) ?
        CreateTransferDocumentsForReview(errorCoverLetter, errorNotification, eventArgs) :
        GD.GovernmentSolution.Structures.RecordManagement.DocumentReviewTask.CoverDocuments.Create(true, letter, notification);
    }
  }
}