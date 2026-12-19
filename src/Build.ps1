param([switch]$TestBuild)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $cs = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    $assets = @('app.js','index.html','style.css','qr.js','art.svg','mark.svg','inter.woff2','manrope.woff2','icon.png','licenses.txt')
    $resources = foreach($a in $assets) { "/resource:$a,$a" }
    $options = @('/out:Clipdock.exe')
    if ($TestBuild) { $options = @('/define:QA','/out:..\check\Preview.exe') }
    & $cs /nologo /target:winexe /codepage:65001 /optimize+ /win32icon:app.ico /platform:x64 /r:System.Web.Extensions.dll,System.Web.dll,System.IO.Compression.dll,System.IO.Compression.FileSystem.dll,System.Windows.Forms.dll,System.Drawing.dll,System.Security.dll @resources @options AssemblyInfo.cs Engine.cs Server.cs
    if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
} finally { Pop-Location }
