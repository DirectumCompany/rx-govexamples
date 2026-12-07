using System;
using System.Collections.Generic;
using System.Linq;
using Sungero.Core;
using Sungero.CoreEntities;
using Sungero.Workflow;

namespace GD.MainEDMS.Server.MainEDMSBlocks
{
  partial class PrepareDraftActionItemTaskBlockHandlers
  {
    public virtual void PrepareDraftActionItemTaskBlockStartTask(GD.MainEDMS.IPrepareDraftActionItemTask task)
    {
      task.ParentActionItemTask = _block.ParentActionItemTask;
    }
  }

}