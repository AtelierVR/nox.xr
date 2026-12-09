# Hand abduction simulation (fake controllers + HMD)

Validates the finger retargeting of `HandSkeletonPose.SkeletonDelta` without real hardware: a
synthetic hand (palm plane, index/pinky bases, finger flexion and abduction) plays the role of the
XR device, and the script compares two measures of the lateral angle.

- **new** = `asin(Dot(proximalBoneDirection, lateralAxis))`, the formula now used by the component.
- **old** = angle of the direction projected on the palm plane, the previous formula.
- **apply / applyNeg** = whether `Quaternion.AngleAxis(delta, palmNormal)` or its negation reproduces
  the skeleton angle on the avatar. The component must use the **negative** sign.

Expected result:

- `maxDeltaError` = 0 for every flexion 0..90 degrees and abduction -40..40 (the measure is untouched
  by flexion: this is why a folded finger stays aligned).
- `maxApplyNegError` = 0, `maxApplyError` = 2 x delta (proves the negation).
- the old measure is `NaN` at 90 degrees of flexion (projection collapses) and wrong elsewhere.

## Run

The editor must be running (the `nox` control server listens on `settings.control.port`, default
50000). PowerShell 5.1:

```powershell
$raw = [System.IO.File]::ReadAllText((Join-Path $env:APPDATA '.nox\config.json'))
$token = [regex]::Match($raw, '"_token"\s*:\s*"([^"]+)"').Groups[1].Value
$code = [System.IO.File]::ReadAllText('Packages\nox.xr\Tests~\Simulation\hand-abduction.body.cs.txt')
$req = @{ code = $code; usings = 'UnityEngine;System.Collections.Generic' } | ConvertTo-Json -Depth 3 -Compress
$h = @{ Authorization = "Bearer $token"; 'Content-Type' = 'application/json' }
$resp = Invoke-RestMethod -Uri 'http://localhost:50000/api/call/execute' -Method Post -Headers $h -Body $req -TimeoutSec 60
$outer = (([string]$resp).TrimStart([char]0xFEFF)) | ConvertFrom-Json
$outer.value.result.lines
```

Pitfalls:

- Read files with `[System.IO.File]::ReadAllText`, not `Get-Content`: on this shell `Get-Content`
  returns a `PSObject` (with `value`/`PSPath`), which the operator rejects for `code`.
- The HTTP answer is a JSON **string** starting with a BOM: cast to `[string]`, `TrimStart([char]0xFEFF)`,
  then `ConvertFrom-Json`. The snippet result is `$outer.value.result`.
- Use `Invoke-RestMethod`, not `Invoke-WebRequest` (the latter asks for `-UseBasicParsing`).
- `execute` runs on the editor main thread. In Play mode, do not trigger a recompile from it.
