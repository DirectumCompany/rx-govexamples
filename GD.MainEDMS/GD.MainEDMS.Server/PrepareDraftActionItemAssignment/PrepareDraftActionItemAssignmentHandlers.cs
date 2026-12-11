using System;
using System.Collections.Generic;
using System.Linq;
using Sungero.Core;
using Sungero.CoreEntities;
using GD.MainEDMS.PrepareDraftActionItemAssignment;

namespace GD.MainEDMS
{
  partial class PrepareDraftActionItemAssignmentServerHandlers
  {

    public override void Created(Sungero.Domain.CreatedEventArgs e)
    {
      if (string.IsNullOrEmpty(_obj.Subject))
        _obj.Subject = _obj.Info.LocalizedName;
    }
  }

}