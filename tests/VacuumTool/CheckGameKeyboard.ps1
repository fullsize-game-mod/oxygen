param([Parameter(Mandatory = $true)][string]$GameManagedPath)
$ErrorActionPreference = 'Stop'
$managedPath = [IO.Path]::GetFullPath($GameManagedPath)
Add-Type -TypeDefinition @'
using System;
using System.IO;
using System.Reflection;
public static class VacuumGameResolver {
    private static string root;
    public static void Enable(string path) { root = path; AppDomain.CurrentDomain.AssemblyResolve += Resolve; }
    public static void Disable() { AppDomain.CurrentDomain.AssemblyResolve -= Resolve; }
    private static Assembly Resolve(object sender, ResolveEventArgs args) {
        string name = new AssemblyName(args.Name).Name;
        if (name.EndsWith(".resources")) return null;
        string path = Path.Combine(root, name + ".dll");
        return File.Exists(path) ? Assembly.LoadFrom(path) : null;
    }
}
'@
[VacuumGameResolver]::Enable($managedPath)
try {
    $firstpass = [Reflection.Assembly]::LoadFrom((Join-Path $managedPath 'Assembly-CSharp-firstpass.dll'))
    $game = [Reflection.Assembly]::LoadFrom((Join-Path $managedPath 'Assembly-CSharp.dll'))
    $harmony = [Reflection.Assembly]::LoadFrom((Join-Path $managedPath '0Harmony.dll'))
    $mod = [Reflection.Assembly]::LoadFrom((Join-Path $PSScriptRoot '../../dist/FastVacuum/FastVacuum.dll'))
    $eventType = $firstpass.GetType('KButtonEvent', $true)
    $isAction = $eventType.GetMethod('IsAction')
    $actionType = $isAction.GetParameters()[0].ParameterType
    $sentinel = [Enum]::Parse($actionType, 'NumActions')
    $dig = [Enum]::Parse($actionType, 'Dig')
    $cancel = [Enum]::Parse($actionType, 'BuildingCancel')
    $keyboardEvent = [Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject($eventType)
    $flags = [bool[]]::new([int]$sentinel)
    $flags[[int]$dig] = $true
    $eventType.GetField('mIsAction', [Reflection.BindingFlags]'NonPublic,Instance').SetValue($keyboardEvent, $flags)
    $reproduced = $false
    try { $isAction.Invoke($keyboardEvent, @($sentinel)) | Out-Null }
    catch { $reproduced = $_.Exception.ToString().Contains('IndexOutOfRangeException') }
    if (!$reproduced) { throw 'Original game exception was not reproduced' }
    Write-Output 'PASS: reproduced the exact IsAction out-of-range exception with the installed game class.'

    $patchType = $mod.GetType('FastVacuum.UnboundToolKeyboardPatch', $true)
    $binding = [Reflection.BindingFlags]'NonPublic,Static'
    $matches = $patchType.GetMethod('MatchesAction', $binding)
    if ($matches.Invoke($null, @($keyboardEvent, $sentinel))) { throw 'Unbound action matched' }
    if (!$matches.Invoke($null, @($keyboardEvent, $dig))) { throw 'Valid action stopped matching' }
    if ($matches.Invoke($null, @($keyboardEvent, $cancel))) { throw 'Unpressed action matched' }
    $compare = $patchType.GetMethod('CompareBoundActions', $binding)
    if ($compare.Invoke($null, @($dig, $sentinel))) { throw 'Unbound key comparison matched' }
    Write-Output 'PASS: shipped DLL skips the invalid action and preserves valid actions with real game events.'

    $processor = $harmony.GetType('HarmonyLib.PatchProcessor', $true)
    $readInstructions = $processor.GetMethods() | Where-Object {
        $_.Name -eq 'GetOriginalInstructions' -and $_.GetParameters().Count -eq 2 -and !$_.GetParameters()[1].ParameterType.IsByRef
    } | Select-Object -First 1
    $onKeyDown = $game.GetType('ToolMenu', $true).GetMethod('OnKeyDown')
    $instructions = $readInstructions.Invoke($null, @($onKeyDown, $null))
    $actionChecks = @($instructions | Where-Object { $_.operand -eq $isAction }).Count
    $compareKeys = $firstpass.GetType('GameInputMapping', $true).GetMethod('CompareActionKeyCodes')
    $comparisons = @($instructions | Where-Object { $_.operand -eq $compareKeys }).Count
    if ($actionChecks -lt 1 -or $comparisons -lt 1) { throw 'Expected game keyboard call sites missing' }
    $transpiler = $patchType.GetMethod('Transpiler', $binding)
    $rewritten = @($transpiler.Invoke($null, [object[]]@(,$instructions)))
    $guardedChecks = @($rewritten | Where-Object { $_.operand -eq $matches }).Count
    $guardedComparisons = @($rewritten | Where-Object { $_.operand -eq $compare }).Count
    if ($guardedChecks -ne $actionChecks -or $guardedComparisons -ne $comparisons) { throw 'Incomplete game IL patch' }
    Write-Output "PASS: patched all $guardedChecks IsAction and $guardedComparisons key comparison calls in the real ToolMenu.OnKeyDown body."
} finally {
    [VacuumGameResolver]::Disable()
}
