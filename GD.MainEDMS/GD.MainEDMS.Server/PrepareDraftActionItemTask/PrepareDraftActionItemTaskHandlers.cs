using System;
using System.Collections.Generic;
using System.Linq;
using Sungero.Core;
using Sungero.CoreEntities;
using GD.MainEDMS.PrepareDraftActionItemTask;

namespace GD.MainEDMS
{
  partial class PrepareDraftActionItemTaskServerHandlers
  {

    public override void Created(Sungero.Domain.CreatedEventArgs e)
    {
      _obj.Subject = _obj.Info.LocalizedName;
    }

    public override void BeforeStart(Sungero.Workflow.Server.BeforeStartEventArgs e)
    {
      Functions.PrepareDraftActionItemTask.SynchronizeAttachmentsToPrepareActionItemDraftTask(_obj, _obj.ParentActionItemTask);
    }
  }



}