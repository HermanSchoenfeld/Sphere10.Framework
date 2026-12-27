#requires -Version 7.2
<#
.SYNOPSIS
Builds the Visual Renderer tests and runs their explicitly selected browser regressions.
.DESCRIPTION
Runs the renderer's browser fixtures, such as the signature box, in an installed
browser without a window. They serve the renderer's pages through the browser's
routing, so no server starts. Supplies the browser and a screenshot folder to
NUnit through temporary runsettings, and keeps logs, screenshots and TRX results
outside the repository by default. Does not install or download browsers.
.EXAMPLE
./scripts/test-renderer-browser.ps1
.EXAMPLE
./scripts/test-renderer-browser.ps1 -framework net8.0 -browserExecutablePath 'C:\Program Files\Google\Chrome\Application\chrome.exe'
#>
[CmdletBinding()]
param(
	[string]$filter = 'FullyQualifiedName~SignaturePadBrowserTests',
	[ValidateSet('Debug', 'Release')]
	[string]$configuration = 'Release',
	[ValidateSet('net8.0', 'net9.0', 'net10.0', 'net11.0')]
	[string]$framework = 'net10.0',
	[string]$browserExecutablePath,
	[string]$outputDirectory = (Join-Path ([IO.Path]::GetTempPath()) ('Sphere10-RendererBrowser-' + [Guid]::NewGuid().ToString('N')))
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$repository = Split-Path -Parent $PSScriptRoot
$outputDirectory = [IO.Path]::GetFullPath($outputDirectory)
$artifactsDirectory = Join-Path $outputDirectory 'artifacts'
$resultsDirectory = Join-Path $outputDirectory 'results'
$screenshotDirectory = Join-Path $outputDirectory 'screenshots'
$testProject = Join-Path $repository 'tests/Sphere10.Framework.Web.VisualRenderer.Tests/Sphere10.Framework.Web.VisualRenderer.Tests.csproj'
$resultName = 'browser-' + [Guid]::NewGuid().ToString('N') + '.trx'

# Runs one build/test command and retains its complete diagnostic output.
function Invoke-Dotnet {
	param([string[]]$arguments, [string]$logName)
	$logPath = Join-Path $outputDirectory $logName
	& dotnet @arguments *> $logPath
	Get-Content -LiteralPath $logPath -Tail 15 | Write-Host
	if ($LASTEXITCODE -ne 0) {
		throw "dotnet $($arguments[0]) failed. See $logPath"
	}
}

# Prefer an existing Chrome or Edge; the fixtures look in the usual places themselves when none is named.
if ([string]::IsNullOrWhiteSpace($browserExecutablePath) -and $IsWindows) {
	$browserExecutablePath = @(
		[IO.Path]::Combine([Environment]::GetFolderPath('ProgramFiles'), 'Google/Chrome/Application/chrome.exe'),
		[IO.Path]::Combine([Environment]::GetFolderPath('ProgramFilesX86'), 'Microsoft/Edge/Application/msedge.exe'),
		[IO.Path]::Combine([Environment]::GetFolderPath('ProgramFiles'), 'Microsoft/Edge/Application/msedge.exe')
	) | Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } | Select-Object -First 1
}
if (-not [string]::IsNullOrWhiteSpace($browserExecutablePath)) {
	if (-not (Test-Path -LiteralPath $browserExecutablePath -PathType Leaf)) {
		throw "Browser executable does not exist: $browserExecutablePath"
	}
	$browserExecutablePath = (Get-Item -LiteralPath $browserExecutablePath).FullName
}
if ([string]::IsNullOrWhiteSpace($filter)) {
	throw 'A browser-test filter is required.'
}
$browserFilter = "($filter)&TestCategory=Browser"

[IO.Directory]::CreateDirectory($resultsDirectory) | Out-Null
[IO.Directory]::CreateDirectory($screenshotDirectory) | Out-Null
Write-Host "Browser regression output: $outputDirectory"
Invoke-Dotnet -arguments @('build', $testProject, '-c', $configuration, '-f', $framework, '-p:BuildRevision=0', '--artifacts-path', $artifactsDirectory) -logName 'build.log'

# Explicit selection runs the fixtures while keeping ordinary browser-free test runs opt-in.
$settings = [xml]'<RunSettings><NUnit><ExplicitMode>Strict</ExplicitMode></NUnit><TestRunParameters /></RunSettings>'
$parameters = $settings.SelectSingleNode('/RunSettings/TestRunParameters')
foreach ($entry in @{ BrowserExecutablePath = $browserExecutablePath; ScreenshotDirectory = $screenshotDirectory }.GetEnumerator()) {
	$parameter = $settings.CreateElement('Parameter')
	$parameter.SetAttribute('name', $entry.Key)
	$parameter.SetAttribute('value', [string]$entry.Value)
	$parameters.AppendChild($parameter) | Out-Null
}
$settingsPath = Join-Path $outputDirectory 'browser.runsettings'
$settings.Save($settingsPath)
Write-Host "Running $browserFilter"
Invoke-Dotnet -arguments @('test', $testProject, '-c', $configuration, '-f', $framework, '-p:BuildRevision=0', '--artifacts-path', $artifactsDirectory, '--no-build', '--no-restore', '--filter', $browserFilter, '--settings', $settingsPath, '--logger', "trx;LogFileName=$resultName", '--results-directory', $resultsDirectory) -logName 'tests.log'

# A successful CLI exit with cases skipped, which a machine without a browser gives, must not be reported as browser verification.
$report = [xml](Get-Content -LiteralPath (Join-Path $resultsDirectory $resultName) -Raw)
$counters = $report.SelectSingleNode('//*[local-name()="Counters"]')
if (-not $counters -or [int]$counters.GetAttribute('executed') -eq 0 -or [int]$counters.GetAttribute('passed') -ne [int]$counters.GetAttribute('total')) {
	throw "Not every selected browser test ran and passed. See $(Join-Path $resultsDirectory $resultName)."
}
Write-Host "Browser regressions completed: $($counters.GetAttribute('passed')) passed. Results: $resultsDirectory"
