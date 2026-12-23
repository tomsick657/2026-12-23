param(
    [string]$InputFile = (Join-Path $PSScriptRoot "Final_Project_Report.md"),
    [string]$HtmlOutput = (Join-Path $PSScriptRoot "Final_Project_Report.html"),
    [string]$DocxOutput = (Join-Path $PSScriptRoot "Final_Project_Report.docx"),
    [string]$CssFile = (Join-Path $PSScriptRoot "report_style.css")
)

$ErrorActionPreference = "Stop"

if (-not (Get-Command pandoc -ErrorAction SilentlyContinue)) {
    Write-Error "找不到 pandoc，請先安裝 pandoc (https://pandoc.org/installing.html) 後再執行。"
    exit 1
}

if (-not (Test-Path $InputFile)) {
    Write-Error "找不到來源報告檔：$InputFile"
    exit 1
}

$resourcePath = "$PSScriptRoot;$(Split-Path $PSScriptRoot -Parent)"

Push-Location $PSScriptRoot
try {
    Write-Host "[1/2] 正在轉換 HTML（含 A4 列印 CSS 樣式）..." -ForegroundColor Cyan
    $htmlArgs = @(
        $InputFile,
        "--from=gfm",
        "--to=html5",
        "--standalone",
        "--self-contained",
        "--resource-path=$resourcePath",
        "--toc",
        "--toc-depth=2",
        "--metadata=title:WPF 政府開放資料即時監測與分析系統 期末專題報告",
        "--css=$CssFile",
        "--output=$HtmlOutput"
    )
    & pandoc @htmlArgs
    if ($LASTEXITCODE -ne 0) {
        Write-Error "HTML 轉換失敗 (ExitCode=$LASTEXITCODE)"
        exit $LASTEXITCODE
    }
    Write-Host "    完成：$HtmlOutput ($((Get-Item $HtmlOutput).Length) bytes)" -ForegroundColor Green

    Write-Host "[2/2] 正在轉換 DOCX（Word 可編輯檔）..." -ForegroundColor Cyan
    $docxArgs = @(
        $InputFile,
        "--from=gfm",
        "--to=docx",
        "--toc",
        "--toc-depth=2",
        "--resource-path=$resourcePath",
        "--output=$DocxOutput"
    )
    & pandoc @docxArgs
    if ($LASTEXITCODE -ne 0) {
        Write-Error "DOCX 轉換失敗 (ExitCode=$LASTEXITCODE)"
        exit $LASTEXITCODE
    }
    Write-Host "    完成：$DocxOutput ($((Get-Item $DocxOutput).Length) bytes)" -ForegroundColor Green
}
finally {
    Pop-Location
}

Write-Host "`n轉檔成功！您可用瀏覽器開啟 Final_Project_Report.html 後 Ctrl+P 另存為 PDF，或以 Word 開啟 Final_Project_Report.docx 編修後匯出 PDF。" -ForegroundColor Yellow
