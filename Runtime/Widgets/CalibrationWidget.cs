using Nox.CCK.XR;
using Nox.UI.Declarative;
using Nox.UI.Widgets;
using Nox.XR.Runtime.Tracking;
using UnityEngine;

namespace Nox.XR.Runtime.Widgets {
public class CalibrationWidget : IWidgetDocument {
public static string GetDefaultPath()
=> "full_body_calibration";

public static IWidgetGenerator Generator()
=> new WidgetGenerator(_ => IsAvailable() ? new CalibrationWidget() : null);

public string Path
=> GetDefaultPath();

public Vector2Int Size
=> Vector2Int.one;

public int Priority
=> 102;

public INode Root
=> UiWidgetCard.Action("icons/fbt.png", OnClick);

public static bool IsAvailable()
=> Client.ControllerAPI?.Current is IXRController
   && CalibrationManager.TrackerCount > 0;

private static void OnClick() {
var calibration = CalibrationManager.Instance;

if (calibration == null)
return;

if (calibration.IsCalibrating)
calibration.ConfirmCalibration();
else
calibration.StartCalibration();
}
}
}
