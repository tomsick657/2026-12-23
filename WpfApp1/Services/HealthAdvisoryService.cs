using WpfApp1.Models;

namespace WpfApp1.Services;

/// <summary>
/// 智慧健康防護建議引擎：依據目前篩選／關注測站之 AQI 與 UVI 數值自動產生個人化生活防護指南
/// </summary>
public class HealthAdvisoryService
{
    public HealthAdvisory Evaluate(
        IReadOnlyList<AQIdata> aqiItems,
        IReadOnlyList<UvData> uvItems,
        double aqiThreshold,
        double uviThreshold)
    {
        if (aqiItems.Count == 0 && uvItems.Count == 0)
        {
            return new HealthAdvisory();
        }

        var maxAqiItem = aqiItems
            .Where(x => x.AqiValue.HasValue)
            .OrderByDescending(x => x.AqiValue!.Value)
            .FirstOrDefault();

        var maxUvFromAqi = aqiItems
            .Where(x => x.LinkedUvi.HasValue)
            .OrderByDescending(x => x.LinkedUvi!.Value)
            .FirstOrDefault();

        var maxUvDirect = uvItems
            .Where(x => x.UviValue.HasValue)
            .OrderByDescending(x => x.UviValue!.Value)
            .FirstOrDefault();

        double? maxAqi = maxAqiItem?.AqiValue;
        double? maxUvi = maxUvDirect?.UviValue ?? maxUvFromAqi?.LinkedUvi;
        string maxUvSite = maxUvDirect is not null
            ? $"{maxUvDirect.county}{maxUvDirect.sitename}"
            : maxUvFromAqi is not null
                ? $"{maxUvFromAqi.county}{maxUvFromAqi.sitename}"
                : "無資料";

        string overallLevel = DataValueParser.GetAqiLevelCategory(maxAqi);
        string colorHex = DataValueParser.GetAqiColorHex(maxAqi);
        if (maxAqi is null && maxUvi.HasValue)
        {
            overallLevel = DataValueParser.GetUviLevelCategory(maxUvi);
            colorHex = DataValueParser.GetUviColorHex(maxUvi);
        }

        var (headline, generalAdvice, sensitiveAdvice) = (maxAqi ?? -1) switch
        {
            < 0 => (
                "目前視圖無有效 AQI 數值，以下僅提供紫外線防護參考。",
                "請切換至「即時 AQI」或「縣市綜合比較」取得空氣品質建議。",
                "—"),
            <= 50 => (
                "空氣品質極佳（良好），適合各族群進行戶外活動與運動。",
                "可正常進行戶外運動、開窗通風與通勤。",
                "無特殊限制，敏感族群亦可安心戶外活動。"),
            <= 100 => (
                "整體空氣品質尚可（普通），少數極敏感族群請稍加留意。",
                "一般民眾可正常活動；若有不適可適當休息。",
                "對臭氧或微粒極度敏感者，建議留意呼吸症狀並視狀況縮短戶外時間。"),
            <= 150 => (
                "部分測站已達「對敏感族群不健康」（橘色警戒）。",
                "若出現眼睛痛、咳嗽或喉嚨痛等症狀，應減少戶外體力消耗。",
                "老人、孩童及心血管／呼吸道疾病患者應減少長時間劇烈戶外活動，外出建議配戴口罩。"),
            <= 200 => (
                "警示！出現「對所有族群不健康」（紅色警示）區域。",
                "建議減少戶外活動與劇烈運動，外出務必配戴防護口罩並緊閉門窗。",
                "敏感族群應留在室內並開啟空氣清淨機，若有身體不適請儘速就醫。"),
            _ => (
                "高度警戒！空氣品質達「非常不健康／危害」等級。",
                "所有民眾應盡可能避免外出並停止一切戶外體能活動，室內啟用空氣過濾設備。",
                "高風險族群務必留在密閉潔淨室內並遵醫囑備藥，必要外出須配戴 N95 等級口罩。")
        };

        string uvAdvice = maxUvi switch
        {
            null => "目前無紫外線資料可供評估。",
            < 3 => $"紫外線低量級（最高 UVI {maxUvi:0.0}，{maxUvSite}）：一般無須特別防曬。",
            < 6 => $"紫外線中量級（最高 UVI {maxUvi:0.0}，{maxUvSite}）：正午外出建議配戴帽子或太陽眼鏡，並適時補充水分。",
            < 8 => $"紫外線高量級（最高 UVI {maxUvi:0.0}，{maxUvSite}）：10:00～14:00 避免直接曝曬，建議塗抹 SPF30+ 防曬乳。",
            < 11 => $"紫外線過量級（最高 UVI {maxUvi:0.0}，{maxUvSite}）：20 分鐘內可能曬傷，務必加強防曬、撐傘並盡量待在陰涼處。",
            _ => $"紫外線危險級（最高 UVI {maxUvi:0.0}，{maxUvSite}）：15 分鐘內即可能曬傷，應避免於日中時段外出。"
        };

        int favAlertCount = aqiItems.Count(x => x.IsFavorite && x.IsAlert);
        string focus = maxAqiItem is not null
            ? $"最嚴峻測站：{maxAqiItem.county} {maxAqiItem.sitename}（AQI {maxAqiItem.aqi}，{(maxAqiItem.AqiValue >= aqiThreshold ? "已超標" : "未超標")}）"
            : $"最高紫外線測站：{maxUvSite}（UVI {maxUvi:0.0}，{(maxUvi >= uviThreshold ? "已超標" : "未超標")}）";

        if (favAlertCount > 0)
        {
            focus += $"｜★ 關注測站中有 {favAlertCount} 站超標！";
        }
        else if (aqiItems.Any(x => x.IsFavorite))
        {
            focus += "｜★ 您關注的測站目前皆未超標。";
        }

        return new HealthAdvisory
        {
            OverallLevel = overallLevel,
            BadgeColorHex = colorHex,
            Headline = headline,
            GeneralPublicAdvice = generalAdvice,
            SensitiveGroupAdvice = sensitiveAdvice,
            UvProtectionAdvice = uvAdvice,
            FocusStationSummary = focus
        };
    }
}
