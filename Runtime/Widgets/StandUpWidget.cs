using Nox.CCK.XR;
using Nox.UI.Declarative;
using Nox.UI.Widgets;
using UnityEngine;

namespace Nox.XR.Runtime.Widgets {
public class StandUpWidget : IWidgetDocument {
public static string GetDefaultPath()
=> "stand_up";

public static IWidgetGenerator Generator()
=> new WidgetGenerator(_ => IsAvailable() ? new StandUpWidget() : null);

public string Path
=> GetDefaultPath();

public Vector2Int Size
=> Vector2Int.one;

public int Priority
=> 101;

public INode Root
=> UiWidgetCard.Action("icons/person.png", StandUp);

public static bool IsAvailable()
=> Client.ControllerAPI?.Current is IXRController;

public static void StandUp() {
if (Client.ControllerAPI?.Current is not IXRController controller)
return;

controller.ReCenterAndReHeight();
}
}
}
