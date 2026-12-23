<div class="cover-box">

<p style="font-size:12pt; color:#475569; margin-bottom:4px;">【請填入學校名稱／系所名稱】</p>
<p style="font-size:11pt; color:#64748b; margin-top:0;">【請填入課程名稱，例如：視窗程式設計 / WPF 桌面應用開發期末專題】</p>

<h1>台灣環境開放資料即時監測與分析系統</h1>
<p style="font-size:13pt; color:#1976d2; font-weight:600; margin-top:4px;">Taiwan Environmental Open Data Real-Time Monitoring &amp; Analysis System (v2.2)</p>
<p style="font-size:10.5pt; color:#334155;">基於 <code>chendh/2026_WpfApp6 (ver2)</code> 之 MVVM 重構、跨資料集整合、離線向量地圖、智慧統計與 <b>Liquid Glass 液態玻璃動態視覺</b>系統</p>

<div class="cover-meta">

| 基本資料欄位 | 填寫內容（繳交前請確認占位欄位） |
| :--- | :--- |
| **專題名稱** | WPF 政府開放資料即時監測與分析系統（AQI × 紫外線 UVI × 歷史小時趨勢） |
| **基準專案連結** | [https://github.com/chendh/2026_WpfApp6/tree/ver2](https://github.com/chendh/2026_WpfApp6/tree/ver2) |
| **課程／學期** | 【請填入課程名稱與學期，例如：115 學年度第 1 學期】 |
| **指導教師** | 【請填入指導教師姓名】 |
| **組別編號** | 【請填入組別，例如：第 X 組】 |
| **組員名單（學號／姓名）** | 【請填入組員 1：學號 姓名】<br>【請填入組員 2：學號 姓名（若個人專題可刪除）】 |
| **報告日期** | 2026 年 12 月 23 日（請依實際繳交日期調整） |
| **開發環境** | Windows 10/11、Visual Studio 2022（17.14）、.NET SDK 9.0.311、目標框架 `net8.0-windows` |
| **建置版本** | `v2.2.0`（Release / Any CPU） |
| **主要資料來源** | 環境部環境資料開放平臺（`data.moenv.gov.tw` / `data.gov.tw`）OGDL-Taiwan-1.0 |
| **截圖狀態聲明** | 正文 `[圖 1]`～`[圖 10]` 實機截圖已全數填入（`screenshots/fig01.png`～`fig10.png`，原檔保留於 `照片/`，2026/12/23 實機拍攝），另含 4 張系統架構／流程圖（`diagrams/`） |

</div>
</div>

---

# 摘要（Abstract / Executive Summary）

## 中文摘要

本專題以 GitHub 公開基準專案 `chendh/2026_WpfApp6`（`ver2` 分支，AQI 空氣品質監測）為起點，針對其單一資料來源、Code-Behind 耦合度高、缺乏篩選排序與資料匯出能力、以及未妥善處理環境部 API 配額超限回應等限制，進行全面性的架構重構與功能擴充，打造一套具工程級可維護性的 **「台灣環境開放資料即時監測與分析系統 v2.1」**。

在資料來源層面，本系統除承襲核心之 **即時空氣品質指標（`aqx_p_432`，涵蓋全臺 22 縣市 84 座監測站）** 外，另整合 **即時紫外線監測資料（`uv_s_01`，去重後涵蓋 21 縣市 31 座最新測站）** 與 **空氣品質指標小時歷史趨勢（`aqx_p_488`，支援跨時段走勢與本機 72 小時快照）**，並設計「測站精確比對 → 縣市平均回退」之跨資料集關聯演算法，同時產出縣市綜合比較彙總視圖。為提升系統韌性，本系統實作非同步 `HttpClient` 介接、指數退避重試（Exponential Backoff）、**HTTP 200 配額超限純文字偵測** 以及「即時 API → 本機快取 → 內建離線快照 → 手動載入 JSON」四層降級機制。

在軟體架構與第三方元件面，本系統由原單檔 Code-Behind 徹底重構為標準 **MVVM 分層架構**（`Models` / `Services` / `ViewModels` / `Views` / `Converters`），採用 Microsoft 官方 `CommunityToolkit.Mvvm 8.4.0`（MIT），並將未維護之舊版 `LiveCharts.Wpf 0.9.7` 升級為 **`LiveChartsCore.SkiaSharpView.WPF 2.0.5`（MIT）**，解決 SkiaSharp 中文字型顯示亂碼問題，支援互動式 Tooltip、X 軸縮放、AQI/UVI 官方等級動態分色、警示閾值虛線（`RectangularSection`）與**分級比例圓餅圖（`PieChart`）**。針對部分資料存檔需求，本系統整合 **`ClosedXML 0.105.0`（MIT）** 實作雙工作表 Excel（`.xlsx`）匯出，同時提供 **UTF-8 BOM CSV**（防止 Microsoft Excel 中文亂碼）與含 Metadata 摘要之縮排 **JSON**，並支援勾選部分資料列、自訂欄位、檔名時間戳與覆寫確認。

在 v2.1 進階功能擴充中，本系統進一步新增三大分析與個人化模組：（1）免外部圖磚、離線可用之 **互動式台灣測站地理分佈圖（`TaiwanMapControl`）**，將 WGS84 經緯度等比例投影繪製台灣本島與澎湖／金門／馬祖輪廓，標示官方等級氣泡、紅圈超標外環與關注星標；（2）**關注測站釘選（`★`）** 與 **超標警示事件日誌（`JsonAlertLogService`）**，支援跨啟動持久化、自動去重（上限 500 筆）與獨立 CSV 匯出；（3）**描述性統計分析引擎（`StatisticsService`：平均／中位數／標準差／P90／缺失率）** 與 **智慧健康防護建議引擎（`HealthAdvisoryService`）**。

在 v2.2 視覺引擎升級中，本系統進一步實作 **「液態玻璃（Liquid Glass）」四層光學架構**（Windows 11 DWM Acrylic/圓角 Backdrop、獨立 `BitmapCache` 柔焦極光動態底圖＋程式合成微噪點貼圖、1px 亮邊漸層磨砂容器＋滑鼠光暈追蹤與 Shimmer 高光掃過、以及高對比保護區與一鍵「省電模式」開關），在呈現現代感動態景深的同時確保表格與圖表 100% 銳利清晰。

經完整建置與 **xUnit 單元測試套件（59 / 59 項通過，通過率 100%）** 驗證，所有核心、分析與視覺模組均通過自動化驗證，達成零編譯錯誤、零專案程式碼警告與高可靠性目標。

## Executive Summary (English)

This project extends and refactors the baseline WPF application `chendh/2026_WpfApp6` (`ver2`) into the **Taiwan Environmental Open Data Real-Time Monitoring & Analysis System (v2.1)**. Built on `.NET 8.0 (net8.0-windows)` with strict **MVVM separation** (`CommunityToolkit.Mvvm 8.4.0`), the system integrates three official Taiwan Ministry of Environment (MOENV) open datasets via `data.moenv.gov.tw`: Real-time AQI (`aqx_p_432`), Real-time UV Index (`uv_s_01`), and Hourly Historical AQI (`aqx_p_488`), enriched with cross-dataset station/county joining, DMS-to-decimal coordinate conversion, and missing-value cleaning.

Key engineering upgrades include replacing legacy `LiveCharts.Wpf 0.9.7` with **`LiveChartsCore.SkiaSharpView.WPF 2.0.5`** (with explicit CJK `SKTypeface` initialization, EPA color-coded bars, interactive tooltips, zoom, threshold lines, and level distribution **`PieChart`**), implementing a **4-tier fault-tolerant data pipeline** capable of detecting MOENV's HTTP 200 plain-text quota error, and delivering **selective data export** to UTF-8 BOM CSV, unescaped UTF-8 JSON with metadata, and formatted dual-sheet Excel (`.xlsx` via **`ClosedXML 0.105.0`**). In **v2.1**, the system adds an offline vector **Taiwan Station Geo-Map (`TaiwanMapControl`)**, persistent **Favorite Stations (`★`) & Alert Event Log (`alert_log.json`, max 500 deduplicated entries, CSV export)**, **descriptive statistics** (Mean, Median, StdDev, P90, missing rate), and an automated **Health Advisory Engine**. All **56 / 56** xUnit unit tests pass cleanly with zero build errors.

---

# 第一章：緒論與專案規劃

## 1.1 背景與動機

隨著全球氣候變遷與空氣污染議題日益受到重視，臺灣環境部（原行政院環境保護署）與政府資料開放平臺（[https://data.gov.tw/](https://data.gov.tw/)）持續釋出高頻率、結構化的環境監測開放資料，包含每小時更新的全臺空氣品質指標（AQI）、紫外線指數（UVI）以及小時歷史監測紀錄。然而，一般民眾與校園研究者若直接檢視原始 JSON 或網頁表格，常面臨下列痛點：

1. **資料孤島效應**：AQI、UVI 與歷史趨勢分散於不同 API 端點，欄位命名與座標格式不一致（例如 `wind_speed` vs `windspeed`、十進位經緯度 vs 度分秒 DMS 字串），難以進行綜合環境評估。
2. **缺乏即時警示與視覺化引導**：單純條列數值不易第一時間辨識「敏感族群不健康」或「過量級紫外線」等風險測站，也缺乏可自訂之閾值基準線。
3. **API 配額與連線穩定性挑戰**：實務測試發現，環境部公開測試金鑰每日受限於 5,000 次呼叫上限；更棘手的是，超過配額時 API 仍回傳 **HTTP 200 OK** 搭配純文字中文訊息，使僅檢查狀態碼的程式發生解析崩潰。
4. **中文報表匯出易亂碼**：傳統 UTF-8 無 BOM 之 CSV 檔案以 Windows Microsoft Excel 開啟時極易產生中文亂碼，且缺乏「勾選部分測站、自訂欄位、檔名時間戳」之實務匯出工作流。

## 1.2 問題陳述（Problem Statement）

基準專案 `chendh/2026_WpfApp6`（`ver2` 分支）已成功建立 WPF 即時讀取 `aqx_p_432` 與動態圖表繪製之雛形，但若作為完整之期末專題與實務監測工具，仍存在以下關鍵缺口：

- 所有網路呼叫、JSON 解析、錯誤訊息與圖表更新均集中於單一 `MainWindow.xaml.cs`（Code-Behind），難以撰寫單元測試與擴充新資料集。
- 僅支援單一 AQI 端點，無法切換其他開放資料集，亦無跨資料集關聯分析與歷史趨勢追蹤。
- 介面缺乏關鍵字搜尋、縣市／等級／數值區間多條件篩選、排序與資料列勾選匯出功能。
- 使用已停止維護的舊版 `LiveCharts.Wpf 0.9.7` 套件，不支援現代化縮放、基準線標示與高效能 SkiaSharp 繪圖。
- 寫死公開 API Key（`e75b1660-e564-4107-aad5-a8be1f905dd9`），經本專題實測已觸發每日 5,000 次上限，且無組態設定檔供使用者替換金鑰或調整警示門檻。

## 1.3 專題目標與範圍

本專題之具體目標如下：

1. **多資料集非同步介接與跨表關聯**：保留 `aqx_p_432` 即時 AQI 為核心，擴充 `uv_s_01` 即時紫外線與 `aqx_p_488` 小時歷史趨勢，並建置「測站精確 → 縣市平均」跨表關聯與「縣市綜合比較」彙總視圖。
2. **強健的錯誤容忍與快取降級**：建立含指數退避重試、HTTP 200 配額超限純文字偵測、本機快取（附中繼時間與筆數）及內建快照的四層降級架構，並支援手動選檔。
3. **現代化圖表視覺化與動態警示**：升級至 `LiveChartsCore.SkiaSharpView.WPF 2.0.5`，實作 4 種圖表切換、官方 6 級 AQI / 5 級 UVI 分色、互動 Tooltip、X 軸縮放與可調式警示虛線。
4. **完善的部分資料匯出模組**：支援勾選部分列或匯出篩選結果，提供 UTF-8 BOM CSV、含 Metadata 之 JSON、雙工作表格式化 Excel（`.xlsx`），並附檔名時間戳、自訂欄位、覆寫確認與結果摘要。
5. **MVVM 架構重構與自動化驗證**：導入 `CommunityToolkit.Mvvm`，以介面解耦各服務層，並撰寫 xUnit 單元測試覆蓋所有關鍵商業邏輯。

**本專題不在範圍內之項目**：雲端後端資料庫建置、行動端 App、即時推播通知伺服器與使用者帳號權限管理。

## 1.4 與基準專案 `2026_WpfApp6/ver2` 的逐項差異對照表

| 功能／架構面向 | 基準專案 `ver2` 既有實作 | 本次專題 v2.1 擴充／重構內容 | 分類標籤 |
| :--- | :--- | :--- | :--- |
| **軟體架構** | 單一 `MainWindow.xaml.cs` Code-Behind（約 300+ 行） | 標準 MVVM 分層（`Models` / `Services` / `ViewModels` / `Views` / `Converters`）+ Composition Root 組裝 | **架構重構** |
| **資料綁定與指令** | 手動事件處理（`Click` / `Checked`）與 UI 控制項直接存取 | `CommunityToolkit.Mvvm 8.4.0`（`ObservableObject`、`[ObservableProperty]`、`[RelayCommand]`） | **架構重構** |
| **核心資料來源** | 單一 AQI 端點 `aqx_p_432`（寫死網址與金鑰） | 保留 `aqx_p_432` 並將網址模板與 API Key 外置至 `settings.json`，支援使用者於設定頁動態替換 | **承襲並強化** |
| **擴充資料集** | 無 | 新增 `uv_s_01`（即時紫外線，含最新時間去重與 DMS 座標解析）與 `aqx_p_488`（小時歷史趨勢） | **本次新增** |
| **跨資料集關聯** | 無 | 實作 `DatasetJoinService`：「測站精確 → 縣市平均回退」關聯 UVI 至 AQI，並產出「縣市綜合比較」 | **本次新增** |
| **資料更新模式** | 僅手動點擊「取得 AQI」 | 保留手動更新（`F5`）＋ 新增定時自動更新排程（倒數計時顯示）＋ 平行非同步 `Task.WhenAll` | **承襲並強化** |
| **異常與降級策略** | 簡易檢查 `[` 開頭 + 本機 `data.json` + `OpenFileDialog` | 4 層降級（即時 API → 本機快取 → 內建 `Data\*_fallback.json` → 手動載入）+ HTTP 200 配額偵測 + 指數退避重試 + 模擬離線模式 | **承襲並強化** |
| **搜尋與篩選排序** | 無 | 關鍵字搜尋（`Ctrl+F`）、縣市、官方等級、數值區間（Min~Max）、僅看超標、多欄位升降冪排序、歷史單站篩選 | **本次新增** |
| **資料檢視介面** | 僅左側唯讀 JSON `TextBox` | 左側 `TabControl`：DataGrid 明細表（含勾選欄、色彩膠囊、超標底色）＋ 保留「原始 JSON」分頁（附複製按鈕） | **承襲並強化** |
| **KPI 摘要儀表板** | 僅底部 `StatusBar` 顯示筆數 | 頂部新增 6 張 KPI 摘要卡（顯示/總筆數、平均 AQI、最高測站、超標數、平均 UVI、已勾選筆數） | **本次新增** |
| **第三方圖表元件** | `LiveCharts.Wpf 0.9.7`（已停止維護） | `LiveChartsCore.SkiaSharpView.WPF 2.0.5`（MIT），解決中文字型亂碼、支援縮放與官方分色 | **升級強化** |
| **圖表種類與欄位** | 直條／折線／堆疊／散佈圖 + 動態欄位 CheckBox | 保留 4 種圖表與動態欄位 CheckBox，並擴充依資料集自動切換欄位與警示閾值虛線（`RectangularSection`） | **承襲並強化** |
| **警示閾值設定** | 無 | 可自訂 AQI / PM2.5 / UVI 警示門檻，即時連動 DataGrid 淡紅底色、KPI 警戒數、圖表虛線與「僅選超標」 | **本次新增** |
| **部分資料存檔** | 無 | `ExportDialog` 支援勾選部分列／篩選全部、欄位自訂、UTF-8 BOM CSV、JSON（含 metadata）、雙工作表 Excel `.xlsx`（`ClosedXML`）、時間戳檔名與覆寫確認 | **本次新增** |
| **設定檔持久化** | 無 | `%LocalAppData%\TaiwanEnvMonitor\settings.json` 與 `cache\` 快取管理、統計與一鍵清除 | **本次新增** |
| **自動化單元測試** | 無 | 新增 `WpfApp1.Tests` xUnit 專案，**56 項測試**驗證解析、關聯、重試降級、匯出編碼、設定快取、統計、地圖投影、健康建議與警示日誌 | **本次新增** |
| **互動式台灣地理分佈圖** | 無 | 新增 `TaiwanMapControl` 離線向量地圖（台灣本島＋澎湖／金門／馬祖），依 WGS84 投影繪製官方等級氣泡、紅圈超標外環、關注星標與點擊聚焦 | **v2.1 新增** |
| **關注測站（★ 我的最愛）** | 無 | `DataGrid` 星號釘選按鈕、`僅看關注 ★` 篩選條件、地圖星標標示，並持久化於 `settings.json` | **v2.1 新增** |
| **超標警示事件日誌** | 無 | 新增 `JsonAlertLogService`（`alert_log.json`，去重、上限 500 筆）與左側「警示日誌」頁籤，支援檢視、清除與匯出 UTF-8 BOM CSV | **v2.1 新增** |
| **分級圓餅圖、統計與健康建議** | 無 | 新增 LiveCharts2 `PieChart` 等級分佈圖、`StatisticsService`（Mean/Median/StdDev/P90/缺失率）與 `HealthAdvisoryService` 智慧防護建議卡 | **v2.1 新增** |
| **液態玻璃視覺與效能開關** | 傳統灰白標準控制項 | 新增「四層光學液態玻璃（Liquid Glass）」引擎（Win11 DWM Backdrop、30 FPS 柔焦極光底圖＋噪點貼圖、1px 亮邊磨砂卡片、滑鼠光暈追蹤、Shimmer 按鈕與等級光暈徽章）＋ 一鍵「高效能／省電模式」與滑桿微調 | **v2.2 新增** |

## 1.5 開發階段、甘特圖與分工規劃

![開發階段與版本演進流程圖](diagrams/diag01_roadmap.png)

| 階段 | 工作項目 | 主要產出 | 預計占比 | 負責成員（可自行填寫） |
| :--- | :--- | :--- | :--- | :--- |
| 階段 1 | 檢視 `ver2` 原始碼、API 實測與金鑰檢測、NuGet 評估 | 差異分析表、技術選型矩陣、資料快照 | 15% | 【組員姓名】 |
| 階段 2 | 建立 `Models`、`DataValueParser`、`MoenvOpenDataService`、`LocalCacheService`、`DatasetJoinService` | 資料模型與服務層類別庫 | 25% | 【組員姓名】 |
| 階段 3 | `CommunityToolkit.Mvvm` ViewModel、主視窗與設定視窗 XAML | 可運行之 MVVM WPF 主程式 | 25% | 【組員姓名】 |
| 階段 4 | `LiveCharts2` 整合（中文字型、分色、閾值線）、`ClosedXML` 匯出 | 互動圖表模組與 `ExportDialog` | 15% | 【組員姓名】 |
| 階段 5 | 撰寫 xUnit 單元測試、建置驗證、效能分析與報告初稿 | `WpfApp1.Tests`、`Final_Project_Report.md` | 15% | 【組員姓名】 |
| 階段 6 | 依檢核表拍攝 8 張實機截圖、取消註解並轉出最終 PDF | 含完整截圖之 PDF 期末報告 | 5% | 【全體成員】 |

---

# 第二章：系統架構與技術選型

## 2.1 整體分層架構說明

本系統採用嚴格關注點分離（Separation of Concerns）之 **五層 MVVM 架構**，所有商業邏輯、資料清洗、跨表關聯、網路重試與匯出運算皆獨立於 WPF UI 執行緒與 XAML 之外，使各服務可透過介面注入（Constructor Injection）進行單元測試與模擬（Stubbing）。

![系統五層 MVVM 架構與模組相依關係圖](diagrams/diag02_architecture.png)

### 各層職責劃分

- **`Models`**：封裝政府開放資料 Schema（`AQIdata`、`UvData`、`AqiHistoryPoint`）、跨表彙總模型（`CountySummaryItem`）、組態設定（`AppSettings`）、無副作用清洗工具（`DataValueParser`）及結果包裝型別（`FetchResult<T>`、`ExportSummary`）。
- **`Services`**：封裝所有 I/O 與演算法，透過 `IOpenDataService`、`ICacheService`、`ISettingsService`、`IDataExportService` 介面隔離實作細節，並於 `App.xaml.cs` 之輕量 Composition Root 完成依賴組裝。
- **`ViewModels`**：使用 `CommunityToolkit.Mvvm` 源碼產生器（Source Generator）自動產生 `INotifyPropertyChanged` 與 `ICommand` 樣板程式碼，管理篩選狀態、KPI 聚合、勾選集合、自動更新計時器及 LiveCharts2 `ISeries[]` 綁定屬性。
- **`Views`**：純粹負責 XAML 版面、樣式資源、`DataTemplate`、視窗對話框開啟及剪貼簿轉接，無任何 HTTP、檔案或計算邏輯。
- **`Converters`**：提供 AQI/UVI 官方等級色彩轉換、深淺背景對比文字色切換、超標列底色、列舉綁定 `RadioButton` 等可重用轉換器。

## 2.2 技術棧與第三方元件評估矩陣

### (A) 第三方圖表元件選型評估

| 評估維度 | **LiveChartsCore.SkiaSharpView.WPF 2.0.5（採用）** | ScottPlot.WPF 5.x | OxyPlot.Wpf 2.x | LiveCharts.Wpf 0.9.7（基準專案） |
| :--- | :--- | :--- | :--- | :--- |
| **授權條款** | **MIT** | MIT | MIT | MIT |
| **維護狀態** | 活躍維護（支援 .NET 8/9） | 活躍維護 | 維護頻率較低 | **已停止維護** |
| **繪圖引擎** | SkiaSharp 硬體加速 | SkiaSharp | WPF Vector | WPF Canvas（大量節點易卡頓） |
| **MVVM 資料綁定** | **原生極佳**（`Series`/`XAxes`/`Sections` 直接綁定） | 偏向命令式呼叫 `Plot.Add.*` | 支援 `PlotModel` 綁定 | 尚可，但 API 老舊 |
| **互動 Tooltip / 縮放** | **內建高顏值中文 Tooltip + `ZoomMode="X"`** | 需自行客製 Callout 追蹤 | 內建簡易 Tracker | 內建 Tooltip 但樣式過時 |
| **警示基準線** | 原生 `RectangularSection` + 虛線 `DashEffect` | 支援 `HorizontalLine` | 支援 `LineAnnotation` | 需使用 `AxisSection` |
| **中文字型處理** | 需於啟動時呼叫 `HasTextSettings` 指定 `DefaultTypeface`（已解） | 需指定 `FontName` | 使用系統字型 | 使用系統字型 |
| **與 `ver2` 銜接成本** | **低**（延續同品牌系列觀念） | 中 | 中 | 無需升級（但缺現代特性） |

**選型理由**：綜合考量 MVVM 親和度、互動 Tooltip 體驗、開源授權合規（MIT）、效能表現與與 `ver2` 之技術演進脈絡，最終選用 **`LiveChartsCore.SkiaSharpView.WPF 2.0.5`**。

### (B) 匯出檔案格式取捨矩陣

| 評估維度 | CSV（`.csv`，UTF-8 BOM） | JSON（`.json`，無逸出 UTF-8） | Excel（`.xlsx`，`ClosedXML 0.105.0`） |
| :--- | :--- | :--- | :--- |
| **套件依賴** | 原生 .NET（零額外相依） | 原生 `System.Text.Json` | `ClosedXML 0.105.0`（MIT） |
| **中文相容性** | 寫入 `0xEF 0xBB 0xBF` BOM，Excel 直開無亂碼 | `UnsafeRelaxedJsonEscaping` 保留中文原字 | 原生 OpenXML Unicode，無亂碼問題 |
| **視覺呈現與樣式** | 純文字，無色彩或框線 | 階層結構清晰，利於程式再解析 | **最佳**（藍底白字表頭、自動篩選、凍結窗格、超標淡紅底色） |
| **附加摘要資訊** | 不易內嵌（僅單一二維表） | **佳**（內嵌 `metadata` 物件） | **佳**（獨立「匯出摘要」工作表） |
| **檔案體積與寫入速度** | 最小、最快 | 中等、快 | 較大、中等（背景 `Task.Run` 寫入避免卡頓 UI） |
| **適用情境** | 快速匯入 Excel / Python / R 分析 | 系統間資料交換與 API 備份 | **正式繳交報表與主管簡報** |

### (C) 專案完整 NuGet 套件清單

| 套件名稱 | 版本 | 授權 | 用途說明 | 所屬專案 |
| :--- | :--- | :--- | :--- | :--- |
| `LiveChartsCore.SkiaSharpView.WPF` | `2.0.5` | MIT | 現代化跨平台 SkiaSharp 圖表與互動視覺化元件 | `WpfApp1` |
| `CommunityToolkit.Mvvm` | `8.4.0` | MIT | Microsoft 官方 MVVM 源碼產生器與指令框架 | `WpfApp1` |
| `ClosedXML` | `0.105.0` | MIT | 原生 Excel `.xlsx` 讀寫與報表格式化引擎 | `WpfApp1` |
| `Microsoft.NET.Test.Sdk` | `18.13.0` | MIT | .NET 單元測試執行宿主 | `WpfApp1.Tests` |
| `xunit` | `2.9.3` | Apache-2.0 | 單元測試框架 | `WpfApp1.Tests` |
| `xunit.runner.visualstudio` | `2.8.2` | Apache-2.0 | Visual Studio / `dotnet test` 測試轉接器 | `WpfApp1.Tests` |

## 2.3 模組相依關係與非同步資料流

以下循序圖呈現使用者點擊「立即更新（`F5`）」或視窗啟動時，三個開放資料端點平行非同步擷取、異常降級、跨表關聯與介面更新之完整資料流：

![非同步平行資料擷取、跨表關聯與 UI 更新循序圖](diagrams/diag03_sequence.png)

---

# 第三章：政府開放資料介接設計

## 3.1 資料集清單、API 端點與授權說明

本系統所有資料均來自 **環境部環境資料開放平臺（[https://data.moenv.gov.tw/](https://data.moenv.gov.tw/)）**，亦同步收錄於 **政府資料開放平臺（[https://data.gov.tw/](https://data.gov.tw/)）**，依 **政府資料開放授權條款－第 1 版（OGDL-Taiwan-1.0）** 授權公眾免費使用、重製與加值應用（須註明資料來源）。

| 代號 | 資料集名稱 | API v2 端點 | 請求參數 | 官方更新頻率 | 實測筆數（2026/12/23 11:00） | 在本系統中之角色 |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **`aqx_p_432`** | 空氣品質指標（AQI）即時資料 | `https://data.moenv.gov.tw/api/v2/aqx_p_432` | `api_key`, `limit=1000`, `sort=ImportDate desc`, `format=JSON` | 每小時 | **84 筆**（22 縣市） | 核心資料集（承襲 `ver2`） |
| **`uv_s_01`** | 紫外線即時監測資料 | `https://data.moenv.gov.tw/api/v2/uv_s_01` | `api_key`, `limit=200`, `format=JSON` | 每小時 | **200 筆原始 → 去重後 31 站**（21 縣市） | 擴充資料集＋跨表關聯來源 |
| **`aqx_p_488`** | 空氣品質指標（小時值歷史趨勢） | `https://data.moenv.gov.tw/api/v2/aqx_p_488` | `api_key`, `limit=500`, `format=JSON` | 每小時 | **500 筆**（橫跨 6 個整點時段） | 歷史走勢圖表與查詢來源 |

> **實測金鑰狀態備註**：基準專案 `ver2` 程式碼內建之公開金鑰 `e75b1660-e564-4107-aad5-a8be1f905dd9` 於本專題開發實測（2026/12/23）已回傳每日配額上限提示：「`因受限於資源分配，每日呼叫API的次數不可大於5000次。`」。本系統改採外置組態管理，預設使用實測可用之公開測試金鑰，並明確引導使用者至 [https://data.moenv.gov.tw/api_term](https://data.moenv.gov.tw/api_term) 免費註冊個人金鑰後於「系統設定」視窗直接替換。

## 3.2 完整 JSON / Schema 欄位對應表與清洗規則

### (A) 即時 AQI（`aqx_p_432` → `AQIdata.cs`，共 24 個原始欄位 + 6 個衍生欄位）

| JSON 欄位名 | C# 屬性名 | 原始型別 | 衍生清洗型別 | 單位／說明 | 異常／空值清洗規則 |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `sitename` | `sitename` | `string` | `string` | 測站名稱（如「橋頭」） | 去前後空白 |
| `county` | `county` | `string` | `string` | 縣市名稱（如「高雄市」） | 跨表關聯時將 `台` 正規化為 `臺` |
| `aqi` | `aqi` | `string` | `AqiValue` (`double?`) | 空氣品質指標（0~500） | `""`/`"-"`/`"ND"` → `null`（繪圖轉 `0`） |
| `pollutant` | `pollutant` | `string` | `string` | 指標污染物 | 良好時常為空字串 |
| `status` | `status` | `string` | `DisplayStatus` | 官方狀態文字 | 若空白則依 `AqiValue` 自動推算 6 級 |
| `so2` / `so2_avg` | `so2` / `so2_avg` | `string` | `double?` | 二氧化硫（ppb） | `DataValueParser.ParseNullableDouble` |
| `co` / `co_8hr` | `co` / `co_8hr` | `string` | `double?` | 一氧化碳（ppm） | 同上 |
| `o3` / `o3_8hr` | `o3` / `o3_8hr` | `string` | `double?` | 臭氧（ppb） | 同上 |
| `pm10` / `pm10_avg` | `pm10` / `pm10_avg` | `string` | `double?` | 懸浮微粒（μg/m³） | 同上 |
| `pm2.5` | `pm25` (`[JsonPropertyName]`) | `string` | `Pm25Value` (`double?`) | 細懸浮微粒（μg/m³） | 欄位含小數點，以特性精確對應 |
| `pm2.5_avg` | `pm25_avg` (`[JsonPropertyName]`) | `string` | `double?` | PM2.5 移動平均（μg/m³） | 同上 |
| `no2` / `nox` / `no` | `no2` / `nox` / `no` | `string` | `double?` | 氮氧化物（ppb） | 同上 |
| `wind_speed` | `wind_speed` | `string` | `WindSpeedValue` (`double?`) | 風速（m/s） | 同上 |
| `wind_direc` | `wind_direc` | `string` | `double?` | 風向（度，0~360） | 同上 |
| `publishtime` | `publishtime` | `string` | `PublishDateTime` (`DateTime?`) | `yyyy/MM/dd HH:mm:ss` | 支援 `\/` 跳脫斜線正規化 |
| `longitude` / `latitude` | `longitude` / `latitude` | `string` | `double?` | WGS84 十進位經緯度 | 安全解析 |
| `siteid` | `siteid` | `string` | `string` | 測站代碼 | 識別碼字串 |
| *（衍生）* | `LinkedUvi` / `UviMatchMode` | — | `double?` / `string` | 關聯 UVI 與比對方式 | `測站精確` / `縣市平均` / `無資料` |
| *（衍生）* | `IsAlert` / `AlertReason` | — | `bool` / `string` | 是否觸發警示與原因 | 依設定閾值動態重新評估 |
| *（衍生）* | `IsSelected` | — | `bool` | 表格勾選匯出狀態 | `[JsonIgnore]` 避免污染原始 JSON |

### (B) 即時紫外線（`uv_s_01` → `UvData.cs`，7 個原始欄位）

| JSON 欄位名 | C# 屬性名 | 範例值 | 衍生清洗型別與規則 |
| :--- | :--- | :--- | :--- |
| `sitename` | `sitename` | `"玉山"` | 測站名稱；載入後依此欄位分組取最新 `datacreationdate` 去重 |
| `uvi` | `uvi` | `"5.63"` | `UviValue` (`double?`)，並映射 5 級分級（低/中/高/過量/危險） |
| `unit` | `unit` | `"中央氣象署"` | 發布機關名稱 |
| `county` | `county` | `"南投縣"` | 縣市名稱 |
| `wgs84_lon` | `wgs84_lon` | `"121,45,24"` | **度分秒 DMS 格式** → `ParseDmsToDecimal()` 轉為 `121.756667` |
| `wgs84_lat` | `wgs84_lat` | `"24,45,50"` | **度分秒 DMS 格式** → `ParseDmsToDecimal()` 轉為 `24.763889` |
| `datacreationdate` | `datacreationdate` | `"2026-12-23 11:00"` | `CreatedAt` (`DateTime?`) |

### (C) 小時歷史趨勢（`aqx_p_488` → `AqiHistoryPoint.cs`）關鍵差異欄位

| 概念意義 | `aqx_p_432`（即時） | `aqx_p_488`（小時歷史） | 處理方式 |
| :--- | :--- | :--- | :--- |
| 風速 | `wind_speed`（有底線） | `windspeed`（無底線） | 建立獨立模型並統一透過 `GetNumericValue("windspeed")` 取值 |
| 風向 | `wind_direc`（有底線） | `winddirec`（無底線） | 對應為 `winddirec` 屬性 |
| 時間戳記 | `publishtime`（`yyyy/MM/dd HH:mm:ss`） | `datacreationdate`（`yyyy-MM-dd HH:mm`） | 皆交由 `DataValueParser.ParseDateTime()` 統一解析 |
| 發布單位 | 無 | `unit` | 保留欄位，相容反序列化 |

## 3.3 例外處理、指數退避重試與四層降級策略

![MOENV 開放資料四層容錯降級與指數退避重試流程圖](diagrams/diag04_fallback.png)

### HTTP 狀態碼與例外分類處理表

| 狀況／例外類型 | 系統判定 | 是否重試 | 降級與使用者提示策略 |
| :--- | :--- | :--- | :--- |
| `HTTP 200` + JSON 陣列或 `{ "records": [...] }` | 正常成功 | — | 更新快取、關閉降級橫幅、來源徽章顯示綠色「即時 API」 |
| `HTTP 200` + 純文字含「不可大於 / limit / api_key」 | `ApiQuotaExceededException` | **否**（重試無益） | 立即降級快取，橫幅顯示「API 配額受限或金鑰異常」 |
| `HTTP 429` 或 `HTTP 5xx` | 暫時性伺服器異常 | **是**（指數退避） | 重試達上限後降級快取，狀態列標註「重試 N 次」 |
| `OperationCanceledException`（非使用者取消） | 連線逾時（預設 10s） | **是**（指數退避） | 提示超過逾時秒數並自動回退至快取／快照 |
| `HttpRequestException` | DNS 失敗／斷網／無效網域 | **是**（指數退避） | 提示網路連線失敗並自動回退至快取／快照 |
| `JsonException` / `UriFormatException` | 網址錯誤或回傳非預期格式 | **否** | 提示格式解析失敗，引導檢查網址或手動選檔 |

---

# 第四章：核心與擴充功能詳細設計

本章詳細說明各核心與擴充模組之實作細節、關鍵類別與方法，並附上於 2026/12/23 實際執行 `v2.2.0 — Liquid Glass` 拍攝之 **`[圖 1]`～`[圖 10]`** 實機畫面截圖與實測數據說明。

> **截圖來源說明**：以下所有實機截圖皆已同步複製為標準檔名 `docs/screenshots/fig01.png`～`fig10.png`（避免空白與特殊字元造成 Markdown 預覽失敗，原始檔仍保留於根目錄 `照片/` 資料夾）；轉檔腳本 `docs/export_report.ps1` 會一併將圖片內嵌至 HTML 與 DOCX 中。

## 4.1 即時監測主畫面與多資料集切換模組

- **關鍵類別與方法**：
  - `MainViewModel.RefreshAllAsync()`：使用 `Task.WhenAll` 平行發出 AQI、UVI、歷史趨勢三組非同步請求，同時將即時 AQI 寫入本機 72 小時歷史快照（`LocalCacheService.AppendHistorySnapshotAsync`）。
  - `DatasetJoinService.EnrichAqiWithUv()`：對每座 AQI 測站優先以標準化站名精確比對最新 UVI；若該測站無 UV 感測器，則回退計算同縣市所有 UV 測站之平均值，並標註 `UviMatchMode` 為 `"測站精確"`、`"縣市平均"` 或 `"無資料"`。
  - `DatasetJoinService.BuildCountySummaries()`：整合 22 縣市產出測站數、平均 AQI、最高 AQI（含測站名）、平均 PM2.5、平均 UVI 與超標站數。

![圖 1 系統啟動與主畫面總覽](screenshots/fig01.png)

> **圖 1：系統啟動與主畫面總覽（即時 AQI 模式）**  
> 實機畫面顯示 `v2.2 — Liquid Glass` 完整佈局：頂部深藍極光磨砂工具列與液態膠囊分段切換鈕（已選取「即時 AQI」）、6 張 KPI 摘要卡（顯示 `84 / 84` 站、平均 AQI `49.8`、最高 `96 高雄市 左營`、超標警戒 `0`、平均關聯 UVI `4.31`、已勾選 `0`）、單行篩選列、左側 DataGrid（含 `★` 關注欄、高光漸層等級膠囊與「測站精確／縣市平均」UVI 關聯）、右側 LiveCharts2 `AQI + PM2.5` 直條圖與紅色虛線 **`AQI 警示線 (100)`**，以及底部動態欄位勾選區。

![圖 2 多資料集與縣市切換](screenshots/fig02.png)

> **圖 2：指定縣市切換與跨區統計連動（彰化縣）**  
> 切換「縣市」下拉選單至「彰化縣」後，左側資料表、KPI 卡片與右側圖表即時連動縮小為 `5 / 84` 站（彰化 `55`、線西 `44`、二林 `50`、大城 `60`、員林 `56`），KPI 同步更新為平均 AQI `53.0`、最高 `60 彰化縣 大城`、平均關聯 UVI `3.46`，圖表長條清晰呈現 5 站之 `AQI` 與 `PM2.5` 對比。

## 4.2 搜尋、多條件篩選、排序與勾選機制

- **關鍵類別與方法**：
  - `MainViewModel.ApplyFiltersAndRefresh()`：整合關鍵字（同時比對 `sitename`、`county`、`pollutant` 不分大小寫）、縣市下拉、官方等級下拉、數值區間（`MinValueText` ~ `MaxValueText`，透過 `DataValueParser.ParseNullableDouble` 安全解析避免輸入錯誤崩潰）、`OnlyAlerts` 僅看超標核取框、動態排序欄位與升降冪切換。
  - **即時連動**：篩選結果同時驅動左側 `DataGrid`、頂部 6 張 KPI 摘要卡與右側 LiveCharts2 圖表；勾選欄位（`IsSelected`）透過事件彙總即時更新 `CheckedCount` 與頂部匯出按鈕徽章（例如 `匯出 (5)`）。
  - **快捷勾選操作**：提供「全選篩選（`Ctrl+A`）」、「取消全選」、「僅選超標」一鍵指令。

![圖 3 多條件篩選與搜尋結果](screenshots/fig03.png)

> **圖 3：關鍵字搜尋與即時篩選結果（關鍵字：`新北`）**  
> 於關鍵字欄輸入 `新北` 後，系統即時篩選出 **`12 / 84` 站**，KPI 同步更新為平均 AQI `35.8`、最高 `54 新北市 三重`、平均關聯 UVI `4.64`（其中淡水站命中 **`測站精確`** 模式顯示 UVI `5.55`，其餘站點自動回退為縣市平均 `4.56`），右側圖表亦同步聚焦該 12 座新北市測站。

## 4.3 第三方圖表元件整合與警示標示模組

- **SkiaSharp 中文字型初始化**：於 `App.xaml.cs` 的 `OnStartup` 呼叫 `LiveCharts.Configure(config => config.HasTextSettings(new() { DefaultTypeface = SKFontManager.Default.MatchCharacter('漢') ?? SKTypeface.FromFamilyName("Microsoft JhengHei") }))`，徹底解決 SkiaSharp 預設缺乏 CJK 字形造成的豆腐塊亂碼，同時避免舊版 `HasGlobalSKTypeface` 之 `CS0618` 過時警告。
- **官方等級動態分色**：單選 `AQI`（即時）或 `UVI`（紫外線）且圖表類型為「直條圖」時，系統自動依官方 6 級／5 級建立分層 `StackedColumnSeries<double?>`，同時賦予標準色彩與清晰圖例（例如綠色良好、黃色普通、橘色敏感族群不健康、紅色所有族群不健康）。
- **4 種圖表型態與多指標疊加**：承襲 `ver2` 支援直條圖、折線圖、堆疊長條圖與散佈圖，並可同時勾選 `AQI`、`PM2.5`、`PM10`、`O3`、`關聯 UVI` 等欄位比較。
- **互動提示與閾值虛線**：滑鼠懸停顯示客製化 `YToolTipLabelFormatter`（含單位與等級）；勾選「顯示警示基準線」時，以 `RectangularSection` 與 `DashEffect([6, 4])` 繪製紅色水平虛線。

![圖 4 第三方圖表互動 Tooltip 與官方等級分色](screenshots/fig04.png)

> **圖 4：第三方圖表（LiveCharts2）互動 Tooltip 與官方等級分色**  
> 切換至「紫外線 UVI」資料集並輸入關鍵字 `新北` 後顯示 `2 / 31` 站（`淡水 5.55`、`新北 3.57`，皆為黃底深字「中量級」）。滑鼠懸停於「淡水」長條時正確顯示中文互動 Tooltip（**`淡水 / 中量級 (3-5): 5.55`**）無亂碼，且底部狀態列顯示綠色 **`即時 API (即時紫外線 (uv_s_01))`**、更新時間 `2026/12/23 13:53:44`、耗時 `104 ms` 與 `總耗時 166 ms`。

## 4.4 部分資料存檔模組（CSV / JSON / Excel）

- **關鍵類別與方法**：
  - `ExportDialogViewModel`：管理匯出範圍（僅勾選 N 筆 vs 目前篩選全部 M 筆）、格式切換（自動更新預設副檔名與時間戳 `TaiwanEnv_{Dataset}_{yyyyMMdd_HHmmss}.{ext}`）、自訂欄位勾選清單（含全選／清空／重設預設）及路徑瀏覽。
  - `DataExportService.ExportAsync()`：
    - **CSV**：採用 `new UTF8Encoding(encoderShouldEmitUTF8Identifier: true)` 強制寫入 **UTF-8 BOM (`0xEF 0xBB 0xBF`)**，並實作 RFC 4180 `EscapeCsvCell` 雙引號跳脫，防範污染物字串含逗號或引號造成欄位錯位。
    - **JSON**：採用 `JavaScriptEncoder.UnsafeRelaxedJsonEscaping` 保留中文原字，並包覆 `metadata`（匯出時間、資料集、篩選條件、筆數、授權條款）與 `records`。
    - **Excel (`.xlsx`)**：使用 **`ClosedXML 0.105.0`** 產出雙工作表（「監測資料」含藍底白字粗體表頭、凍結首列、AutoFilter、超標列 `#FFEBEE` 淡紅底色與自動欄寬；「匯出摘要」記錄完整稽核資訊）。
  - **防呆與結果回饋**：若目標檔案已存在會彈出覆寫確認視窗；匯出完成顯示筆數、欄數、檔案大小與時間摘要，並詢問是否立即開啟檔案檢視。

![圖 5 勾選部分資料與存檔對話框](screenshots/fig05.png)

> **圖 5：勾選部分資料與匯出存檔對話框（`ExportDialog`）**  
> 實機顯示資料集 `即時紫外線 (UVI)`、篩選摘要 `關鍵字=新北`，匯出範圍選取「僅匯出已勾選的資料列（**2 筆**）」、檔案格式 **`CSV (.csv) — 含 UTF-8 BOM 防 Excel 中文亂碼`**、右側已勾選全部 **`10` 欄**（測站名稱、縣市、UVI、分級、發布單位、是否超標、超標原因、十進位經度／緯度、資料時間），左下角確認顯示 `預計匯出：2 筆 × 10 欄`。

![圖 6 存檔後檔案內容驗證](screenshots/fig06.png)

> **圖 6：匯出 CSV 檔案以 Microsoft Excel 開啟驗證**  
> 直接以 Excel 開啟匯出之 **`TaiwanEnv_UVI_20261223_135853.csv`**（檔名自動帶入資料集代號與時間戳），確認 10 個中文欄位標題與內容**完全無亂碼**，且僅包含勾選的 **2 筆資料**：`淡水`（新北市，UVI `5.55`，中量級，`121.45, 25.17`）與 `新北`（新北市，UVI `3.57`，中量級，`121.53, 24.96`），經緯度已由原始 DMS 轉換為十進位。

## 4.5 離線快取降級與系統設定管理模組

- **降級橫幅與模擬離線模式**：為方便展示與測試，本系統於「系統設定」提供「模擬離線模式」勾選框，亦可直接將主畫面頂部 URL 改為無效端點後按 `F5` 觸發。此時將自動依序回退至本機快取或內建快照，並於主畫面頂部顯示琥珀色警示橫幅（含失敗原因、快取時間與「重試連線」「手動載入 JSON」按鈕）。
- **組態持久化**：`JsonSettingsService` 將 API Key、三組端點範本、自動更新排程、三大警示閾值、逾時秒數、重試次數與預設匯出目錄儲存於 `%LocalAppData%\TaiwanEnvMonitor\settings.json`，並於載入時執行上下界正規化防呆（`Math.Clamp`）。

![圖 7 例外處理與離線快取降級](screenshots/fig07.png)

> **圖 7：例外處理與離線／快取降級實測**  
> 啟用「模擬離線模式」後觸發更新，主畫面頂部立即顯示琥珀色降級警示橫幅：**`無法取得即時資料（目前處於「模擬離線模式」（可於系統設定中關閉）。），已自動降級至本機快取（快取時間：2026/12/23 14:01:20）。`**，右側提供「重試連線」與「手動載入 JSON」按鈕；下方表格與圖表仍穩定呈現快取資料（`淡水 5.55`、`新北 3.57`），程式無任何閃退或空白異常。

![圖 8 閾值與系統設定視窗](screenshots/fig08.png)

> **圖 8：閾值與系統設定管理視窗（`SettingsDialog`）**  
> 實機呈現分組設定介面：第 1 區「超標警示閾值」（AQI `100`、PM2.5 `35`、UVI `8`）、第 2 區「自動更新排程與連線重試」（已勾選啟用並修改間隔為 **`20` 分鐘**、逾時 `10` 秒、重試 `3` 次）、第 3 區「開放資料 API 金鑰與三組端點範本」（已勾選啟用 **`模擬離線模式`**）；後方主視窗底部狀態列同步顯示橘色徽章 **`本機快取 (12/23 14:01)`** 與 `自動更新：19:54 後`。

## 4.6 互動式台灣測站地理分佈圖（v2.1 新增）

為讓使用者無需查閱測站表格即可掌握全臺空間分佈與空品熱區，v2.1 新增自訂 WPF 向量控制項 `TaiwanMapControl`（位於 `WpfApp1\Views\TaiwanMapControl.xaml/.cs`）：

- **離線等比例投影（零外部圖磚相依）**：內建台灣本島與澎湖、金門、馬祖簡化向量輪廓，透過 `ProjectToCanvas(lon, lat, width, height)` 以台灣中心緯度 `23.8°` 的 `cos(lat)` 進行水平比例校正，自動適應視窗縮放且無需 WebView2 或連網圖磚伺服器。
- **跨資料集座標整合**：即時 AQI 直接使用 `longitude`/`latitude` 十進位座標；即時紫外線 UVI 則使用經 `DataValueParser.ParseDmsToDecimal()` 由度分秒轉換而來的 WGS84 十進位座標。
- **視覺語意與互動**：
  - 氣泡依官方 AQI 6 級／UVI 5 級色彩填入。
  - 超標測站（`IsAlert == true`）放大並加繪深紅警戒外環（`#C62828`）。
  - 關注測站（`IsFavorite == true`）上方顯示金色 `★` 標記，且排序置於最上層避免被遮蔽。
  - 懸停顯示完整 Tooltip（縣市、測站、指標數值、等級、PM2.5／關聯 UVI 與座標）；點擊任一氣泡觸發 `FocusMapStationCommand`，同步顯示底部詳情列並篩選左側資料表。

![圖 9 互動式台灣測站地理分佈圖](screenshots/fig09.png)

> **圖 9：互動式台灣測站地理分佈圖（離線向量投影實機畫面）**  
> 切換至「紫外線 UVI」與右側「台灣測站地理分佈圖」頁籤，畫面正確繪製台灣本島與澎湖／金門／馬祖輪廓與 **`31` 個地理測站**（最高 **`6.26 南投縣 玉山`**）。滑鼠懸停於金門測站氣泡時顯示 Tooltip（`金門縣 金門 / UVI: 4.12 (中量級) / 發布: 中央氣象署 / 座標: 118.2892°E, 24.4072°N`），地圖下方詳情條顯示前次點擊聚焦之 `[新北市 淡水] UVI = 5.55（中量級）`。

## 4.7 關注測站釘選與超標警示事件日誌（v2.1 新增）

- **關注測站（`★ 我的最愛`）**：
  - `AQIdata` 與 `UvData` 新增 `[ObservableProperty] bool _isFavorite` 與唯讀 `FavoriteStarText`（`★`/`☆`）；`AppSettings` 新增 `FavoriteSites` 清單，透過 `JsonSettingsService` 持久化於 `settings.json`。
  - 使用者可於 DataGrid 星號欄一鍵切換關注狀態，並於篩選列勾選「僅看關注 ★」快速追蹤常駐生活圈測站。
- **超標警示事件日誌（`JsonAlertLogService`）**：
  - 儲存於 `%LocalAppData%\TaiwanEnvMonitor\alert_log.json`，每次資料同步或變更閾值後自動收集超標項目並呼叫 `RecordAlerts()`。
  - 依據 `Dataset | SiteName | DataTimestamp | Reason` 產生 `DedupKey` 自動去重，新紀錄置頂，上限保留 **500 筆**避免無限膨脹。
  - 左側 `TabControl` 新增「警示日誌 (N)」頁籤，提供「匯出日誌 CSV」（UTF-8 BOM）與「清除紀錄」功能。

## 4.8 分級圓餅圖、描述性統計與智慧健康防護建議引擎（v2.1 新增）

- **LiveCharts2 分級圓餅圖（`lvc:PieChart`）**：使用同一套 `LiveChartsCore.SkiaSharpView.WPF 2.0.5` 之 `PieSeries<int>`，依目前篩選結果即時計算官方等級佔比並以標準色系繪製圓餅圖與百分比 Tooltip。
- **描述性統計分析服務（`StatisticsService`）**：針對目前篩選資料即時計算 `ValidCount`、`TotalCount`、`MissingRateText`（缺失率）、`Min`、`Mean`（平均數）、`Median`（中位數，正確區分奇偶數）、`StdDev`（母體標準差）、`P90`（線性插值第 90 百分位數）與 `Max`，並對全空／全缺失資料安全回傳 `0`。
- **智慧健康防護建議引擎（`HealthAdvisoryService`）**：綜合評估目前篩選測站與關注測站之最嚴峻 AQI 及最高 UVI，自動生成「整體風險等級徽章」「一般民眾建議」「敏感族群建議」「紫外線防曬建議」與「最嚴峻／關注超標焦點測站摘要」。

![圖 10 分級圓餅圖、統計分析、健康建議與警示日誌](screenshots/fig10.png)

> **圖 10：LiveCharts2 分級圓餅圖、描述性統計與智慧健康防護建議**  
> 顯示全臺紫外線 `31 / 31` 站之完整分析視圖：左上圓餅圖呈現 **`低量級 (5)`、`中量級 (25)`、`高量級 (1)`** 佔比分佈；右上「智慧健康防護建議」卡片自動結合最高 AQI 與最高 UVI（`6.3，南投縣玉山`）產出分眾建議；下方描述性統計表精確算出 `有效/總數 31/31`、`缺失率 0.0%`、最小值 `1.27`、平均數 `4.03`、中位數 `4.02`、標準差 `1.11` 與 `P90 5.36`。左側頁籤標題亦可見歷史自動記帳 **`警示日誌 (2)`**。

## 4.9 液態玻璃（Liquid Glass）視覺引擎、動態特效與效能管理（v2.2 新增）

傳統 WPF（`net8.0-windows`）不像現代瀏覽器提供逐元件 `backdrop-filter: blur()`；若直接對含文字之 `Border` 套用 `BlurEffect`，會連帶將前景文字與表格糊成一團。為此，本系統採用 **「四層光學液態玻璃架構」**，兼顧華麗景深質感、WPF 穩定度與高可讀性：

1. **OS 層級 Backdrop（`Helpers\DwmBackdropHelper.cs`）**：透過 `dwmapi.dll` `DwmSetWindowAttribute` 在 Windows 11 啟用圓角（`DWMWCP_ROUND`）與系統 Acrylic Backdrop（`DWMSBT_TRANSIENTWINDOW`）；Windows 10 自動優雅降級不報錯。
2. **獨立柔焦極光動態底圖（`Views\AuroraBackground.xaml/.cs`）**：底層放置 4 顆緩慢飄移之徑向漸層光球（冰晶青 `#38BDF8`、藍寶石 `#3B82F6`、薄荷綠 `#2DD4BF`、柔薰衣草 `#A78BFA`），**僅對背景光球子畫布套用 `BlurEffect` 與 `BitmapCache(RenderAtScale=0.5)`**，並於啟動時程式合成 `64×64` `WriteableBitmap` 細微噪點貼圖模擬玻璃微紋理；動畫幀率鎖定 **`30 FPS`**（`Timeline.DesiredFrameRate="30"`）。
3. **動態玻璃材質與微互動（`Themes\LiquidGlassTheme.xaml` + `Helpers\GlassEffects.cs` + `Helpers\LiquidThemeManager.cs`）**：
   - 所有卡片與工具列具備半透明磨砂漸層基底、**1px 光學亮邊漸層描邊**（左上高光白漸層至右下柔灰）與柔和環境投影。
   - KPI 卡片啟用 `GlassEffects.EnableSpotlight="True"`（滑鼠懸停局部光暈追蹤與 `-2px` 微升）；主工作區啟用淡入上滑轉場。
   - 按鈕具備頂部高光條、懸停放大（`1.03×`）、按壓彈性縮放（`0.96×`）與斜向 Shimmer 高光掃過；資料集膠囊切換鈕使用 `BackEase` 彈性過渡。
   - AQI/UVI 狀態膠囊與健康建議徽章採用 `LevelToGlassBrushConverter`（高光漸層）搭配 `LevelToGlowColorConverter`（同色柔光暈）。
4. **可調整參數與效能影響對照**：

| 參數名稱 | 預設值 | 合法範圍 | 效能影響說明 |
| :--- | :--- | :--- | :--- |
| `EnableLiquidGlassEffects` | `true` | `true` / `false` | 關閉即進入「⚡ 省電模式」：立即停止 30 FPS 極光動畫、隱藏光球與噪點層、移除陰影 `DropShadowEffect`，GPU/CPU 額外負載降至趨近於 0 |
| `GlassBlurRadius` | `70 px` | `20 – 120 px` | 僅作用於 `0.5×` 縮放之 `BitmapCache` 背景層，對中階內顯 GPU 影響極低 |
| `GlassOpacity` | `84%` | `60% – 96%` | 控制一般玻璃卡片半透明度；高對比保護區自動保底 `≥ 91%`（`0xE8`） |
| `GlowIntensity` | `75%` | `0% – 100%` | 控制光球透明度、1px 亮邊強度、投影透明度與光暈追蹤強度 |

5. **高對比保護區（確保判讀絕不受損）**：
   - **`DataGrid` 資料明細表／警示日誌／統計表**：鎖定 `GlassHighContrastBackgroundBrush`（不透明度 ≥ `91%`），文字採深炭灰 `#0F172A`。
   - **LiveCharts2 `CartesianChart` 與 `PieChart` 容器**：包覆於 `HighContrastGlassSurfaceStyle` 高不透明度磨砂白盒中，避免底圖光球色干擾折線、柱體與圓餅色塊辨識。
   - **台灣測站地理分佈圖（`TaiwanMapControl`）**：維持專屬淺藍海面底色，確保紅圈警戒與五色測站氣泡對比鮮明。
   - **等級膠囊文字**：黃底（普通／中量級 `#F9A825`）仍透過 `LevelToForegroundConverter` 自動切換為深灰黑 `#212121`。

---

# 第五章：使用者介面（UI/UX）與操作手冊

## 5.1 主畫面分區配置

主視窗預設尺寸為 `1280 × 780`（最小 `960 × 600`，啟動時依 `SystemParameters.WorkArea` 自動縮放並置中，並支援拖曳頂部深藍工具列空白處移動或雙擊最大化），採用垂直 6 列 × 水平可調分割（`GridSplitter`）設計，確保筆電與高 DPI 縮放螢幕皆可順暢拖曳無破版：

| 區域 | 位置 | 主要元件與用途 |
| :--- | :--- | :--- |
| **頂部導覽與工具列** | 列 0 | 系統標題與 `ENV v2.2` 徽章、4 大資料集液態膠囊切換鈕、**`✨ 液態玻璃 / ⚡ 省電模式` 快捷切換鈕**、立即更新（`F5`）、匯出存檔（含勾選計數徽章）、自動更新切換、系統設定，以及第二排自訂 AQI API 網址列與目前警示門檻摘要 |
| **降級警示橫幅** | 列 1（條件顯示） | 僅於快取降級、內建備援或手動檔案模式時展開，顯示友善失敗原因、重試與手動載入按鈕 |
| **KPI 摘要卡片列** | 列 2 | 6 張等寬卡片：顯示／總筆數、平均 AQI、最高數值與測站、超標警戒數、平均 UVI（關聯）、已勾選匯出筆數 |
| **多條件篩選與排序列** | 列 3 | 關鍵字、縣市、等級、歷史測站（條件顯示）、數值區間 Min~Max、僅看超標、**僅看關注 ★**、排序欄位、升降冪切換、重設篩選 |
| **雙欄主工作區** | 列 4（`*` 彈性高度） | 左欄 `TabControl`（資料明細表 + 原始 JSON + **警示日誌**）；右欄 `TabControl`（**指標趨勢圖** + **台灣測站地理分佈圖** + **圓餅圖與統計分析**） |
| **底部狀態列** | 列 5 | 來源語意徽章、最後更新時間、API 耗時（ms）、資料清洗空值計數、自動更新倒數、即時訊息 |

## 5.2 色彩語意與無障礙／可讀性考量

系統嚴格遵循環境部官方分級色系，並透過 `LevelToForegroundConverter` 針對中亮度黃底（`#F9A825`）自動切換為深灰黑文字（`#212121`），維持高對比閱讀體驗（避免白字黃底難以辨識之常見缺陷）。

| 等級 | AQI 範圍 | UVI 範圍 | 代表色 Hex | 膠囊文字色 | 語意說明 |
| :--- | :--- | :--- | :--- | :--- | :--- |
| 良好／低量級 | `0 – 50` | `0 – 2.9` | `#2E7D32`（深綠） | `#FFFFFF`（白） | 環境品質優良 |
| 普通／中量級 | `51 – 100` | `3.0 – 5.9` | `#F9A825`（琥珀黃） | `#212121`（深灰黑） | 維持高對比避免刺眼 |
| 對敏感族群不健康／高量級 | `101 – 150` | `6.0 – 7.9` | `#EF6C00`（深橘） | `#FFFFFF`（白） | 建議減少劇烈戶外活動 |
| 對所有族群不健康／過量級 | `151 – 200` | `8.0 – 10.9` | `#C62828`（深紅） | `#FFFFFF`（白） | 觸發預設超標警戒 |
| 非常不健康／危險級 | `201 – 300` | `11.0+` | `#6A1B9A`（深紫） | `#FFFFFF`（白） | 高度健康／曝曬風險 |
| 危害 | `301+` | — | `#4E0D14`（褐紅） | `#FFFFFF`（白） | 立即採取防護措施 |
| 無資料 | `null` / 缺值 | `null` / 缺值 | `#757575`（中灰） | `#FFFFFF`（白） | 儀器維護或未觀測 |

**無障礙設計要點**：除色彩外，每筆超標資料列亦於「警示」欄明確輸出文字原因（如 `AQI 104 ≥ 100`），確保色弱使用者仍可完整判讀風險資訊；所有關鍵功能皆提供鍵盤快捷鍵操作。

## 5.3 逐步操作教學

1. **啟動與首次載入**：執行 `WpfApp1.exe` 後，系統自動於 `Window_Loaded` 平行讀取三大資料集；載入中會顯示半透明進度遮罩，完成後自動呈現即時 AQI 與分色直條圖。
2. **切換資料集**：點擊頂部「紫外線 UVI」、「歷史趨勢」或「縣市綜合比較」檢視跨領域與時序數據；在「歷史趨勢」中可透過「歷史測站」下拉選單聚焦單一測站過去數小時變化。
3. **搜尋與篩選**：按 `Ctrl+F` 聚焦搜尋框輸入測站或縣市，搭配等級、數值區間與「僅看超標」縮小範圍；按「重設篩選」可一鍵恢復。
4. **圖表互動與縮放**：切換「直條／折線／堆疊／散佈圖」，於右側底部勾選多項指標進行對照；滑鼠滾輪可沿 X 軸縮放檢視密集測站，懸停節點查看精確 Tooltip 數值。
5. **調整閾值與排程**：點擊「系統設定」（`Ctrl+,`），自訂 AQI／PM2.5／UVI 門檻與自動更新間隔後按「儲存設定」，主畫面即刻重新標記並持久化。
6. **勾選部分資料並匯出**：勾選特定測站（或點擊「僅選超標」），點擊「匯出 (N)」（`Ctrl+E`），選擇格式（建議 Excel 或 CSV）、勾選欲保留欄位、確認存檔路徑後按「立即匯出存檔」；於完成提示點擊「是」直接檢視檔案。
7. **檢視地理分佈圖、統計建議與關注測站（v2.1）**：在資料表點擊 `★` 欄釘選常用測站，並可勾選篩選列「僅看關注 ★」；切換右側「台灣測站地理分佈圖」可懸停/點擊測站氣泡；切換「圓餅圖與統計分析」檢視分級圓餅圖、描述性統計與健康防護建議；切換左側「警示日誌」可檢視歷史超標紀錄並匯出 UTF-8 BOM CSV。

## 5.4 快捷鍵、設定檔位置與常見問答（FAQ）

### 快捷鍵一覽

| 快捷鍵 | 功能說明 |
| :--- | :--- |
| `F5` | 立即重新同步所有開放資料集 |
| `Ctrl + F` | 游標聚焦至關鍵字搜尋框並全選內容 |
| `Ctrl + A` | 全選目前篩選結果中之所有資料列（供快速匯出） |
| `Ctrl + E` | 開啟「部分資料匯出與存檔」對話框 |
| `Ctrl + ,` | 開啟「系統設定與警示閾值管理」視窗 |

### 本機檔案與組態路徑

| 檔案／目錄用途 | 預設路徑 |
| :--- | :--- |
| **系統組態檔** | `%LocalAppData%\TaiwanEnvMonitor\settings.json` |
| **超標警示事件日誌（v2.1）** | `%LocalAppData%\TaiwanEnvMonitor\alert_log.json` |
| **快取與歷史快照目錄** | `%LocalAppData%\TaiwanEnvMonitor\cache\` |
| **預設匯出資料夾** | `%UserProfile%\Documents\TaiwanEnvExports\` |
| **內建離線快照** | `<應用程式輸出目錄>\Data\{aqi,uv,history}_fallback.json` |

### 常見問答（FAQ）

- **Q1：為何剛開啟程式顯示「本機快取」或「內建備援」而非「即時 API」？**
  - A：可能是目前網路斷線、防火牆阻擋，或預設公開測試 API Key 當日已達 5,000 次上限。請至環境部開放平臺免費註冊個人金鑰，貼入「系統設定 → 環境部 API Key」後按 `F5` 重試。
- **Q2：匯出的 `.csv` 檔用 Excel 開啟會變亂碼嗎？**
  - A：不會。本系統寫入 CSV 時已強制附加 UTF-8 BOM（`0xEF 0xBB 0xBF`），可直接以 Microsoft Excel 雙擊開啟正常顯示繁體中文。
- **Q3：為什麼「即時 AQI」中某些測站的「UV 比對」顯示「縣市平均」或「無資料」？**
  - A：全臺 AQI 測站共有 84 座，而紫外線測站僅 31 座（兩者設站地點非一對一完全重疊）。因此本系統優先以同名測站精確比對，找不到則以同縣市平均 UVI 補齊，僅連江／金門等若該時段無 UV 回報才顯示「無資料」。

---

# 第六章：系統測試、驗證與效能分析

## 6.1 測試環境規格

| 項目 | 實際環境規格 |
| :--- | :--- |
| **作業系統** | Microsoft Windows（PowerShell 5.1 環境） |
| **.NET SDK** | `9.0.311`（建置目標框架：`net8.0-windows`） |
| **已安裝執行階段** | `Microsoft.NETCore.App 8.0.24` / `Microsoft.WindowsDesktop.App 8.0.24` |
| **測試框架** | xUnit `2.9.3` + `Microsoft.NET.Test.Sdk 18.13.0` |
| **實測資料快照時間** | 2026/12/23 11:00（AQI 84 筆、UVI 200→31 筆、歷史 500 筆） |

## 6.2 測試案例清單（正常／邊界／空資料／斷網逾時／匯出）

| 編號 | 測試類別 | 測試案例名稱 | 測試情境與輸入 | 預期結果 | 驗證方式 |
| :--- | :--- | :--- | :--- | :--- | :--- |
| TC-01 | 清洗與轉換 | `ParseNullableDouble_HandlesValidAndInvalidMarkers` | `"42"`, `" 23.5 "`, `"1,234.5"`, `""`, `"-"`, `"--"`, `"ND"`, `"N/A"`, `"維護"`, `"abc"` | 有效數字正確轉型，異常標記皆回傳 `null` | xUnit `[Theory]` |
| TC-02 | 清洗與轉換 | `ParseDmsToDecimal_ConvertsCorrectly` | `"121,45,24"`, `"24,45,50"`, `"120.30569"`, `""`, `"invalid"` | 度分秒正確轉十進位（誤差 `< 0.0001`） | xUnit `[Theory]` |
| TC-03 | 清洗與轉換 | `ParseDateTime_SupportsMultipleMoenvFormats` | `yyyy/MM/dd HH:mm:ss`、`yyyy-MM-dd HH:mm`、`\/` 跳脫格式 | 正確解析為對應 `DateTime` | xUnit `[Theory]` |
| TC-04 | 官方分級 | `AqiClassificationAndColor_MatchesOfficialStandard` | 25, 75, 120, 175, 250, 350, `null` | 回傳對應 6 級名稱與標準色 Hex | xUnit `[Theory]` |
| TC-05 | 官方分級 | `UviClassification_MatchesOfficialStandard` | 1.5, 4.0, 6.5, 9.2, 11.4, `null` | 回傳低／中／高／過量／危險／無資料 | xUnit `[Theory]` |
| TC-06 | 警示評估 | `AqiData_GetNumericValue_AndEvaluateAlert` | AQI=108, PM2.5=38, O3=`"-"`，門檻 (100,35) vs (150,50) | 前者觸發 `IsAlert=true` 並含雙原因；後者為 `false` | xUnit `[Fact]` |
| TC-07 | 跨表關聯 | `EnrichAqiWithUv_PrioritizesExactSiteThenCountyAverageThenNone` | 新竹（同名）、左營（僅同縣市 UV）、金門（無 UV） | 分別標記「測站精確」「縣市平均（均值 7.0）」「無資料」 | xUnit `[Fact]` |
| TC-08 | 跨表彙總 | `BuildCountySummaries_NormalizesTaiCharacterAndComputesStats` | `"台南市"` 與 `"臺南市"` 混用 | 正規化合併為單一「臺南市」，平均/最大/超標站數正確 | xUnit `[Fact]` |
| TC-09 | 資料品質 | `CountMissingNumericFields_CountsNullAndDashValues` | 含 `""`、`"-"`、`"ND"` 三欄位 | 正確計數 `3` | xUnit `[Fact]` |
| TC-10 | API 介接 | `FetchAqiAsync_LiveSuccess_SavesToCache` | Mock HTTP 200 正常 JSON | 回傳 `LiveApi`、呼叫 1 次並寫入快取 | xUnit + StubHandler |
| TC-11 | 配額防雷 | `FetchAqiAsync_Http200QuotaText_FallsBackImmediatelyToCacheWithoutRetrying` | Mock HTTP 200 中文配額超限訊息 | **僅呼叫 1 次（不重試）**，立即回退 `LocalCache` | xUnit + StubHandler |
| TC-12 | 重試降級 | `FetchAqiAsync_Server500RetriesAndFallsBackToBundledJson` | Mock HTTP 500，`MaxRetryCount=2` | 呼叫 3 次（初次 + 2 重試），降級至 `BundledFallback` | xUnit + StubHandler |
| TC-13 | 格式相容 | `DeserializeFlexibleList_SupportsRecordsEnvelope` | `{ "records": [...] }` 物件包裹格式 | 正確抽取出 `records` 陣列反序列化 | xUnit `[Fact]` |
| TC-14 | UV 去重 | `DeduplicateLatestUv_KeepsLatestTimestampPerStation` | 同測站 09:00 與 11:00 兩筆紀錄 | 僅保留 11:00 最新數值 `5.6` | xUnit `[Fact]` |
| TC-15 | 匯出驗證 | `ExportCsv_IncludesUtf8BomAndEscapesSpecialCharacters` | 污染物含逗號與雙引號之中文測站資料 | 首 3 位元組為 `EF BB BF`，RFC 4180 跳脫正確 | xUnit `[Fact]` |
| TC-16 | 匯出驗證 | `ExportJson_ContainsUnescapedChineseAndMetadata` | 2 筆勾選資料含篩選條件 | 保留「橋頭」中文原字無 `\uXXXX`，`metadata.rowCount=2` | xUnit `[Fact]` |
| TC-17 | 匯出驗證 | `ExportExcel_CreatesDataAndSummaryWorksheetsWithAlertHighlight` | 含超標與正常各 1 筆 | 雙工作表存在，超標列底色為 `#FFEBEE` | xUnit + ClosedXML |
| TC-18 | 檔名規則 | `BuildDefaultFileName_ContainsDatasetAndTimestamp` | `UvRealtime`, `Excel`, `2026-12-23 14:05:09` | 回傳 `TaiwanEnv_UVI_20261223_140509.xlsx` | xUnit `[Fact]` |
| TC-19 | 組態設定 | `JsonSettingsService_RoundTripAndNormalizeValues` | 間隔填入超限值 `999` | 讀回自動正規化為 `120`，還原預設恢復 AQI=100 | xUnit `[Fact]` |
| TC-20 | 快取管理 | `LocalCacheService_SaveLoadStatsAndClear` | 儲存 1 筆快取後查統計再清除 | 檔數由 `2`（data+meta）歸零 | xUnit `[Fact]` |
| TC-21 | 歷史快照 | `LocalCacheService_AppendAndDeduplicateHistorySnapshots` | 重複附加相同測站與時間 | 去重後僅保留 `1` 筆 | xUnit `[Fact]` |
| TC-22 | 描述統計 | `StatisticsService_OddAndEvenMedian_StdDev_P90_AndMissingRate` | `[10, 30, 20, null, 50, 40]` 與 `[10, 20, 30, 40]` | 缺失率 `16.7%`、Mean `30`、Median `30`/`25`、StdDev `14.14`、P90 `46` | xUnit `[Fact]` |
| TC-23 | 統計防呆 | `StatisticsService_EmptyOrAllNull_ReturnsSafeZeros` | 空集合與全 `null` 集合 | 安全回傳 `0` 與 `0.0%`／`100.0%` 缺失率不拋例外 | xUnit `[Fact]` |
| TC-24 | 分級統計 | `StatisticsService_BuildLevelDistribution_GroupsOfficialLevelsInOrder` | AQI `[30, 45, 80, 120]` | 回傳良好 2、普通 1、敏感不健康 1 且順序正確 | xUnit `[Fact]` |
| TC-25 | 警示日誌 | `AlertLogService_Deduplicates_Persists_Clears_AndExportsUtf8BomCsv` | 重複寫入、重讀、清除與匯出 CSV | 自動去重保留 1 筆，CSV 前 3 位元組為 `EF BB BF` 且含中文 | xUnit `[Fact]` |
| TC-26 | 日誌上限 | `AlertLogService_CapsEntriesAtMax500` | 批次寫入 550 筆不同警示 | 自動保留最新 500 筆（首筆為 `站550`） | xUnit `[Fact]` |
| TC-27 | 健康建議 | `HealthAdvisoryService_EvaluatesGoodAndHighRiskAndFavoriteAlert` | 低風險良好 vs 高 AQI 168 + 關注超標 + UVI 9.2 | 正確產生對應等級、過量級防曬與關注超標提醒 | xUnit `[Fact]` |
| TC-28 | 關注與投影 | `FavoriteSites_PersistAndDeepCloneProperly` / `TaiwanMapControl_ProjectToCanvas_PlacesNorthAboveSouthWithinBounds` | 深拷貝 `FavoriteSites` 持久化；投影台北／高雄／花蓮 | 原清單不受拷貝影響且可讀回；北緯 Y 小於南緯 Y、東經 X 大於西經 X | xUnit `[Fact]` |
| TC-29 | 視覺組態 | `LiquidGlassSettings_RoundTripAndClampBounds` | `Blur=500`、`Opacity=0.15`、`Glow=2.5`、`Enable=false` | 讀回自動正規化為 `120`、`0.60`、`1.0`、`false` | xUnit `[Fact]` |
| TC-30 | 高對比保底 | `DwmBackdropHelper_ComputeCardAlpha_EnforcesHighContrastFloor` | 傳入 `Opacity=0.65`（一般 vs 高對比區）與 `IntPtr.Zero` | 一般區約 `166`、保護區 `≥ 232 (91%)`、`IntPtr.Zero` 安全回傳 `false` | xUnit `[Fact]` |
| TC-31 | 玻璃轉換器 | `LevelToGlassConverters_ReturnValidBrushesAndGlowColors` | 依序傳入 6 種官方等級與未知字串 | 皆回傳已凍結 `LinearGradientBrush` 與有效 `Color`（A=255） | xUnit `[Fact]` |

## 6.3 實際建置與單元測試執行紀錄

### (A) 方案 Release 建置驗證

實際執行指令：

```powershell
dotnet build 'c:\Users\owner\Desktop\WpfApp1\WpfApp1.sln' -c Release --no-restore -nodeReuse:false
```

實際輸出摘要（`Exit code: 0`）：

```text
  WpfApp1 -> c:\Users\owner\Desktop\WpfApp1\WpfApp1\bin\Release\net8.0-windows\WpfApp1.dll
  WpfApp1.Tests -> c:\Users\owner\Desktop\WpfApp1\WpfApp1.Tests\bin\Release\net8.0-windows\WpfApp1.Tests.dll

建置成功。
    6 個警告（皆為傳遞相依套件 OpenTK 3.3.1 / OpenTK.GLWpfControl 3.3.0 / SkiaSharp.Views.WPF 3.119.0 之 NU1701 .NET Framework 相容性提示，無任何專案程式碼警告）
    0 個錯誤
```

### (B) xUnit 自動化單元測試驗證

實際執行指令：

```powershell
dotnet test 'c:\Users\owner\Desktop\WpfApp1\WpfApp1.sln' -c Release --no-build --verbosity normal
```

實際輸出摘要（`Exit code: 0`）：

```text
c:\Users\owner\Desktop\WpfApp1\WpfApp1.Tests\bin\Release\net8.0-windows\WpfApp1.Tests.dll 的測試回合 (.NETCoreApp,Version=v8.0)
VSTest 版本 17.14.1 (x64)
[xUnit.net 00:00:00.00] xUnit.net VSTest Adapter v2.8.2+699d445a1a (64-bit .NET 8.0.24)
...
  已通過 WpfApp1.Tests.DatasetJoinAndFilterTests.BuildCountySummaries_NormalizesTaiCharacterAndComputesStats [8 ms]
  已通過 WpfApp1.Tests.OpenDataServiceFallbackTests.FetchAqiAsync_Server500RetriesAndFallsBackToBundledJson [31 ms]
  已通過 WpfApp1.Tests.OpenDataServiceFallbackTests.FetchAqiAsync_Http200QuotaText_FallsBackImmediatelyToCacheWithoutRetrying [11 ms]
  已通過 WpfApp1.Tests.OpenDataServiceFallbackTests.FetchAqiAsync_LiveSuccess_SavesToCache [10 ms]
  已通過 WpfApp1.Tests.OpenDataServiceFallbackTests.DeduplicateLatestUv_KeepsLatestTimestampPerStation [2 ms]
  已通過 WpfApp1.Tests.DataExportServiceTests.ExportJson_ContainsUnescapedChineseAndMetadata [43 ms]
  已通過 WpfApp1.Tests.DataExportServiceTests.ExportCsv_IncludesUtf8BomAndEscapesSpecialCharacters [5 ms]
  已通過 WpfApp1.Tests.DataExportServiceTests.ExportExcel_CreatesDataAndSummaryWorksheetsWithAlertHighlight [1 s]
  已通過 WpfApp1.Tests.SettingsAndCacheTests.LocalCacheService_SaveLoadStatsAndClear [17 ms]
  已通過 WpfApp1.Tests.SettingsAndCacheTests.JsonSettingsService_RoundTripAndNormalizeValues [13 ms]
  已通過 WpfApp1.Tests.SettingsAndCacheTests.LocalCacheService_AppendAndDeduplicateHistorySnapshots [29 ms]

測試回合成功。
測試數總計: 60
     通過: 60
 時間總計: 1 s
```

> **實測註記**：
> - v2.0 初次執行單元測試時為 `42/48` 通過（6 筆 `[InlineData]` 誤傳 `int` 至 `double?`），修正為浮點字面值後達 **48 / 48 通過**。
> - v2.1 新增 `AdvancedFeaturesTests.cs`（8 項新測試方法）後，全方案共 **56 / 56 測試通過**。
> - v2.2 新增液態玻璃（Liquid Glass）引擎與 3 項視覺／高對比／組態測試後，Release 建置 **0 錯誤、0 程式碼警告**，全方案共 **59 / 59 測試通過（通過率 100%，耗時 1 秒）**。

### (C) 真實環境部開放資料 API 快照下載實測

於 2026/12/23 11:00 透過 `data.moenv.gov.tw/api/v2` 實際擷取並隨附於 `WpfApp1\Data\`：

| 資料集 | 快照檔案 | 檔案字元數 | 原始筆數 | 清洗／去重後關鍵統計 |
| :--- | :--- | :--- | :--- | :--- |
| `aqx_p_432` | `aqi_fallback.json` | 52,959 chars | 84 筆 | 涵蓋 22 縣市；普通 49、良好 34、敏感不健康 1（最高：桃園市大園 `104`、高雄市左營 `91`、高雄市橋頭 `80`） |
| `uv_s_01` | `uv_fallback.json` | 45,259 chars | 200 筆 | 去重後 31 站（21 縣市）；最高：南投縣玉山 `5.63`、日月潭 `5.23`、彰化縣田中 `4.66` |
| `aqx_p_488` | `history_fallback.json` | 326,431 chars | 500 筆 | 涵蓋 6 個整點時段（`2026-12-23 06:00` ～ `11:00`） |

## 6.4 效能觀察與瓶頸分析

1. **平行非同步載入**：相較於依序等待三個端點（總耗時約為三者總和），本系統使用 `Task.WhenAll(aqiTask, uvTask, histTask)` 平行讀取，總網路等待時間趨近於最慢單一端點之回應時間（約數百毫秒至 1.5 秒內）。
2. **圖表渲染節點上限保護**：當切換至 `aqx_p_488`（500 筆歷史資料）且未指定單一測站時，`MainViewModel.UpdateChart()` 自動限制單次渲染最多 **85 個 X 軸節點**，防止 SkiaSharp 畫布標籤重疊並確保 UI 即時互動流暢。
3. **Excel 匯出背景執行**：`ClosedXML` 建構 `.xlsx` DOM 較耗 CPU，本系統將其封裝於 `Task.Run()` 非同步執行，匯出數百筆資料時主視窗無凍結現象。
4. **記憶體與資源管理**：全應用程式共用單一 `static readonly HttpClient` 實例，避免頻繁建立 `HttpClient` 導致 Socket 耗盡（`TIME_WAIT`）；`LevelToBrushConverter` 與 `AlertToRowBrushConverter` 皆對 `SolidColorBrush` 呼叫 `.Freeze()`，降低 WPF 繪圖執行緒配置開銷。

## 6.5 Bug 追蹤紀錄與修正前後對照

| 問題編號 | 問題現象與根本原因 | 修正前行為 | 修正後方案與結果 |
| :--- | :--- | :--- | :--- |
| **BUG-01** | **LiveCharts2 圖表中文顯示為方塊（豆腐塊）**：SkiaSharp 預設字型不含繁體中文字形 | X 軸測站名、圖例與 Tooltip 中文變為 `□□□` | 於 `App.xaml.cs` `OnStartup` 呼叫 `LiveCharts.Configure(c => c.HasTextSettings(new() { DefaultTypeface = SKFontManager.Default.MatchCharacter('漢') ?? SKTypeface.FromFamilyName("Microsoft JhengHei") }))` 後完全正常（亦消除舊 API `CS0618` 警告） |
| **BUG-02** | **環境部舊 API Key 觸發 HTTP 200 純文字錯誤**：配額滿時狀態碼仍為 200 OK | 僅靠 `EnsureSuccessStatusCode()` 會進入 `JsonException` 且可能重複無效重試 | 新增 `ValidateJsonPayload()` 偵測非 `{`/`[` 開頭之中文配額提示，立即拋出 `ApiQuotaExceededException` 跳過重試並優雅降級快取 |
| **BUG-03** | **CSV 匯出後以 Excel 開啟中文亂碼**：Windows Excel 預設將無 BOM 之 UTF-8 誤判為 Big5/ANSI | 「橋頭」「高雄市」顯示為亂碼 | 強制使用 `new UTF8Encoding(encoderShouldEmitUTF8Identifier: true)`，單元測試驗證前 3 位元組為 `0xEF 0xBB 0xBF` |
| **BUG-04** | **`uv_s_01` 測站重複與 DMS 座標格式異常**：API 同時回傳多小時資料且經緯度為 `"121,45,24"` | 同站出現多列且 `double.TryParse` 解析經緯度失敗 | 新增 `DeduplicateLatestUv()` 取最新時間去重，並實作 `ParseDmsToDecimal()` 自動轉為十進位座標 |
| **BUG-05** | **`aqx_p_488` 與 `aqx_p_432` 欄位命名不一致** | 共用同一 Model 導致歷史風速／風向／時間欄位永遠為空 | 獨立建立 `AqiHistoryPoint` 對應 `windspeed`、`winddirec`、`datacreationdate`，並統一日期解析格式 |
| **BUG-06** | **中亮度黃色等級膠囊文字不易閱讀** | 所有等級膠囊皆固定白字，黃底（`#F9A825`）對比度偏低 | 新增 `LevelToForegroundConverter`，偵測「普通／中量級」自動切換為深灰黑 `#212121` 文字 |
| **BUG-07** | **`ExportDialog` 匯出按鈕誤綁 `BoolToVisibilityConverter` 至 `IsEnabled`** | 型別不符（`Visibility` 無法綁定 `bool`） | 新增並註冊 `InverseBoolConverter`，修正為 `IsEnabled="{Binding IsBusy, Converter={StaticResource InverseBoolConverter}}"` |
| **BUG-08** | **高 DPI 筆電或小螢幕下視窗不易拖曳** | 初始尺寸 `1480 × 920` 過大，且頂部深藍工具列不支援 `DragMove()` | 下修為 `1280 × 780`（最小 `960 × 600`）並加入 `FitWindowToWorkArea()` 自動貼合螢幕可用區，另於頂部工具列新增 `MouseLeftButtonDown` 支援拖曳與雙擊最大化／還原 |
| **BUG-09** | **滑鼠移至 KPI 卡片時發生未處理例外閃退（Crash）**：WPF 會自動凍結 `<Style.Setter>` 內的 `TranslateTransform` 以便共用 | `GlassEffects.AnimateLift()` 對凍結的 `TranslateTransform` 呼叫 `BeginAnimation()` 拋出 `InvalidOperationException` | 移除 `KpiCardStyle` 中共用的 `RenderTransform` Setter，並於 `GlassEffects.AnimateLift()` 與轉場方法檢查 `tt.IsFrozen` 後動態建立獨立未凍結實例；同步強化 `PrimaryButtonStyle` 按壓動畫與 `DragMove()` 防呆 |
| **BUG-10** | **實機截圖發現 `關聯UVI` 顯示 `-999.00`**：環境部／氣象署 API 以 `-999` 負值標記儀器維護或缺值 | `UvData.UviValue` 直接回傳 `-999.0`，拉偏縣市平均與 KPI 卡片 | 於 `UvData.UviValue` 加入合理範圍過濾（`0 <= v <= 30`），將 `-999` 等異常負值統一清洗為 `null`（顯示 `—`／「無資料」） |
| **BUG-11** | **實機截圖發現 `aqx_p_432` 回傳重複測站（168 筆／湖口出現 2 列）** | 未對即時 AQI 進行測站去重，導致列表與地理分佈圖重複顯示 | 新增 `MoenvOpenDataService.DeduplicateLatestAqi()` 依測站名稱去重並保留最新發布時間的一筆；並微調篩選列間距讓「重設篩選」保持單行不換行 |

---

# 第七章：問題排除、限制與未來展望

## 7.1 已知限制

1. **公開 API 每日呼叫配額限制**：環境部單一 API Key 每日限 5,000 次；共用教學／測試金鑰容易於尖峰時段耗盡，建議使用者申請個人免費金鑰或調高自動更新間隔（如 30～60 分鐘）。
2. **AQI 與 UV 測站非完全一對一**：UV 站點數量（31 站）少於 AQI 站點（84 站），未重合站點僅能以「縣市平均」作為區域參考值，而非該站精確紫外線強度。
3. **本機快取之時間侷限**：離線時僅能瀏覽最近一次成功快取與內建快照，無法查詢更早歷史區間之政府原始檔案。
4. **API Schema 變動風險**：若未來政府開放資料改版（例如由 v2 遷移至 v3 或更動屬性名稱），需同步調整 `Models` 對應之 `[JsonPropertyName]`。
5. **跨平台限制**：本專案使用 WPF（`net8.0-windows`），僅支援 Windows 作業系統執行。

## 7.2 資安與合規提醒

1. **API Key 管理**：請勿將個人付費或具敏感權限之金鑰硬編碼後推播至公開 Git Repository；本系統已將金鑰與組態分離儲存於使用者本機 `%LocalAppData%\TaiwanEnvMonitor\settings.json`。
2. **資料來源標示**：依 **政府資料開放授權條款－第 1 版（OGDL-Taiwan-1.0）**，本系統於 Excel「匯出摘要」工作表、JSON `metadata` 及本報告皆清楚標註資料來源為「環境部環境資料開放平臺」。
3. **輸入驗證與路徑安全**：匯出前確認欄位至少 1 欄、目標檔覆寫前二次確認；自訂 URL 若為無效格式或非 HTTP/JSON，亦被例外攔截不會導致程式崩潰或檔案損毀。
4. **無惡意流量設計**：API 重試次數上限鎖定為 5 次、最小自動更新間隔鎖定為 1 分鐘，並針對配額超限立即停止重試，善盡公民責任避免對政府伺服器造成負擔。

## 7.3 未來可擴充方向

1. **高解析線上地理圖磚整合**：v2.1 已完成免連網之離線向量台灣測站地理分佈圖（`TaiwanMapControl`）；未來可進一步整合 `WebView2` + Leaflet / MapLibre GL 提供街道層級縮放與熱區插值圖（Heatmap）。
2. **Windows 原生 Toast 推播通知**：當背景定時自動更新偵測到關注測站跨越自訂閾值時，主動發送 Windows 系統通知。
3. **串接中央氣象署自動雨量與氣象資料**：在取得個人 CWA 授權碼後，擴充介接 `O-A0002-001` 自動雨量站與 `O-A0003-001` 局屬氣象站，分析降雨洗刷效應與風向對 PM2.5 擴散之影響。
4. **SQLite 持久化歷史資料庫與排程報表**：將 72 小時 JSON 快照升級為 SQLite / EF Core，支援長達一年之季節趨勢查詢與每日自動匯出 PDF/Excel 報表。

---

# 第八章：專題心得與參考資料

## 8.1 個人／團隊開發心得

（以下提供本專題實作歷程之技術反思，繳交前可依個人或組員實際分工經驗自由補充調整。）

在本次期末專題從基準專案 `2026_WpfApp6 (ver2)` 出發的過程中，最大的收穫在於親身體會 **「玩具級展示程式」與「工程級桌面應用」之間的鴻溝**。最初在 `ver2` 中僅需 300 餘行 Code-Behind 即可抓取 API 並畫出圖表；然而當真正投入實務情境測試時，便接連遇見了「環境部公開金鑰配額滿卻仍回傳 HTTP 200 純文字」、「`uv_s_01` 經緯度竟然是逗號分隔的度分秒字串」、「`aqx_p_488` 風速欄位少了底線」、「LiveCharts2 的 SkiaSharp 引擎預設找不到中文字形」、「CSV 無 BOM 讓 Excel 變亂碼」等真實世界才有的工程陷阱。

透過導入 **MVVM 分層架構** 與 **介面導向設計**，我們得以將資料清洗、跨表關聯、重試降級與多格式匯出各自拆解為職責單一且可測試的模組，並以 **xUnit** 在不依賴真實網路與 UI 視窗的情況下快速驗證超過 20 項正常與邊界情境。這次經驗不僅深化了 C# / WPF / 非同步程式設計的掌握度，也培養了面對不穩定外部 API 時「先防呆、再降級、清楚提示使用者」的系統設計思維。

## 8.2 參考資料與致謝

1. **基準專案致謝**：感謝 `chendh` 提供公開基準專案 `2026_WpfApp6`（`ver2` 分支）：[https://github.com/chendh/2026_WpfApp6/tree/ver2](https://github.com/chendh/2026_WpfApp6/tree/ver2)
2. **政府資料開放平臺**：[https://data.gov.tw/](https://data.gov.tw/)
3. **環境部環境資料開放平臺與 API 申請說明**：[https://data.moenv.gov.tw/](https://data.moenv.gov.tw/)、[https://data.moenv.gov.tw/api_term](https://data.moenv.gov.tw/api_term)
4. **政府資料開放授權條款－第 1 版（OGDL-Taiwan-1.0）**：[https://data.gov.tw/license](https://data.gov.tw/license)
5. **LiveCharts2 官方文件（SkiaSharpView.WPF）**：[https://livecharts.dev/](https://livecharts.dev/)
6. **CommunityToolkit.Mvvm 官方文件（Microsoft Learn）**：[https://learn.microsoft.com/dotnet/communitytoolkit/mvvm/](https://learn.microsoft.com/dotnet/communitytoolkit/mvvm/)
7. **ClosedXML GitHub 與文件**：[https://github.com/ClosedXML/ClosedXML](https://github.com/ClosedXML/ClosedXML)
8. **xUnit.net 官方文件**：[https://xunit.net/](https://xunit.net/)

---

# 附錄

## 附錄 A：完整專案目錄樹

```text
WpfApp1/
├── WpfApp1.sln                                 # Visual Studio 解決方案檔
├── WpfApp1/                                    # 主應用程式專案 (net8.0-windows, WPF)
│   ├── WpfApp1.csproj                          # 專案組態與 NuGet 套件相依
│   ├── App.xaml                                # 全域資源、色彩主題與樣式
│   ├── App.xaml.cs                             # SkiaSharp 中文字型設定與 Composition Root
│   ├── MainWindow.xaml                         # 主畫面（6 列響應式版面 + 雙欄工作區）
│   ├── MainWindow.xaml.cs                      # 極薄 Code-Behind（對話框與快捷鍵轉接）
│   ├── Converters/
│   │   └── ValueConverters.cs                  # 等級色彩、對比文字、液態玻璃漸層與光暈轉換器（v2.2）
│   ├── Helpers/                                # v2.2 液態玻璃光學引擎輔助層
│   │   ├── DwmBackdropHelper.cs                # Win11 DWM 圓角 / Acrylic 與高對比 Alpha 保底
│   │   ├── GlassEffects.cs                     # Spotlight 光暈追蹤與流體淡入上滑附加屬性
│   │   └── LiquidThemeManager.cs               # DynamicResource 即時切換與省電模式管理
│   ├── Themes/
│   │   └── LiquidGlassTheme.xaml               # 液態玻璃動態資源字典與 Shimmer/膠囊樣式（v2.2）
│   ├── Data/                                   # 隨附真實離線備援快照（自動複製至輸出目錄）
│   │   ├── aqi_fallback.json                   # aqx_p_432 真實快照（84 筆）
│   │   ├── uv_fallback.json                    # uv_s_01 真實快照（200 筆）
│   │   └── history_fallback.json               # aqx_p_488 真實快照（500 筆）
│   ├── Models/
│   │   ├── Enums.cs                            # DatasetType / ChartTypeOption / ExportFormat / DataSourceKind
│   │   ├── DataValueParser.cs                  # 空值/ND/DMS 座標/多格式時間/官方分級工具
│   │   ├── AQIdata.cs                          # 即時 AQI 模型（保留 ver2 全部 24 欄 + 擴充屬性）
│   │   ├── UvData.cs                           # 即時紫外線 UVI 模型
│   │   ├── AqiHistoryPoint.cs                  # 小時歷史趨勢模型（相容 aqx_p_488）
│   │   ├── CountySummaryItem.cs                # 縣市綜合比較彙總模型
│   │   ├── AppSettings.cs                      # 系統組態模型
│   │   ├── FetchResult.cs                      # 擷取結果、快取統計與配額超限例外
│   │   ├── ExportModels.cs                     # 匯出欄位/請求/摘要與圖表欄位選項
│   │   └── AnalyticsModels.cs                  # 地理點位、警示日誌、統計摘要與健康建議（v2.1）
│   ├── Services/
│   │   ├── JsonSettingsService.cs              # 設定檔持久化（settings.json）
│   │   ├── LocalCacheService.cs                # 本機快取與 72 小時歷史快照管理
│   │   ├── MoenvOpenDataService.cs             # MOENV API 介接、重試退避、配額偵測與 4 層降級
│   │   ├── DatasetJoinService.cs               # AQI × UVI 跨表關聯與縣市彙總
│   │   ├── DataExportService.cs                # UTF-8 BOM CSV / JSON / ClosedXML Excel 匯出
│   │   ├── AlertLogService.cs                  # 超標警示事件日誌（去重、500 筆上限、CSV 匯出，v2.1）
│   │   ├── StatisticsService.cs                # 描述性統計與等級分佈計算（v2.1）
│   │   └── HealthAdvisoryService.cs            # 智慧健康防護建議引擎（v2.1）
│   ├── ViewModels/
│   │   ├── MainViewModel.cs                    # 主視窗狀態、篩選、排序、勾選、關注、地圖與圖表控制
│   │   ├── ExportDialogViewModel.cs            # 匯出對話框 ViewModel
│   │   └── SettingsDialogViewModel.cs          # 系統設定對話框 ViewModel
│   └── Views/
│       ├── ExportDialog.xaml / .xaml.cs        # 部分資料存檔對話框（套用液態玻璃材質）
│       ├── SettingsDialog.xaml / .xaml.cs      # 系統設定、閾值與液態玻璃滑桿管理視窗
│       ├── TaiwanMapControl.xaml / .xaml.cs    # 離線向量互動式台灣測站地理分佈圖（v2.1）
│       └── AuroraBackground.xaml / .xaml.cs    # 30 FPS 柔焦極光底圖與微噪點貼圖層（v2.2）
├── WpfApp1.Tests/                              # xUnit 自動化單元測試專案（59 項測試）
│   ├── WpfApp1.Tests.csproj
│   ├── DataParsingAndCleaningTests.cs
│   ├── DatasetJoinAndFilterTests.cs
│   ├── OpenDataServiceFallbackTests.cs
│   ├── DataExportServiceTests.cs
│   ├── SettingsAndCacheTests.cs
│   └── AdvancedFeaturesTests.cs                # v2.1 新模組測試（統計/日誌/健康建議/關注/投影）
└── docs/                                       # 專題報告與轉檔工具
    ├── Final_Project_Report.md                 # 本報告 Markdown 原始檔
    ├── report_style.css                        # A4 列印 CSS 樣式
    ├── export_report.ps1                       # 一鍵轉出 HTML / DOCX 腳本（pandoc）
    ├── diagrams/                               # 已渲染高解析架構／流程／循序圖（PNG, 220 DPI）
    │   ├── generate_diagrams.py                # 圖表生成腳本（matplotlib + 微軟正黑體）
    │   ├── diag01_roadmap.png
    │   ├── diag02_architecture.png
    │   ├── diag03_sequence.png
    │   └── diag04_fallback.png
└── 照片/                                       # 實機執行截圖（10 張，2026/12/23 拍攝）
    ├── 台灣環境開放資料即時監測與分析系統 v2.2 — Liquid Glass 2026_12_23 下午 01_55_27.png  # 圖 1
    ├── 台灣環境開放資料即時監測與分析系統 v2.2 — Liquid Glass 2026_12_23 下午 01_56_17.png  # 圖 2
    ├── 台灣環境開放資料即時監測與分析系統 v2.2 — Liquid Glass 2026_12_23 下午 01_57_08.png  # 圖 3
    ├── 註解 2026-12-23 135812.png                                                         # 圖 4
    ├── 部分資料匯出與存檔 2026_12_23 下午 01_59_18.png                                      # 圖 5
    ├── TaiwanEnv_UVI_20261223_135853.csv - Excel 2026_12_23 下午 02_00_17.png            # 圖 6
    ├── 台灣環境開放資料即時監測與分析系統 v2.2 — Liquid Glass 2026_12_23 下午 02_01_49.png  # 圖 7
    ├── 註解 2026-12-23 140400.png                                                         # 圖 8
    ├── 註解 2026-12-23 140536.png                                                         # 圖 9
    └── 台灣環境開放資料即時監測與分析系統 v2.2 — Liquid Glass 2026_12_23 下午 02_06_17.png  # 圖 10
    └── (另參考 docs/screenshots/README.md 補圖指引)
```

## 附錄 B：核心程式碼索引與重點片段

### 1. SkiaSharp 中文字型全域設定（`WpfApp1\App.xaml.cs`）

```csharp
LiveCharts.Configure(config =>
{
    var cjkTypeface = SKFontManager.Default.MatchCharacter('漢')
                      ?? SKTypeface.FromFamilyName("Microsoft JhengHei");
    if (cjkTypeface is not null)
    {
        config.HasTextSettings(new() { DefaultTypeface = cjkTypeface });
    }
    config.AddSkiaSharp();
    config.AddDefaultMappers();
    config.AddLightTheme();
});
```

### 2. HTTP 200 配額超限純文字偵測（`WpfApp1\Services\MoenvOpenDataService.cs`）

```csharp
public static void ValidateJsonPayload(string body)
{
    if (string.IsNullOrWhiteSpace(body))
        throw new JsonException("伺服器回傳空白內容。");

    string trimmed = body.TrimStart();
    if (trimmed.StartsWith('[') || trimmed.StartsWith('{'))
        return;

    string snippet = trimmed.Length > 120 ? trimmed[..120] + "..." : trimmed;
    if (snippet.Contains("不可大於", StringComparison.OrdinalIgnoreCase) ||
        snippet.Contains("limit", StringComparison.OrdinalIgnoreCase))
    {
        throw new ApiQuotaExceededException($"API 配額受限或金鑰異常：{snippet}");
    }

    throw new JsonException($"API 回傳非預期純文字內容：{snippet}");
}
```

### 3. UTF-8 BOM CSV 防亂碼輸出（`WpfApp1\Services\DataExportService.cs`）

```csharp
// 強制寫入 UTF-8 BOM (0xEF, 0xBB, 0xBF) 避免 Microsoft Excel 開啟中文亂碼
var utf8Bom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
await File.WriteAllTextAsync(filePath, sb.ToString(), utf8Bom);
```

### 4. 台灣 WGS84 經緯度等比例投影（`WpfApp1\Views\TaiwanMapControl.xaml.cs`，v2.1）

```csharp
public static Point ProjectToCanvas(double lon, double lat, double canvasWidth, double canvasHeight, double padding = 28)
{
    if (canvasWidth <= padding * 2 || canvasHeight <= padding * 2) return new Point(0, 0);
    double lonScaleFactor = Math.Cos(23.8 * Math.PI / 180.0);
    double geoW = (MaxLon - MinLon) * lonScaleFactor;
    double geoH = MaxLat - MinLat;
    double scale = Math.Min((canvasWidth - padding * 2) / geoW, (canvasHeight - padding * 2) / geoH);
    double x = (canvasWidth - geoW * scale) / 2.0 + (lon - MinLon) * lonScaleFactor * scale;
    double y = (canvasHeight - geoH * scale) / 2.0 + (MaxLat - lat) * scale;
    return new Point(x, y);
}
```

### 5. 描述性統計 P90 線性插值（`WpfApp1\Services\StatisticsService.cs`，v2.1）

```csharp
private static double ComputePercentile(IReadOnlyList<double> sortedValues, double p)
{
    if (sortedValues.Count == 0) return 0;
    if (sortedValues.Count == 1) return sortedValues[0];
    double rank = p * (sortedValues.Count - 1);
    int low = (int)Math.Floor(rank);
    int high = (int)Math.Ceiling(rank);
    return sortedValues[low] + (rank - low) * (sortedValues[high] - sortedValues[low]);
}
```

## 附錄 C：截圖拍攝檢核表（使用者自行補圖用）

| 圖號 | 畫面／功能名稱 | 前置操作步驟 | 截圖重點與驗收條件 | 狀態 |
| :--- | :--- | :--- | :--- | :--- |
| 圖 1 | 系統啟動與主畫面總覽 | 啟動程式並完成首次資料載入 | 頂部工具列、篩選區、資料表、圖表區皆完整顯示無破版 | [x] 已填入（見第 4.1 節，`screenshots/fig01.png`） |
| 圖 2 | 多資料集／測站切換 | 切換至擴充資料集或指定縣市 | 列表與圖表同步更新，狀態列顯示更新時間 | [x] 已填入（見第 4.1 節，`screenshots/fig02.png`） |
| 圖 3 | 多條件篩選與搜尋結果 | 輸入關鍵字並套用 AQI 等級／數值篩選 | 僅顯示符合條件之資料，筆數統計正確 | [x] 已填入（見第 4.2 節，`screenshots/fig03.png`） |
| 圖 4 | 第三方圖表互動與警示標示 | 懸停圖表節點或觸發超標閾值 | Tooltip 數值正確，超標項目有清楚警示樣式 | [x] 已填入（見第 4.3 節，`screenshots/fig04.png`） |
| 圖 5 | 勾選部分資料與存檔對話框 | 勾選數筆資料並點擊「匯出／存檔」 | 顯示儲存路徑、格式選項與勾選筆數確認 | [x] 已填入（見第 4.4 節，`screenshots/fig05.png`） |
| 圖 6 | 存檔後檔案內容驗證 | 開啟匯出之 CSV/JSON/Excel 檔 | 中文無亂碼、欄位齊全、僅含勾選／篩選資料 | [x] 已填入（見第 4.4 節，`screenshots/fig06.png`） |
| 圖 7 | 例外處理與離線／快取降級 | 模擬斷網或無效端點後觸發更新 | 顯示友善錯誤訊息，並可回退至快取資料 | [x] 已填入（見第 4.5 節，`screenshots/fig07.png`） |
| 圖 8 | 閾值／系統設定視窗 | 開啟設定頁修改更新頻率與警示門檻 | 儲存後生效，重啟可正確載入設定 | [x] 已填入（見第 4.5 節，`screenshots/fig08.png`） |
| 圖 9 | 互動式台灣測站地理分佈圖（v2.1 新增） | 切換右側「台灣測站地理分佈圖」頁籤，釘選關注站並點擊氣泡 | 台灣與離島輪廓清晰、紅圈標示超標、金色星標與點擊詳情正確 | [x] 已填入（見第 4.6 節，`screenshots/fig09.png`） |
| 圖 10 | 圓餅圖、統計分析、健康建議與警示日誌（v2.1 新增） | 左側切換「警示日誌」並於右側切換「圓餅圖與統計分析」 | 分級圓餅圖、統計指標表（含 P90/標準差）、健康防護卡與日誌 CSV 匯出完整呈現 | [x] 已填入（見第 4.8 節，`screenshots/fig10.png`） |
