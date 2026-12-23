# -*- coding: utf-8 -*-
"""
產生期末專題報告專用高解析系統架構／流程／循序圖（PNG, 220 DPI, 繁體中文 Microsoft JhengHei）
"""
import os
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.patches import FancyBboxPatch, FancyArrowPatch, Polygon

# 設定繁體中文字型
plt.rcParams["font.sans-serif"] = ["Microsoft JhengHei", "SimHei", "DejaVu Sans"]
plt.rcParams["axes.unicode_minus"] = False

OUT_DIR = os.path.dirname(os.path.abspath(__file__))

# 統一配色（與專案 Liquid Glass 藍色系一致）
C_NAVY = "#0D47A1"
C_BLUE = "#1565C0"
C_SKY = "#38BDF8"
C_TEAL = "#00897B"
C_AMBER = "#F59E0B"
C_RED = "#C62828"
C_PURPLE = "#6A1B9A"
C_SLATE = "#334155"
C_MUTED = "#64748B"
C_BG = "#F8FAFC"


def box(ax, x, y, w, h, title, subtitle="", fc="#FFFFFF", ec=C_BLUE, lw=1.6, title_color="#0F172A", sub_color=C_MUTED, fs_t=9.5, fs_s=7.6, r=0.14):
    p = FancyBboxPatch((x, y), w, h, boxstyle=f"round,pad=0.04,rounding_size={r}",
                       facecolor=fc, edgecolor=ec, linewidth=lw, zorder=3)
    ax.add_patch(p)
    if subtitle:
        ax.text(x + w / 2, y + h * 0.64, title, ha="center", va="center",
                fontsize=fs_t, fontweight="bold", color=title_color, zorder=4)
        ax.text(x + w / 2, y + h * 0.30, subtitle, ha="center", va="center",
                fontsize=fs_s, color=sub_color, zorder=4, linespacing=1.28)
    else:
        ax.text(x + w / 2, y + h / 2, title, ha="center", va="center",
                fontsize=fs_t, fontweight="bold", color=title_color, zorder=4, linespacing=1.25)


def arrow(ax, x1, y1, x2, y2, color=C_SLATE, lw=1.4, style="-|>", ls="-", rad=0.0):
    arr = FancyArrowPatch((x1, y1), (x2, y2),
                          connectionstyle=f"arc3,rad={rad}",
                          arrowstyle=style, mutation_scale=12,
                          color=color, linewidth=lw, linestyle=ls, zorder=2)
    ax.add_patch(arr)


def diamond(ax, cx, cy, w, h, text, fc="#FEF3C7", ec=C_AMBER, tc="#92400E", fs=7.8):
    pts = [(cx, cy + h / 2), (cx + w / 2, cy), (cx, cy - h / 2), (cx - w / 2, cy)]
    poly = Polygon(pts, closed=True, facecolor=fc, edgecolor=ec, linewidth=1.6, zorder=3)
    ax.add_patch(poly)
    ax.text(cx, cy, text, ha="center", va="center", fontsize=fs, fontweight="bold", color=tc, zorder=4, linespacing=1.2)


# -------------------------------------------------------------------------
# 圖 A：開發階段與里程碑流程圖 (diag01_roadmap.png)
# -------------------------------------------------------------------------
def make_roadmap():
    fig, ax = plt.subplots(figsize=(12.2, 3.2), dpi=220)
    fig.patch.set_facecolor(C_BG)
    ax.set_facecolor(C_BG)
    ax.set_xlim(0, 12.6)
    ax.set_ylim(0, 3.4)
    ax.axis("off")

    ax.text(6.3, 3.05, "台灣環境開放資料即時監測與分析系統 — 開發階段與版本演進流程",
            ha="center", va="center", fontsize=12.5, fontweight="bold", color=C_NAVY)

    stages = [
        ("階段 1", "基準分析與規劃", "檢視 ver2 原始碼\nAPI 實測與套件評估", "15%", "#EFF6FF", C_BLUE),
        ("階段 2", "Models / Services", "資料清洗、跨表關聯\n快取與四層降級", "25%", "#ECFEFF", "#0284C7"),
        ("階段 3", "MVVM / 主介面", "ViewModel 綁定\n篩選排序與 KPI 卡", "25%", "#F0FDFA", C_TEAL),
        ("階段 4", "圖表與匯出模組", "LiveCharts2 分色\nBOM CSV / Excel", "15%", "#FFFBEB", "#D97706"),
        ("階段 5", "進階功能與視覺", "台灣地圖、統計建議\nLiquid Glass v2.2", "15%", "#F5F3FF", C_PURPLE),
        ("階段 6", "測試驗證與繳交", "60 項 xUnit 測試\n補實機截圖轉 PDF", "5%", "#FEF2F2", C_RED),
    ]

    x0, w, gap = 0.25, 1.82, 0.24
    for i, (tag, title, desc, pct, fc, ec) in enumerate(stages):
        x = x0 + i * (w + gap)
        # 頂部色條
        p = FancyBboxPatch((x, 0.65), w, 1.95, boxstyle="round,pad=0.03,rounding_size=0.14",
                           facecolor=fc, edgecolor=ec, linewidth=1.7, zorder=3)
        ax.add_patch(p)
        hdr = FancyBboxPatch((x, 2.15), w, 0.45, boxstyle="round,pad=0.02,rounding_size=0.10",
                             facecolor=ec, edgecolor=ec, linewidth=1, zorder=4)
        ax.add_patch(hdr)
        ax.text(x + w / 2, 2.38, f"{tag}（{pct}）", ha="center", va="center",
                fontsize=8.6, fontweight="bold", color="white", zorder=5)
        ax.text(x + w / 2, 1.78, title, ha="center", va="center",
                fontsize=9.3, fontweight="bold", color="#0F172A", zorder=5)
        ax.text(x + w / 2, 1.15, desc, ha="center", va="center",
                fontsize=7.6, color=C_SLATE, zorder=5, linespacing=1.45)

        if i < len(stages) - 1:
            arrow(ax, x + w + 0.03, 1.62, x + w + gap - 0.03, 1.62, color=C_BLUE, lw=1.8)

    ax.text(6.3, 0.26, "版本里程碑：ver2 基準專案  →  v2.0 (MVVM + 三資料集 + 匯出)  →  v2.1 (地理圖 + 日誌 + 統計建議)  →  v2.2 (Liquid Glass 液態玻璃 + 60/60 測試通過)",
            ha="center", va="center", fontsize=8.0, color=C_MUTED, fontweight="bold")

    plt.tight_layout(pad=0.25)
    out = os.path.join(OUT_DIR, "diag01_roadmap.png")
    fig.savefig(out, dpi=220, facecolor=C_BG)
    plt.close(fig)
    print("OK:", out)


# -------------------------------------------------------------------------
# 圖 B：五層 MVVM 與液態玻璃系統架構圖 (diag02_architecture.png)
# -------------------------------------------------------------------------
def make_architecture():
    fig, ax = plt.subplots(figsize=(12.4, 7.6), dpi=220)
    fig.patch.set_facecolor(C_BG)
    ax.set_facecolor(C_BG)
    ax.set_xlim(0, 12.6)
    ax.set_ylim(0, 8.2)
    ax.axis("off")

    ax.text(6.3, 7.82, "系統五層 MVVM 架構與模組相依關係圖（v2.2 Liquid Glass）",
            ha="center", va="center", fontsize=13.2, fontweight="bold", color=C_NAVY)

    def layer_bg(x, y, w, h, label, fc, ec):
        p = FancyBboxPatch((x, y), w, h, boxstyle="round,pad=0.04,rounding_size=0.14",
                           facecolor=fc, edgecolor=ec, linewidth=1.3, linestyle="--", zorder=1)
        ax.add_patch(p)
        ax.text(x + 0.16, y + h - 0.22, label, ha="left", va="center",
                fontsize=8.6, fontweight="bold", color=ec, zorder=2)

    # Layer 1: Views
    layer_bg(0.3, 6.05, 12.0, 1.45, "Views 表現層（XAML + 極薄 Code-Behind + Liquid Glass 視覺引擎）", "#EFF6FF", C_BLUE)
    box(ax, 0.55, 6.23, 2.0, 0.90, "MainWindow.xaml", "主視窗／拖曳標題列\nKPI 卡＋雙欄工作區", "#FFFFFF", C_BLUE)
    box(ax, 2.75, 6.23, 1.85, 0.90, "ExportDialog.xaml", "勾選匯出對話框\n格式／欄位／覆寫確認", "#FFFFFF", C_BLUE)
    box(ax, 4.80, 6.23, 1.85, 0.90, "SettingsDialog.xaml", "閾值／金鑰／排程\n液態玻璃滑桿微調", "#FFFFFF", C_BLUE)
    box(ax, 6.85, 6.23, 1.85, 0.90, "TaiwanMapControl", "離線向量台灣地圖\nWGS84 等比例投影", "#FFFFFF", C_TEAL)
    box(ax, 8.90, 6.23, 1.65, 0.90, "AuroraBackground", "30 FPS 極光光球\n微噪點磨砂底圖", "#FFFFFF", C_PURPLE)
    box(ax, 10.75, 6.23, 1.35, 0.90, "Helpers / Theme", "DWM / GlassEffects\nLiquidThemeManager", "#FFFFFF", C_PURPLE, fs_t=8.6, fs_s=7.0)

    # Layer 2: ViewModels
    layer_bg(0.3, 4.42, 12.0, 1.30, "ViewModels 狀態與命令層（CommunityToolkit.Mvvm 8.4.0）", "#F0FDFA", C_TEAL)
    box(ax, 1.1, 4.58, 3.3, 0.80, "MainViewModel", "多資料集／篩選排序／勾選關注／LiveCharts2\n自動更新計時器／視覺模式切換", "#FFFFFF", C_TEAL)
    box(ax, 4.8, 4.58, 3.1, 0.80, "ExportDialogViewModel", "匯出範圍／預設時間戳檔名\n欄位勾選與非同步寫檔狀態", "#FFFFFF", C_TEAL)
    box(ax, 8.3, 4.58, 3.1, 0.80, "SettingsDialogViewModel", "組態驗證／快取統計清除\n視覺參數即時標籤綁定", "#FFFFFF", C_TEAL)

    # Layer 3: Services
    layer_bg(0.3, 2.58, 12.0, 1.50, "Services 業務邏輯與外部整合層（介面解耦，可獨立單元測試）", "#F5F3FF", C_PURPLE)
    box(ax, 0.50, 2.76, 1.85, 0.96, "MoenvOpenDataService", "IOpenDataService\n重試退避／配額偵測\n4 層容錯降級", "#FFFFFF", C_PURPLE, fs_t=8.1, fs_s=6.9)
    box(ax, 2.48, 2.76, 1.55, 0.96, "LocalCacheService", "ICacheService\n快取中繼與\n72hr 歷史快照", "#FFFFFF", C_PURPLE, fs_t=8.3, fs_s=7.0)
    box(ax, 4.16, 2.76, 1.55, 0.96, "JsonSettingsService", "ISettingsService\n組態讀寫與\n上下界正規化", "#FFFFFF", C_PURPLE, fs_t=8.2, fs_s=7.0)
    box(ax, 5.84, 2.76, 1.55, 0.96, "DatasetJoinService", "AQI × UVI 關聯\n縣市綜合彙總\n缺值品質計數", "#FFFFFF", C_PURPLE, fs_t=8.3, fs_s=7.0)
    box(ax, 7.52, 2.76, 1.55, 0.96, "DataExportService", "BOM CSV / JSON\nClosedXML Excel\n雙工作表報表", "#FFFFFF", C_PURPLE, fs_t=8.3, fs_s=7.0)
    box(ax, 9.20, 2.76, 1.45, 0.96, "AlertLogService", "去重記帳／上限500\nCSV 匯出", "#FFFFFF", C_PURPLE, fs_t=8.2, fs_s=7.0)
    box(ax, 10.78, 2.76, 1.32, 0.96, "Statistics &\nHealthAdvisory", "P90／標準差\n健康防護建議", "#FFFFFF", C_PURPLE, fs_t=7.9, fs_s=6.8)

    # Layer 4: Models
    layer_bg(0.3, 1.25, 6.95, 1.05, "Models 資料模型與純邏輯層", "#FFFBEB", "#D97706")
    box(ax, 0.50, 1.40, 2.05, 0.60, "AQIdata / UvData", "24+ 欄 / DMS & -999 清洗", "#FFFFFF", "#D97706", fs_t=8.3, fs_s=7.0)
    box(ax, 2.70, 1.40, 2.05, 0.60, "AqiHistoryPoint / Summary", "aqx_p_488 差異欄位映射", "#FFFFFF", "#D97706", fs_t=8.1, fs_s=7.0)
    box(ax, 4.90, 1.40, 2.15, 0.60, "DataValueParser / Settings", "分級色碼 / 警示 / 組態", "#FFFFFF", "#D97706", fs_t=8.1, fs_s=7.0)

    # Layer 5: External
    layer_bg(7.50, 1.25, 4.80, 1.05, "外部資源與本機儲存", "#FEF2F2", C_RED)
    box(ax, 7.68, 1.40, 1.40, 0.60, "MOENV API", "data.moenv.gov.tw", "#FFFFFF", C_RED, fs_t=8.0, fs_s=6.8)
    box(ax, 9.20, 1.40, 1.45, 0.60, "LocalAppData", "settings/cache/log", "#FFFFFF", C_RED, fs_t=8.0, fs_s=6.8)
    box(ax, 10.77, 1.40, 1.35, 0.60, "匯出／快照", "CSV/JSON/XLSX", "#FFFFFF", C_RED, fs_t=8.0, fs_s=6.8)

    # Arrows between layers
    arrow(ax, 1.55, 6.23, 2.35, 5.38, C_BLUE)
    arrow(ax, 3.68, 6.23, 6.00, 5.38, C_BLUE)
    arrow(ax, 5.72, 6.23, 9.60, 5.38, C_BLUE)
    arrow(ax, 2.75, 4.58, 1.65, 3.72, C_TEAL)
    arrow(ax, 2.75, 4.58, 3.30, 3.72, C_TEAL)
    arrow(ax, 2.75, 4.58, 6.60, 3.72, C_TEAL)
    arrow(ax, 6.35, 4.58, 8.28, 3.72, C_TEAL)
    arrow(ax, 9.85, 4.58, 4.95, 3.72, C_TEAL)
    arrow(ax, 9.85, 4.58, 9.92, 3.72, C_TEAL)
    arrow(ax, 2.75, 4.58, 11.40, 3.72, C_TEAL)
    arrow(ax, 3.80, 2.76, 3.80, 2.02, C_PURPLE)
    arrow(ax, 1.42, 2.76, 8.25, 2.02, C_RED, ls="--")
    arrow(ax, 3.25, 2.76, 9.85, 2.02, C_RED, ls="--")
    arrow(ax, 8.30, 2.76, 11.40, 2.02, C_RED, ls="--")

    ax.text(6.3, 0.72, "註：App.xaml.cs 作為 Composition Root 統一完成依賴注入（Constructor Injection），并初始化 SkiaSharp 中文字型與液態玻璃 DynamicResource。",
            ha="center", va="center", fontsize=8.0, color=C_MUTED)
    ax.text(6.3, 0.36, "虛線箭頭表示跨程序／外部 I/O 存取；實線箭頭表示專案內層級依賴。WpfApp1.Tests 直接針對 Models 與 Services 執行 60 項 xUnit 單元測試。",
            ha="center", va="center", fontsize=7.6, color=C_MUTED)

    plt.tight_layout(pad=0.25)
    out = os.path.join(OUT_DIR, "diag02_architecture.png")
    fig.savefig(out, dpi=220, facecolor=C_BG)
    plt.close(fig)
    print("OK:", out)


# -------------------------------------------------------------------------
# 圖 C：非同步平行資料流循序圖 (diag03_sequence.png)
# -------------------------------------------------------------------------
def make_sequence():
    fig, ax = plt.subplots(figsize=(12.2, 6.8), dpi=220)
    fig.patch.set_facecolor(C_BG)
    ax.set_facecolor(C_BG)
    ax.set_xlim(0, 12.6)
    ax.set_ylim(0, 7.6)
    ax.axis("off")

    ax.text(6.3, 7.22, "非同步平行資料擷取、跨表關聯與 UI 更新循序圖（Sequence Diagram）",
            ha="center", va="center", fontsize=12.8, fontweight="bold", color=C_NAVY)

    actors = [
        (0.95, "使用者 / View"),
        (2.85, "MainViewModel"),
        (4.95, "MoenvOpenData\nService"),
        (7.05, "MOENV API\n(data.moenv.gov.tw)"),
        (9.10, "LocalCache /\nAlertLog"),
        (11.15, "Join / Stats /\nLiveCharts2"),
    ]

    top_y, bot_y = 6.25, 0.55
    for x, label in actors:
        box(ax, x - 0.82, top_y, 1.64, 0.62, label, fc="#1565C0", ec=C_NAVY, title_color="white", fs_t=8.0, r=0.10)
        ax.plot([x, x], [top_y, bot_y], color="#94A3B8", linestyle="--", linewidth=1.2, zorder=1)

    # 平行區塊背景
    par_box = FancyBboxPatch((2.35, 3.10), 7.35, 2.00, boxstyle="round,pad=0.04,rounding_size=0.10",
                             facecolor="#EFF6FF", edgecolor="#60A5FA", linewidth=1.2, linestyle="-", zorder=0)
    ax.add_patch(par_box)
    ax.text(2.50, 4.92, "par  Task.WhenAll 平行非同步擷取 3 個資料集", fontsize=7.8, fontweight="bold", color=C_BLUE, zorder=2)

    steps = [
        (5.85, 0.95, 2.85, "1. 啟動 / 按下 F5（RefreshAllCommand）", C_NAVY, "-"),
        (5.40, 2.85, 2.85, "2. IsLoading = true（顯示 LoadingOverlay）", C_TEAL, "-"),
        (4.60, 2.85, 4.95, "3a. FetchAqiAsync + FetchUvAsync + FetchHistoryAsync", C_BLUE, "-"),
        (4.20, 4.95, 7.05, "3b. HTTP GET (Timeout + 指數退避重試)", C_BLUE, "-"),
        (3.80, 7.05, 4.95, "3c. JSON Array / records（或偵測 HTTP 200 配額超限）", C_TEAL, "--"),
        (3.40, 4.95, 9.10, "3d. 成功則 SaveCacheAsync；失敗則讀取快取／備援快照", C_PURPLE, "-"),
        (2.75, 4.95, 2.85, "4. 回傳 3 份 FetchResult（含耗時／來源／去重結果）", C_TEAL, "--"),
        (2.30, 2.85, 11.15, "5. EnrichAqiWithUv() + BuildCountySummaries()", C_BLUE, "-"),
        (1.85, 2.85, 9.10, "6. EvaluateAllAlerts() → RecordAlerts() 去重寫入日誌", C_RED, "-"),
        (1.40, 2.85, 11.15, "7. 更新篩選集合、趨勢圖、台灣地圖、圓餅圖與健康建議", C_TEAL, "-"),
        (0.95, 2.85, 0.95, "8. IsLoading = false，更新 KPI、徽章與 StatusBar", C_NAVY, "--"),
    ]

    for y, x1, x2, text, color, ls in steps:
        if x1 == x2:
            # 自呼叫
            ax.plot([x1, x1 + 0.35, x1 + 0.35, x1], [y + 0.08, y + 0.08, y - 0.14, y - 0.14],
                    color=color, linewidth=1.4, linestyle=ls, zorder=3)
            arrow(ax, x1 + 0.12, y - 0.14, x1, y - 0.14, color=color, lw=1.4)
            ax.text(x1 + 0.43, y - 0.03, text, ha="left", va="center", fontsize=7.6, color="#0F172A", zorder=4)
        else:
            arrow(ax, x1, y, x2, y, color=color, lw=1.5, ls=ls)
            tx = (x1 + x2) / 2
            ax.text(tx, y + 0.12, text, ha="center", va="bottom", fontsize=7.5, color="#0F172A",
                    bbox=dict(boxstyle="round,pad=0.14", facecolor=C_BG, edgecolor="none", alpha=0.9), zorder=4)

    plt.tight_layout(pad=0.25)
    out = os.path.join(OUT_DIR, "diag03_sequence.png")
    fig.savefig(out, dpi=220, facecolor=C_BG)
    plt.close(fig)
    print("OK:", out)


# -------------------------------------------------------------------------
# 圖 D：四層容錯降級與指數退避重試流程圖 (diag04_fallback.png)
# -------------------------------------------------------------------------
def make_fallback():
    fig, ax = plt.subplots(figsize=(12.2, 6.2), dpi=220)
    fig.patch.set_facecolor(C_BG)
    ax.set_facecolor(C_BG)
    ax.set_xlim(0, 12.6)
    ax.set_ylim(0, 6.8)
    ax.axis("off")

    ax.text(6.3, 6.42, "MOENV 開放資料四層容錯降級與指數退避重試流程圖",
            ha="center", va="center", fontsize=12.8, fontweight="bold", color=C_NAVY)

    # 第一列：主流程
    box(ax, 0.45, 4.95, 1.85, 0.78, "開始擷取資料集", "AQI / UVI / History", "#EFF6FF", C_BLUE)
    diamond(ax, 3.65, 5.34, 1.85, 1.05, "啟用模擬\n離線模式?")
    box(ax, 5.20, 4.95, 2.25, 0.78, "第 1 層：發送 HTTP GET", "含 Timeout CancellationToken", "#EFF6FF", C_BLUE)
    diamond(ax, 9.00, 5.34, 2.05, 1.10, "檢查 HTTP\n狀態與內容")
    box(ax, 10.65, 4.95, 1.65, 0.78, "成功 LiveApi", "去重＋寫入快取", "#DCFCE7", "#16A34A", title_color="#14532D")

    arrow(ax, 2.30, 5.34, 2.72, 5.34, C_SLATE)
    arrow(ax, 4.58, 5.34, 5.20, 5.34, C_BLUE)
    ax.text(4.88, 5.52, "否", fontsize=8.0, color=C_BLUE, ha="center", fontweight="bold")
    arrow(ax, 7.45, 5.34, 7.98, 5.34, C_SLATE)
    arrow(ax, 10.02, 5.34, 10.65, 5.34, "#16A34A")
    ax.text(10.33, 5.52, "200\nJSON", fontsize=6.8, color="#15803D", ha="center", fontweight="bold")

    # 中列：例外分流
    box(ax, 5.15, 3.05, 2.50, 0.90, "HTTP 429 / 5xx / 逾時 / 斷網", "指數退避延遲\n400ms × 2^(attempt-1)", "#FFFBEB", "#D97706", title_color="#92400E")
    box(ax, 8.20, 3.05, 2.65, 0.90, "HTTP 200 純文字配額超限", "拋出 ApiQuotaExceededException\n不浪費重試次數，立即降級！", "#FEF2F2", C_RED, title_color="#991B1B")

    # 箭頭從檢查決策往下
    arrow(ax, 8.65, 4.82, 6.95, 3.95, "#D97706")
    arrow(ax, 9.20, 4.82, 9.45, 3.95, C_RED)
    # 重試迴圈回到 HTTP GET
    arrow(ax, 5.95, 3.95, 5.95, 4.95, "#D97706", ls="--")
    ax.text(5.40, 4.46, "未達上限\n重試", fontsize=7.0, color="#B45309", ha="center", fontweight="bold")

    # 底列：第 2、3、4 層降級
    box(ax, 1.25, 0.95, 2.75, 1.05, "第 2 層：本機快取", "cache/*.json + .meta.json\n顯示橘色徽章與快取時間", "#FFF7ED", "#EA580C", title_color="#9A3412")
    box(ax, 4.95, 0.95, 2.95, 1.05, "第 3 層：內建離線快照", "Data/*_fallback.json\n顯示紅色「內建備援」徽章", "#FEF2F2", C_RED, title_color="#991B1B")
    box(ax, 8.85, 0.95, 2.85, 1.05, "第 4 層：手動載入 JSON", "琥珀色橫幅按鈕開啟\nOpenFileDialog 自行選檔", "#EFF6FF", C_BLUE, title_color=C_NAVY)

    # 模擬離線 → 第 2 層
    arrow(ax, 3.65, 4.80, 2.60, 2.00, "#EA580C", ls="--")
    ax.text(2.85, 3.55, "是（直接演練）", fontsize=7.2, color="#C2410C", ha="center", fontweight="bold")

    # 重試達上限 & 配額超限 → 第 2 層
    arrow(ax, 5.15, 3.20, 3.15, 2.00, "#EA580C")
    ax.text(4.30, 2.72, "重試達上限", fontsize=7.0, color="#B45309", ha="center")
    arrow(ax, 8.80, 3.05, 3.65, 2.00, C_RED)
    ax.text(6.85, 2.58, "立即降級", fontsize=7.2, color=C_RED, ha="center", fontweight="bold")

    # 2 → 3 → 4
    arrow(ax, 4.00, 1.48, 4.95, 1.48, C_RED)
    ax.text(4.48, 1.66, "無快取/\n已損毀", fontsize=6.8, color=C_RED, ha="center")
    arrow(ax, 7.90, 1.48, 8.85, 1.48, C_BLUE)
    ax.text(8.38, 1.66, "無備援/\n手動覆寫", fontsize=6.8, color=C_BLUE, ha="center")

    ax.text(6.3, 0.35, "※ 任何 4xx 錯誤、無效網址或 JSON 格式解析失敗亦直接進入第 2 層降級，確保 WPF 主程式絕不因外部 API 異常而閃退。",
            ha="center", va="center", fontsize=8.0, color=C_MUTED)

    plt.tight_layout(pad=0.25)
    out = os.path.join(OUT_DIR, "diag04_fallback.png")
    fig.savefig(out, dpi=220, facecolor=C_BG)
    plt.close(fig)
    print("OK:", out)


if __name__ == "__main__":
    make_roadmap()
    make_architecture()
    make_sequence()
    make_fallback()
