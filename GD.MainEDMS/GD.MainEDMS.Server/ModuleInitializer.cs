using System;
using System.Collections.Generic;
using System.Linq;
using Sungero.Core;
using Sungero.CoreEntities;
using Sungero.Domain.Initialization;

namespace GD.MainEDMS.Server
{
  public partial class ModuleInitializer
  {

    public override void Initializing(Sungero.Domain.ModuleInitializingEventArgs e)
    {
      GrantRightsOnTasks();
    }
    
    /// <summary>
    /// Выдать права всем пользователям на задачи.
    /// </summary>
    public static void GrantRightsOnTasks()
    {
      InitializationLogger.Debug("Init: Grant rights on tasks to all users.");
      
      MainEDMS.PrepareDraftActionItemTasks.AccessRights.Grant(Roles.AllUsers, DefaultAccessRightsTypes.Create);
      
      MainEDMS.PrepareDraftActionItemTasks.AccessRights.Save();
    }
  }
}
